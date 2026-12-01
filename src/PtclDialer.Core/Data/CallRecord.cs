namespace PtclDialer.Core.Data;

public sealed record CallRecord(
    long Id,
    string Number,
    string? DisplayName,
    string Direction,
    string Result,
    DateTimeOffset StartedUtc,
    DateTimeOffset EndedUtc,
    long? ContactId);
