namespace PtclDialer.Core.Calls;

public sealed record PlaceOutcome(bool Started, bool NeedsConfirm, string? Error)
{
    public static PlaceOutcome StartedOk() => new(true, false, null);

    public static PlaceOutcome Confirm() => new(false, true, null);

    public static PlaceOutcome Fail(string error) => new(false, false, error);
}
