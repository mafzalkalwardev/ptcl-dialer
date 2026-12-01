using Microsoft.Data.Sqlite;
using PtclDialer.Core.Dialing;

namespace PtclDialer.Core.Data;

public sealed class DialerDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public DialerDatabase(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        _connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
        _connection.Open();
        Execute("PRAGMA journal_mode=WAL;");
        Execute("""
            CREATE TABLE IF NOT EXISTS contacts (
                id INTEGER PRIMARY KEY,
                name TEXT NOT NULL,
                number TEXT NOT NULL,
                notes TEXT NULL,
                created_utc TEXT NOT NULL
            );
            """);
        Execute("""
            CREATE TABLE IF NOT EXISTS calls (
                id INTEGER PRIMARY KEY,
                number TEXT NOT NULL,
                display_name TEXT NULL,
                direction TEXT NOT NULL,
                result TEXT NOT NULL,
                started_utc TEXT NOT NULL,
                ended_utc TEXT NOT NULL,
                contact_id INTEGER NULL
            );
            """);
    }

    public IReadOnlyList<Contact> SearchContacts(string? query)
    {
        using var command = _connection.CreateCommand();
        if (string.IsNullOrWhiteSpace(query))
        {
            command.CommandText = "SELECT id, name, number, notes FROM contacts ORDER BY name COLLATE NOCASE, id;";
        }
        else
        {
            command.CommandText = """
                SELECT id, name, number, notes
                FROM contacts
                WHERE name LIKE $q ESCAPE '\' OR number LIKE $q ESCAPE '\'
                ORDER BY name COLLATE NOCASE, id;
                """;
            command.Parameters.AddWithValue("$q", "%" + EscapeLike(query.Trim()) + "%");
        }

        return ReadContacts(command);
    }

    public Contact? FindContact(long id)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT id, name, number, notes FROM contacts WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        return ReadContacts(command).FirstOrDefault();
    }

    public Contact? FindContactByNumber(string storedNumber)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, number, notes
            FROM contacts
            WHERE number = $number
            ORDER BY id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$number", storedNumber);
        return ReadContacts(command).FirstOrDefault();
    }

    public Contact AddContact(string name, string rawNumber, string? notes)
    {
        var stored = RequireStoredNumber(rawNumber);
        var cleanName = RequireName(name);
        var cleanNotes = CleanNotes(notes);
        using var command = _connection.CreateCommand();
        command.CommandText = """
            INSERT INTO contacts (name, number, notes, created_utc)
            VALUES ($name, $number, $notes, $created);
            """;
        command.Parameters.AddWithValue("$name", cleanName);
        command.Parameters.AddWithValue("$number", stored);
        command.Parameters.AddWithValue("$notes", (object?)cleanNotes ?? DBNull.Value);
        command.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
        using var idCommand = _connection.CreateCommand();
        idCommand.CommandText = "SELECT last_insert_rowid();";
        var id = (long)idCommand.ExecuteScalar()!;
        return new Contact(id, cleanName, stored, cleanNotes);
    }

    public void UpdateContact(long id, string name, string rawNumber, string? notes)
    {
        var stored = RequireStoredNumber(rawNumber);
        var cleanName = RequireName(name);
        using var command = _connection.CreateCommand();
        command.CommandText = """
            UPDATE contacts
            SET name = $name, number = $number, notes = $notes
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$name", cleanName);
        command.Parameters.AddWithValue("$number", stored);
        command.Parameters.AddWithValue("$notes", (object?)CleanNotes(notes) ?? DBNull.Value);
        command.Parameters.AddWithValue("$id", id);
        if (command.ExecuteNonQuery() == 0)
            throw new InvalidOperationException("That contact is no longer in the book.");
    }

    public void DeleteContact(long id)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "DELETE FROM contacts WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public void AddCall(CallRecord record)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = """
            INSERT INTO calls (number, display_name, direction, result, started_utc, ended_utc, contact_id)
            VALUES ($number, $display, $direction, $result, $started, $ended, $contact);
            """;
        command.Parameters.AddWithValue("$number", record.Number);
        command.Parameters.AddWithValue("$display", (object?)record.DisplayName ?? DBNull.Value);
        command.Parameters.AddWithValue("$direction", record.Direction);
        command.Parameters.AddWithValue("$result", record.Result);
        command.Parameters.AddWithValue("$started", record.StartedUtc.ToString("O"));
        command.Parameters.AddWithValue("$ended", record.EndedUtc.ToString("O"));
        command.Parameters.AddWithValue("$contact", (object?)record.ContactId ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<CallRecord> RecentCalls(int limit = 30)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = """
            SELECT id, number, display_name, direction, result, started_utc, ended_utc, contact_id
            FROM calls
            ORDER BY id DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        var rows = new List<CallRecord>();
        while (reader.Read())
        {
            rows.Add(new CallRecord(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                DateTimeOffset.Parse(reader.GetString(5)),
                DateTimeOffset.Parse(reader.GetString(6)),
                reader.IsDBNull(7) ? null : reader.GetInt64(7)));
        }

        return rows;
    }

    public void Dispose() => _connection.Dispose();

    private static string RequireStoredNumber(string rawNumber)
    {
        var plan = PkNumber.Normalize(rawNumber);
        if (!plan.Ok)
            throw new InvalidOperationException(plan.Error);

        return plan.Stored;
    }

    private static string RequireName(string name)
    {
        var clean = name.Trim();
        if (clean.Length == 0)
            throw new InvalidOperationException("Enter a name.");

        return clean;
    }

    private static string? CleanNotes(string? notes)
    {
        var clean = notes?.Trim();
        return string.IsNullOrEmpty(clean) ? null : clean;
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

    private void Execute(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static List<Contact> ReadContacts(SqliteCommand command)
    {
        using var reader = command.ExecuteReader();
        var rows = new List<Contact>();
        while (reader.Read())
        {
            rows.Add(new Contact(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3)));
        }

        return rows;
    }
}
