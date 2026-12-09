namespace Tetris.Core;

public enum GameCommandKind
{
    Start, Restart, MoveLeft, MoveRight, RotateClockwise, RotateCounterclockwise,
    SoftDrop, HardDrop, Hold, Tick, AdvanceTime, TogglePause
}

public readonly record struct GameCommand(GameCommandKind Kind, TimeSpan Elapsed = default)
{
    public static GameCommand Advance(TimeSpan elapsed) => new(GameCommandKind.AdvanceTime, elapsed);
}

public enum CommandRejection { None, InvalidPhase, Collision, InvalidCommand }
public enum GameEventKind { Started, PieceHeld, PieceLocked, LinesCleared, ScoreChanged, LevelChanged, Paused, Resumed, GameOver }
public readonly record struct GameEvent(GameEventKind Kind, int Amount = 0);

public sealed class CommandResult
{
    public CommandResult(GameState state, bool accepted, CommandRejection rejection, IEnumerable<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(events);
        if (accepted == (rejection != CommandRejection.None)) throw new ArgumentException("Accepted commands require no rejection; rejected commands require a reason.");
        State = state.Clone(); Accepted = accepted; Rejection = rejection; Events = Array.AsReadOnly(events.ToArray());
    }
    public GameState State { get; }
    public bool Accepted { get; }
    public CommandRejection Rejection { get; }
    public IReadOnlyList<GameEvent> Events { get; }
}

public interface IGameEngine
{
    GameState CreateInitialState(int seed);
    CommandResult Apply(GameState state, GameCommand command);
}

public interface IPieceCatalog
{
    IReadOnlyCollection<string> PieceIds { get; }
    bool TryGet(string id, out PieceDefinition? definition);
}

public interface IScoringRule { long CalculatePoints(int clearedLines, int level); }
public interface ILevelSpeedRule { int GetLevel(int totalLines); TimeSpan GetDropInterval(int level); }
