namespace PtclDialer.Core.Calls;

public sealed record CallSnapshot(
    CallPhase Phase,
    string Number,
    string? DisplayName,
    bool Muted,
    bool Incoming,
    string? Failure,
    DateTimeOffset? ConnectedAt,
    CallEndKind EndKind)
{
    public static CallSnapshot Idle { get; } = new(
        CallPhase.Idle,
        "",
        null,
        false,
        false,
        null,
        null,
        CallEndKind.None);

    public bool IsBusy => Phase is CallPhase.Dialing or CallPhase.Ringing or CallPhase.InCall or CallPhase.Incoming;
}
