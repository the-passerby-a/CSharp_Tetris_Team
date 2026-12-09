namespace Tetris.Core;

public enum GamePhase { Ready, Running, Paused, GameOver }

public sealed class GameState
{
    private readonly IReadOnlyList<string> _nextPieces;

    public GameState(Board board, PiecePlacement? activePiece, IEnumerable<string> nextPieces,
        PieceSequenceState pieceSequence, long score, int level, int totalLines, GamePhase phase,
        string? heldPieceId = null, bool canHold = true, int lockResets = 0, double gravityRemainderMs = 0,
        double lockElapsedMs = 0)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(nextPieces);
        ArgumentNullException.ThrowIfNull(pieceSequence);
        string[] preview = nextPieces.ToArray();
        if (preview.Any(string.IsNullOrWhiteSpace)) throw new ArgumentException("Preview IDs cannot be empty.", nameof(nextPieces));
        if (activePiece is { } active && string.IsNullOrWhiteSpace(active.PieceId)) throw new ArgumentException("Active piece ID is required.", nameof(activePiece));
        if (score < 0 || level < 1 || totalLines < 0 || lockResets < 0 || !double.IsFinite(gravityRemainderMs) || gravityRemainderMs < 0 || !double.IsFinite(lockElapsedMs) || lockElapsedMs < 0)
            throw new ArgumentOutOfRangeException(nameof(score), "Game state values are outside their valid ranges.");
        if (heldPieceId is not null && string.IsNullOrWhiteSpace(heldPieceId)) throw new ArgumentException("Held piece ID cannot be blank.", nameof(heldPieceId));
        if (!Enum.IsDefined(phase)) throw new ArgumentOutOfRangeException(nameof(phase));
        Board = board.Clone(); ActivePiece = activePiece; _nextPieces = Array.AsReadOnly(preview);
        PieceSequence = pieceSequence.Clone(); Score = score; Level = level; TotalLines = totalLines; Phase = phase;
        HeldPieceId = heldPieceId; CanHold = canHold; LockResets = lockResets;
        GravityRemainderMs = gravityRemainderMs; LockElapsedMs = lockElapsedMs;
    }

    public Board Board { get; }
    public PiecePlacement? ActivePiece { get; }
    public IReadOnlyList<string> NextPieces => _nextPieces;
    public PieceSequenceState PieceSequence { get; }
    public long Score { get; }
    public int Level { get; }
    public int TotalLines { get; }
    public GamePhase Phase { get; }
    public string? HeldPieceId { get; }
    public bool CanHold { get; }
    public int LockResets { get; }
    public double GravityRemainderMs { get; }
    public double LockElapsedMs { get; }

    public GameState Clone() => new(Board, ActivePiece, _nextPieces, PieceSequence, Score, Level, TotalLines, Phase,
        HeldPieceId, CanHold, LockResets, GravityRemainderMs, LockElapsedMs);
}
