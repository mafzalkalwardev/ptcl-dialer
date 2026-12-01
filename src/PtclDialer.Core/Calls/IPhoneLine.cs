namespace PtclDialer.Core.Calls;

public interface IPhoneLine : IAsyncDisposable
{
    CallSnapshot Snapshot { get; }

    event Action<CallSnapshot>? Changed;

    Task StartAsync(CancellationToken cancellationToken = default);

    Task PlaceAsync(string dialString, string? displayName, CancellationToken cancellationToken = default);

    Task AnswerAsync(CancellationToken cancellationToken = default);

    Task HangupAsync(CancellationToken cancellationToken = default);

    Task SendDtmfAsync(char digit, CancellationToken cancellationToken = default);

    void SetMuted(bool muted);
}
