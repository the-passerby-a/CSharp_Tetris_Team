using Tetris.Core;

namespace Tetris.Core.Tests;

[TestClass]
public sealed class GameEngineRuleTests
{
    private static readonly GameEngine Engine = new();

    private static GameState Running(Board board, PiecePlacement piece, int lines = 0, long score = 0,
        string nextPiece = "O") => new(board, piece, [nextPiece], new PieceSequenceState(123, [], 0),
            score, lines / 10 + 1, lines, GamePhase.Running);

    [TestMethod]
    public void WallAndStackCollisionsRejectMovementWithoutChangingState()
    {
        GameState wall = Running(new Board(), new PiecePlacement("O", 0, 5, 0));
        CommandResult left = Engine.Apply(wall, new GameCommand(GameCommandKind.MoveLeft));
        Assert.IsFalse(left.Accepted);
        Assert.AreEqual(CommandRejection.Collision, left.Rejection);
        Assert.AreEqual(wall.ActivePiece, left.State.ActivePiece);

        Board board = new Board().WithCell(4, 5, "T");
        GameState stacked = Running(board, new PiecePlacement("O", 5, 5, 0));
        CommandResult blocked = Engine.Apply(stacked, new GameCommand(GameCommandKind.MoveLeft));
        Assert.IsFalse(blocked.Accepted);
        Assert.AreEqual(CommandRejection.Collision, blocked.Rejection);
        Assert.AreEqual("T", blocked.State.Board.GetCell(4, 5));
        Assert.IsNull(stacked.Board.GetCell(5, 5));
    }

    [TestMethod]
    public void RotationUsesWallKickAndCanBeUndone()
    {
        GameState state = Running(new Board(), new PiecePlacement("T", 0, 5, 1));
        CommandResult rotated = Engine.Apply(state, new GameCommand(GameCommandKind.RotateCounterclockwise));
        Assert.IsTrue(rotated.Accepted);
        Assert.AreEqual(0, rotated.State.ActivePiece!.Value.Rotation);
        Assert.AreEqual(1, rotated.State.ActivePiece!.Value.X);
        Assert.AreEqual(0, state.ActivePiece!.Value.X);

        CommandResult reversed = Engine.Apply(rotated.State, new GameCommand(GameCommandKind.RotateClockwise));
        Assert.IsTrue(reversed.Accepted);
        Assert.AreEqual(1, reversed.State.ActivePiece!.Value.Rotation);
    }

    [TestMethod]
    public void GravityMovesOneRowOnlyAfterConfiguredInterval()
    {
        GameState state = Running(new Board(), new PiecePlacement("O", 5, 3, 0));
        GameState before = Engine.Apply(state, GameCommand.Advance(TimeSpan.FromMilliseconds(299))).State;
        Assert.AreEqual(3, before.ActivePiece!.Value.Y);
        GameState after = Engine.Apply(before, GameCommand.Advance(TimeSpan.FromMilliseconds(1))).State;
        Assert.AreEqual(4, after.ActivePiece!.Value.Y);
        Assert.AreEqual(3, state.ActivePiece!.Value.Y);
    }

    [TestMethod]
    public void HardDropLocksPieceWithoutAwardingDropPoints()
    {
        GameState state = Running(new Board(), new PiecePlacement("O", 5, 1, 0));
        CommandResult result = Engine.Apply(state, new GameCommand(GameCommandKind.HardDrop));
        Assert.IsTrue(result.Accepted);
        Assert.AreEqual("O", result.State.Board.GetCell(5, 14));
        Assert.AreEqual("O", result.State.Board.GetCell(6, 15));
        Assert.AreEqual(0L, result.State.Score);
        Assert.IsTrue(result.Events.Any(e => e.Kind == GameEventKind.PieceLocked));
    }

