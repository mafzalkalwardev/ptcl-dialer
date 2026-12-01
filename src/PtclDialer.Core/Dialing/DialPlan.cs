namespace PtclDialer.Core.Dialing;

public sealed record DialPlan(
    bool Ok,
    string Stored,
    string DialString,
    bool NeedsInternationalConfirm,
    string? Error)
{
    public static DialPlan Valid(string stored, string dialString, bool needsInternationalConfirm) =>
        new(true, stored, dialString, needsInternationalConfirm, null);

    public static DialPlan Invalid(string error) =>
        new(false, "", "", false, error);
}
