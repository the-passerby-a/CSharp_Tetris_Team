namespace Tetris.Core;

public enum GamePhase { Ready, Running, Paused, GameOver }

public sealed class GameState
{
    private readonly IReadOnlyList<string> _nextPieces;

    public GameState(
        Board board,
        PiecePlacement? activePiece,
        IEnumerable<string> nextPieces,
        PieceSequenceState pieceSequence,
        long score,
        int level,
        int totalLines,
        GamePhase phase)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(nextPieces);
        ArgumentNullException.ThrowIfNull(pieceSequence);
        string[] preview = nextPieces.ToArray();
        if (preview.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("The preview contains an empty piece ID.", nameof(nextPieces));
        if (activePiece is { } active && string.IsNullOrWhiteSpace(active.PieceId))
            throw new ArgumentException("An active piece ID is required.", nameof(activePiece));
        if (score < 0) throw new ArgumentOutOfRangeException(nameof(score));
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
        if (totalLines < 0) throw new ArgumentOutOfRangeException(nameof(totalLines));
        if (!Enum.IsDefined(phase)) throw new ArgumentOutOfRangeException(nameof(phase));

        Board = board.Clone();
        ActivePiece = activePiece;
        _nextPieces = Array.AsReadOnly(preview);
        PieceSequence = pieceSequence.Clone();
        Score = score;
        Level = level;
        TotalLines = totalLines;
        Phase = phase;
    }

    public Board Board { get; }
    public PiecePlacement? ActivePiece { get; }
    public IReadOnlyList<string> NextPieces => _nextPieces;
    public PieceSequenceState PieceSequence { get; }
    public long Score { get; }
    public int Level { get; }
    public int TotalLines { get; }
    public GamePhase Phase { get; }

    public GameState Clone() => new(Board, ActivePiece, _nextPieces, PieceSequence, Score, Level, TotalLines, Phase);
}