    [TestMethod]
    public void ClearingOneLineAwardsExactlyOneHundredPoints()
    {
        Board board = new();
        for (int x = 0; x < Board.Width; x++)
            if (x is not (5 or 6)) board = board.WithCell(x, 15, "J");
        GameState state = Running(board, new PiecePlacement("O", 5, 12, 0));
        CommandResult result = Engine.Apply(state, new GameCommand(GameCommandKind.HardDrop));
        Assert.AreEqual(100L, result.State.Score);
        Assert.AreEqual(1, result.State.TotalLines);
        Assert.AreEqual("O", result.State.Board.GetCell(5, 15));
        Assert.IsNull(result.State.Board.GetCell(0, 15));
        Assert.IsTrue(result.Events.Any(e => e.Kind == GameEventKind.LinesCleared && e.Amount == 1));
        Assert.IsTrue(result.Events.Any(e => e.Kind == GameEventKind.ScoreChanged && e.Amount == 100));
    }

    [TestMethod]
    public void ClearingTwoLinesAtLevelBoundaryAwardsTwoHundredAndLevelsUp()
    {
        Board board = new();
        for (int y = 14; y <= 15; y++)
            for (int x = 0; x < Board.Width; x++)
                if (x != 5) board = board.WithCell(x, y, "J");
        GameState state = Running(board, new PiecePlacement("I", 5, 11, 1), lines: 9, score: 300);
        CommandResult result = Engine.Apply(state, new GameCommand(GameCommandKind.HardDrop));
        Assert.AreEqual(500L, result.State.Score);
        Assert.AreEqual(11, result.State.TotalLines);
        Assert.AreEqual(2, result.State.Level);
        Assert.AreEqual("I", result.State.Board.GetCell(5, 15));
        Assert.IsNull(result.State.Board.GetCell(0, 15));
        Assert.IsTrue(result.Events.Any(e => e.Kind == GameEventKind.LinesCleared && e.Amount == 2));
        Assert.IsTrue(result.Events.Any(e => e.Kind == GameEventKind.ScoreChanged && e.Amount == 200));
        Assert.IsTrue(result.Events.Any(e => e.Kind == GameEventKind.LevelChanged && e.Amount == 2));
    }

