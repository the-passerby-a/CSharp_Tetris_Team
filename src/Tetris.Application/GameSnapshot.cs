using Tetris.Core;

namespace Tetris.Application;

public sealed class GameSnapshot
{
    private readonly GameState _state;

    public GameSnapshot(long version, GameState state)
    {
        if (version < 0) throw new ArgumentOutOfRangeException(nameof(version));
        ArgumentNullException.ThrowIfNull(state);

        Version = version;
        _state = state.Clone();
    }

    public long Version { get; }
    public Board Board => _state.Board.Clone();
    public PiecePlacement? ActivePiece => _state.ActivePiece;
    public IReadOnlyList<string> NextPieces => _state.NextPieces;
    public long Score => _state.Score;
    public int Level => _state.Level;
    public int TotalLines => _state.TotalLines;
    public GamePhase Phase => _state.Phase;

    public GameState CloneState() => _state.Clone();
}
