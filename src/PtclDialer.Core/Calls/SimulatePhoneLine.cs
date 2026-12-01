namespace PtclDialer.Core.Calls;

public sealed class SimulatePhoneLine : IPhoneLine
{
    private readonly TimeSpan _step;
    private CallSnapshot _snapshot = CallSnapshot.Idle;

    public SimulatePhoneLine(TimeSpan? step = null)
    {
        _step = step ?? TimeSpan.FromMilliseconds(250);
    }

    public CallSnapshot Snapshot => _snapshot;

    public string SentDtmf { get; private set; } = "";

    public event Action<CallSnapshot>? Changed;

    public Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public async Task PlaceAsync(string dialString, string? displayName, CancellationToken cancellationToken = default)
    {
        if (_snapshot.IsBusy)
            throw new InvalidOperationException("The line is busy.");

        SentDtmf = "";
        Publish(CallPhase.Dialing, dialString, displayName, muted: false, incoming: false, connectedAt: null);
        await PauseAsync(cancellationToken).ConfigureAwait(false);
        if (cancellationToken.IsCancellationRequested || !_snapshot.IsBusy)
            return;

        Publish(CallPhase.Ringing, dialString, displayName, muted: false, incoming: false, connectedAt: null);
        await PauseAsync(cancellationToken).ConfigureAwait(false);
        if (cancellationToken.IsCancellationRequested || _snapshot.Phase != CallPhase.Ringing)
            return;

        Publish(CallPhase.InCall, dialString, displayName, muted: false, incoming: false, connectedAt: DateTimeOffset.UtcNow);
    }

    public void RaiseIncoming(string number, string? displayName = null)
    {
        if (_snapshot.IsBusy)
            return;

        SentDtmf = "";
        Publish(CallPhase.Incoming, number, displayName, muted: false, incoming: true, connectedAt: null);
    }

    public Task AnswerAsync(CancellationToken cancellationToken = default)
    {
        if (_snapshot.Phase != CallPhase.Incoming)
            return Task.CompletedTask;

        Publish(
            CallPhase.InCall,
            _snapshot.Number,
            _snapshot.DisplayName,
            _snapshot.Muted,
            incoming: true,
            connectedAt: DateTimeOffset.UtcNow);
        return Task.CompletedTask;
    }

    public void RemoteHangup()
    {
        if (!_snapshot.IsBusy)
            return;

        Finish(CallEndKind.Remote, null);
    }

    public void Fail(string reason)
    {
        if (!_snapshot.IsBusy)
            return;

        Finish(CallEndKind.Failed, reason);
    }

    public Task HangupAsync(CancellationToken cancellationToken = default)
    {
        if (!_snapshot.IsBusy && _snapshot.Phase != CallPhase.Failed)
            return Task.CompletedTask;

        Finish(CallEndKind.Local, null);
        return Task.CompletedTask;
    }

    public Task SendDtmfAsync(char digit, CancellationToken cancellationToken = default)
    {
        if (_snapshot.Phase != CallPhase.InCall)
            return Task.CompletedTask;

        if (digit is not (>= '0' and <= '9' or '*' or '#' or >= 'A' and <= 'D' or >= 'a' and <= 'd'))
            return Task.CompletedTask;

        SentDtmf += char.ToUpperInvariant(digit);
        return Task.CompletedTask;
    }

    public void SetMuted(bool muted)
    {
        if (_snapshot.Phase != CallPhase.InCall || _snapshot.Muted == muted)
            return;

        _snapshot = _snapshot with { Muted = muted };
        Changed?.Invoke(_snapshot);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task PauseAsync(CancellationToken cancellationToken)
    {
        if (_step <= TimeSpan.Zero)
            return;

        try
        {
            await Task.Delay(_step, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            if (_snapshot.IsBusy)
                Finish(CallEndKind.Local, null);
        }
    }

    private void Publish(
        CallPhase phase,
        string number,
        string? displayName,
        bool muted,
        bool incoming,
        DateTimeOffset? connectedAt)
    {
        _snapshot = new CallSnapshot(phase, number, displayName, muted, incoming, null, connectedAt, CallEndKind.None);
        Changed?.Invoke(_snapshot);
    }

    private void Finish(CallEndKind kind, string? failure)
    {
        var previous = _snapshot;
        _snapshot = new CallSnapshot(
            kind == CallEndKind.Failed ? CallPhase.Failed : CallPhase.Idle,
            previous.Number,
            previous.DisplayName,
            false,
            previous.Incoming,
            failure,
            previous.ConnectedAt,
            kind);
        Changed?.Invoke(_snapshot);
        _snapshot = CallSnapshot.Idle;
    }
}
