using Tetris.Core;

namespace Tetris.Application;

public enum SessionMode { SinglePlayer, Spectator, HumanVsAi }

public sealed record SessionCommandResult(
    long Version,
    bool Accepted,
    CommandRejection Rejection,
    IReadOnlyList<GameEvent> Events);

public sealed class GameChangedEventArgs(GameSnapshot snapshot, IReadOnlyList<GameEvent> events) : EventArgs
{
    public GameSnapshot Snapshot { get; } = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
    public IReadOnlyList<GameEvent> Events { get; } = Array.AsReadOnly(
        (events ?? throw new ArgumentNullException(nameof(events))).ToArray());
}

public interface IGameSession : IAsyncDisposable
{
    GameSnapshot Current { get; }
    event EventHandler<GameChangedEventArgs>? Changed;
    Task<SessionCommandResult> SubmitAsync(GameCommand command, CancellationToken cancellationToken = default);
    Task StopAsync();
}
