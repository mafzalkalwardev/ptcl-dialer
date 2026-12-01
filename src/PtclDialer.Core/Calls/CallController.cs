using PtclDialer.Core.Data;
using PtclDialer.Core.Dialing;

namespace PtclDialer.Core.Calls;

public sealed class CallController : IDisposable
{
    private readonly DialerDatabase _database;
    private IPhoneLine? _line;
    private bool _sessionOpen;
    private bool _incoming;
    private bool _connected;
    private DateTimeOffset _started;
    private string _number = "";
    private string? _displayName;
    private long? _contactId;

    public CallController(DialerDatabase database)
    {
        _database = database;
    }

    public CallSnapshot Snapshot { get; private set; } = CallSnapshot.Idle;

    public string? LastError { get; private set; }

    public event Action? Changed;

    public void Attach(IPhoneLine line)
    {
        if (_line != null)
            _line.Changed -= OnLineChanged;

        _line = line;
        _line.Changed += OnLineChanged;
        Snapshot = line.Snapshot;
        Changed?.Invoke();
    }

    public PlaceOutcome Prepare(string raw)
    {
        var plan = PkNumber.Normalize(raw);
        if (!plan.Ok)
            return PlaceOutcome.Fail(plan.Error!);

        if (plan.NeedsInternationalConfirm)
            return PlaceOutcome.Confirm();

        return PlaceOutcome.StartedOk();
    }

    public async Task<PlaceOutcome> PlaceAsync(
        string raw,
        bool internationalConfirmed,
        string? displayName,
        long? contactId,
        CancellationToken cancellationToken = default)
    {
        var line = RequireLine();
        var plan = PkNumber.Normalize(raw);
        if (!plan.Ok)
            return PlaceOutcome.Fail(plan.Error!);

        if (plan.NeedsInternationalConfirm && !internationalConfirmed)
            return PlaceOutcome.Confirm();

        if (line.Snapshot.IsBusy)
            return PlaceOutcome.Fail("The line is busy.");

        _contactId = contactId;
        try
        {
            await line.PlaceAsync(plan.DialString, displayName, cancellationToken).ConfigureAwait(false);
            return PlaceOutcome.StartedOk();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            if (!_sessionOpen)
                _contactId = null;

            return PlaceOutcome.Fail(ex.Message);
        }
    }

    public Task AnswerAsync(CancellationToken cancellationToken = default) =>
        RequireLine().AnswerAsync(cancellationToken);

    public Task HangupAsync(CancellationToken cancellationToken = default) =>
        RequireLine().HangupAsync(cancellationToken);

    public Task SendDtmfAsync(char digit, CancellationToken cancellationToken = default) =>
        RequireLine().SendDtmfAsync(digit, cancellationToken);

    public void SetMuted(bool muted) => RequireLine().SetMuted(muted);

    public void Dispose()
    {
        if (_line != null)
            _line.Changed -= OnLineChanged;
    }

    private IPhoneLine RequireLine() =>
        _line ?? throw new InvalidOperationException("The phone line is not ready.");

    private void OnLineChanged(CallSnapshot snapshot)
    {
        if (snapshot.Phase is CallPhase.Dialing or CallPhase.Incoming)
        {
            LastError = null;
            OpenSession(snapshot);
        }

        if (snapshot.Phase == CallPhase.InCall)
            _connected = true;

        if (_sessionOpen && snapshot.EndKind != CallEndKind.None)
        {
            if (snapshot.EndKind == CallEndKind.Failed)
                LastError = snapshot.Failure ?? "The call failed.";

            CloseSession(snapshot);
        }

        Snapshot = snapshot.EndKind == CallEndKind.None ? snapshot : CallSnapshot.Idle;
        Changed?.Invoke();
    }

    private void OpenSession(CallSnapshot snapshot)
    {
        _sessionOpen = true;
        _incoming = snapshot.Phase == CallPhase.Incoming;
        _connected = false;
        _started = DateTimeOffset.UtcNow;
        _number = snapshot.Number;
        _displayName = snapshot.DisplayName;
        if (!_incoming)
            return;

        var match = MatchContact(snapshot.Number);
        if (match != null)
        {
            _contactId = match.Id;
            _displayName ??= match.Name;
        }
    }

    private void CloseSession(CallSnapshot snapshot)
    {
        _sessionOpen = false;
        var ended = DateTimeOffset.UtcNow;
        var contact = _contactId ?? MatchContact(_number)?.Id;
        _database.AddCall(new CallRecord(
            0,
            _number,
            _displayName,
            _incoming ? "in" : "out",
            ResultFor(snapshot.EndKind),
            _started,
            ended,
            contact));
        _contactId = null;
    }

    private string ResultFor(CallEndKind kind) => kind switch
    {
        CallEndKind.Failed => "failed",
        _ when _connected => "completed",
        CallEndKind.Remote when _incoming => "missed",
        _ => "cancelled"
    };

    private Contact? MatchContact(string number)
    {
        var plan = PkNumber.Normalize(number);
        if (!plan.Ok)
            return _database.FindContactByNumber(number);

        return _database.FindContactByNumber(plan.Stored);
    }
}