    [TestMethod]
    public void LevelSpeedDecreasesUntilCapAndConfigurationCannotInvertIt()
    {
        LinearLevelSpeedRule rule = new(300, 150, 10);
        Assert.AreEqual(1, rule.GetLevel(9));
        Assert.AreEqual(2, rule.GetLevel(10));
        Assert.AreEqual(TimeSpan.FromMilliseconds(300), rule.GetDropInterval(1));
        Assert.AreEqual(TimeSpan.FromMilliseconds(150), rule.GetDropInterval(10));
        Assert.AreEqual(TimeSpan.FromMilliseconds(150), rule.GetDropInterval(11));
        for (int level = 1; level < 11; level++)
            Assert.IsTrue(rule.GetDropInterval(level + 1) <= rule.GetDropInterval(level));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new LinearLevelSpeedRule(100, 150, 10));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new GameTuningOptions
            { InitialDropIntervalMs = 100, MaximumSpeedIntervalMs = 150 }.Validate());
    }

    [TestMethod]
    public void PauseRejectsMovementAndTimeUntilResumed()
    {
        GameState state = Running(new Board(), new PiecePlacement("O", 5, 3, 0));
        GameState paused = Engine.Apply(state, new GameCommand(GameCommandKind.TogglePause)).State;
        Assert.AreEqual(GamePhase.Paused, paused.Phase);
        Assert.AreEqual(CommandRejection.InvalidPhase,
            Engine.Apply(paused, GameCommand.Advance(TimeSpan.FromMilliseconds(300))).Rejection);
        Assert.AreEqual(CommandRejection.InvalidPhase,
            Engine.Apply(paused, new GameCommand(GameCommandKind.MoveLeft)).Rejection);
        GameState resumed = Engine.Apply(paused, new GameCommand(GameCommandKind.TogglePause)).State;
        Assert.AreEqual(GamePhase.Running, resumed.Phase);
        Assert.AreEqual(4, Engine.Apply(resumed, GameCommand.Advance(TimeSpan.FromMilliseconds(300)))
            .State.ActivePiece!.Value.Y);
    }

    [TestMethod]
    public void GroundedPieceWaitsForLockDelayAndHardDropDoesNotWait()
    {
        GameState grounded = Running(new Board(), new PiecePlacement("O", 5, 14, 0));
        GameState waiting = Engine.Apply(grounded, GameCommand.Advance(TimeSpan.FromMilliseconds(499))).State;
        Assert.AreEqual(GamePhase.Running, waiting.Phase);
        Assert.AreEqual(14, waiting.ActivePiece!.Value.Y);
        Assert.IsNull(waiting.Board.GetCell(5, 15));

        GameState locked = Engine.Apply(waiting, GameCommand.Advance(TimeSpan.FromMilliseconds(1))).State;
        Assert.AreEqual("O", locked.Board.GetCell(5, 15));
        Assert.AreNotEqual(grounded.ActivePiece, locked.ActivePiece);

        GameState immediate = Engine.Apply(grounded, new GameCommand(GameCommandKind.HardDrop)).State;
        Assert.AreEqual("O", immediate.Board.GetCell(5, 15));
    }
    [TestMethod]
    public void NewPieceStartsItsOwnGravityClockAfterTimedLock()
    {
        GameState grounded = Running(new Board(), new PiecePlacement("O", 5, 14, 0));
        CommandResult result = Engine.Apply(grounded, GameCommand.Advance(TimeSpan.FromMilliseconds(500)));
        Assert.IsTrue(result.Accepted);
        Assert.AreEqual("O", result.State.Board.GetCell(5, 15));
        Assert.AreEqual(1, result.State.ActivePiece!.Value.Y);
        Assert.AreEqual(0d, result.State.GravityRemainderMs, 0.001);
        Assert.AreEqual(0d, result.State.LockElapsedMs, 0.001);
    }

    [TestMethod]
    public void SquareRotationKeepsOccupiedCellsInPlace()
    {
        GameState state = Running(new Board(), new PiecePlacement("O", 0, 5, 0));
        CommandResult result = Engine.Apply(state, new GameCommand(GameCommandKind.RotateClockwise));
        Assert.IsTrue(result.Accepted);
        Assert.AreEqual(state.ActivePiece!.Value.X, result.State.ActivePiece!.Value.X);
        StandardPieceCatalog catalog = new();
        Assert.IsTrue(catalog.TryGet("O", out PieceDefinition? square));
        var before = square!.Rotations[state.ActivePiece!.Value.Rotation]
            .Select(c => (X: state.ActivePiece.Value.X + c.X, Y: state.ActivePiece.Value.Y + c.Y))
            .OrderBy(c => c.X).ThenBy(c => c.Y).ToArray();
        var after = square.Rotations[result.State.ActivePiece!.Value.Rotation]
            .Select(c => (X: result.State.ActivePiece.Value.X + c.X, Y: result.State.ActivePiece.Value.Y + c.Y))
            .OrderBy(c => c.X).ThenBy(c => c.Y).ToArray();
        CollectionAssert.AreEqual(before, after);
    }
    [TestMethod]
    public void SpawnCollisionEndsGameAndFurtherMovementIsRejected()
    {
        Board board = new Board().WithCell(5, 1, "J");
        GameState state = Running(board, new PiecePlacement("O", 5, 12, 0));
        CommandResult result = Engine.Apply(state, new GameCommand(GameCommandKind.HardDrop));
        Assert.AreEqual(GamePhase.GameOver, result.State.Phase);
        Assert.IsNull(result.State.ActivePiece);
        Assert.IsTrue(result.Events.Any(e => e.Kind == GameEventKind.GameOver));
        Assert.AreEqual(CommandRejection.InvalidPhase,
            Engine.Apply(result.State, new GameCommand(GameCommandKind.MoveLeft)).Rejection);
    }
}
