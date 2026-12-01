using PtclDialer.Core.Calls;
using PtclDialer.Core.Data;

namespace PtclDialer.Core.Tests;

public class DialerFlowTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "ptcl-dialer-tests", Guid.NewGuid().ToString("N") + ".db");
    private readonly DialerDatabase _database;

    public DialerFlowTests()
    {
        _database = new DialerDatabase(_path);
    }

    [Fact]
    public void Contacts_round_trip_and_search()
    {
        var saved = _database.AddContact("Ayesha Khan", "0300-1234567", "home");

        Assert.Equal("+923001234567", saved.Number);
        var found = _database.SearchContacts("aye");
        Assert.Single(found);
        Assert.Equal("Ayesha Khan", found[0].Name);

        _database.UpdateContact(saved.Id, "Ayesha K.", "02134567890", null);
        var updated = _database.FindContact(saved.Id);
        Assert.Equal("+922134567890", updated!.Number);
        Assert.Null(updated.Notes);

        _database.DeleteContact(saved.Id);
        Assert.Empty(_database.SearchContacts(null));
    }

    [Fact]
    public void Invalid_contact_number_is_rejected()
    {
        var error = Assert.Throws<InvalidOperationException>(() => _database.AddContact("No Number", "hello", null));
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }

    [Fact]
    public async Task Simulated_call_mutes_sends_tones_and_records_history()
    {
        var contact = _database.AddContact("Ayesha Khan", "+923001234567", null);
        var line = new SimulatePhoneLine(TimeSpan.Zero);
        var controller = new CallController(_database);
        controller.Attach(line);

        var outcome = await controller.PlaceAsync("0300 1234567", false, contact.Name, contact.Id);

        Assert.True(outcome.Started);
        Assert.Equal(CallPhase.InCall, controller.Snapshot.Phase);
        controller.SetMuted(true);
        Assert.True(controller.Snapshot.Muted);
        await controller.SendDtmfAsync('1');
        await controller.SendDtmfAsync('#');
        Assert.Equal("1#", line.SentDtmf);
        await controller.HangupAsync();

        Assert.Equal(CallPhase.Idle, controller.Snapshot.Phase);
        var recent = _database.RecentCalls();
        Assert.Single(recent);
        Assert.Equal("03001234567", recent[0].Number);
        Assert.Equal("out", recent[0].Direction);
        Assert.Equal("completed", recent[0].Result);
        Assert.Equal(contact.Id, recent[0].ContactId);
    }

    [Fact]
    public async Task International_call_waits_for_confirmation()
    {
        var line = new SimulatePhoneLine(TimeSpan.Zero);
        var controller = new CallController(_database);
        controller.Attach(line);

        var blocked = await controller.PlaceAsync("00441234567890", internationalConfirmed: false, null, null);
        Assert.True(blocked.NeedsConfirm);
        Assert.Equal(CallPhase.Idle, controller.Snapshot.Phase);

        var placed = await controller.PlaceAsync("00441234567890", internationalConfirmed: true, null, null);
        Assert.True(placed.Started);
        Assert.Equal(CallPhase.InCall, line.Snapshot.Phase);
        await controller.HangupAsync();
    }

    [Fact]
    public async Task Incoming_answer_and_decline_are_recorded()
    {
        _database.AddContact("Ayesha Khan", "03001234567", null);
        var line = new SimulatePhoneLine(TimeSpan.Zero);
        var controller = new CallController(_database);
        controller.Attach(line);

        line.RaiseIncoming("03001234567", null);
        Assert.Equal(CallPhase.Incoming, controller.Snapshot.Phase);
        await controller.AnswerAsync();
        Assert.Equal(CallPhase.InCall, controller.Snapshot.Phase);
        await controller.HangupAsync();

        line.RaiseIncoming("02134567890", "Unknown");
        await controller.HangupAsync();

        line.RaiseIncoming("03001234567");
        line.RemoteHangup();

        var recent = _database.RecentCalls();
        Assert.Equal(3, recent.Count);
        Assert.Equal("missed", recent[0].Result);
        Assert.Equal("cancelled", recent[1].Result);
        Assert.Equal("completed", recent[2].Result);
        Assert.Equal("in", recent[2].Direction);
        Assert.Equal("Ayesha Khan", recent[2].DisplayName);
    }

    [Fact]
    public async Task Failed_simulated_call_is_recorded()
    {
        var line = new SimulatePhoneLine(TimeSpan.Zero);
        var controller = new CallController(_database);
        controller.Attach(line);

        line.Changed += snapshot =>
        {
            if (snapshot.Phase == CallPhase.Dialing)
                line.Fail("Busy tone.");
        };
        await controller.PlaceAsync("1122", false, null, null);

        Assert.Equal(CallPhase.Idle, controller.Snapshot.Phase);
        Assert.Equal("Busy tone.", controller.LastError);
        var recent = _database.RecentCalls();
        Assert.Equal("failed", recent[0].Result);
        Assert.Equal("1122", recent[0].Number);
    }

    public void Dispose()
    {
        _database.Dispose();
        try
        {
            File.Delete(_path);
        }
        catch (IOException)
        {
        }
    }
}
