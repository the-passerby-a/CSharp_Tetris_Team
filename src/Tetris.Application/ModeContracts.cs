using Tetris.Core;

namespace Tetris.Application;

public sealed class ModeSnapshot
{
    public ModeSnapshot(SessionMode mode, GameSnapshot primary, GameSnapshot? opponent = null)
    {
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        Primary = primary ?? throw new ArgumentNullException(nameof(primary));
        if (mode == SessionMode.HumanVsAi && opponent is null)
            throw new ArgumentException("Human-vs-AI mode requires an opponent board.", nameof(opponent));
        if (mode != SessionMode.HumanVsAi && opponent is not null)
            throw new ArgumentException("Only human-vs-AI mode has an opponent board.", nameof(opponent));

        Mode = mode;
        Opponent = opponent;
    }

    public SessionMode Mode { get; }
    public GameSnapshot Primary { get; }
    public GameSnapshot? Opponent { get; }
}

public sealed class ModeChangedEventArgs(ModeSnapshot snapshot) : EventArgs
{
    public ModeSnapshot Snapshot { get; } = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
}

public interface IGameSessionFactory
{
    IGameSession Create(GameRuleSet rules, int seed);
}

public interface IGameCoordinator : IAsyncDisposable
{
    ModeSnapshot Current { get; }
    event EventHandler<ModeChangedEventArgs>? Changed;
    Task SwitchModeAsync(SessionMode mode, int seed, CancellationToken cancellationToken = default);
    Task<SessionCommandResult> SubmitHumanAsync(GameCommand command, CancellationToken cancellationToken = default);
    Task StopAsync();
}
