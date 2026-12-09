using Tetris.Core;

namespace Tetris.Core.Tests;

[TestClass]
public sealed class StateContractTests
{
    [TestMethod]
    public void BoardRejectsCoordinatesOutsideTwelveBySixteen()
    {
        Board board = new();
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => board.GetCell(12, 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => board.GetCell(0, 16));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => board.GetCell(-1, 0));
    }

    [TestMethod]
    public void WithCellReturnsIndependentBoard()
    {
        Board original = new();
        Board updated = original.WithCell(3, 4, "T");

        Assert.IsNull(original.GetCell(3, 4));
        Assert.AreEqual("T", updated.GetCell(3, 4));
    }

    [TestMethod]
    public void GameStateCopiesMutableInputs()
    {
        string[] preview = ["I", "O"];
        string[] bag = ["T", "S"];
        GameState state = new(new Board(), null, preview, new PieceSequenceState(7, bag, 0), 0, 1, 0, GamePhase.Ready);

        preview[0] = "Z";
        bag[0] = "L";

        Assert.AreEqual("I", state.NextPieces[0]);
        Assert.AreEqual("T", state.PieceSequence.Bag[0]);
        Assert.AreEqual("I", state.Clone().NextPieces[0]);
    }

    [TestMethod]
    public void StartDoesNotResetARunningGame()
    {
        GameEngine engine = new();
        GameState ready = engine.CreateInitialState(123);
        GameState running = engine.Apply(ready, new GameCommand(GameCommandKind.Start)).State;
        CommandResult duplicateStart = engine.Apply(running, new GameCommand(GameCommandKind.Start));

        Assert.IsFalse(duplicateStart.Accepted);
        Assert.AreEqual(CommandRejection.InvalidPhase, duplicateStart.Rejection);
        Assert.AreEqual(GamePhase.Running, duplicateStart.State.Phase);
        Assert.AreEqual(running.PieceSequence.RandomState, duplicateStart.State.PieceSequence.RandomState);
    }

    [TestMethod]
    public void HardDropWithoutLineClearKeepsScoreAtZero()
    {
        GameEngine engine = new();
        GameState running = engine.Apply(engine.CreateInitialState(123), new GameCommand(GameCommandKind.Start)).State;
        CommandResult dropped = engine.Apply(running, new GameCommand(GameCommandKind.HardDrop));

        Assert.IsTrue(dropped.Accepted);
        Assert.AreEqual(0L, dropped.State.Score);
        Assert.AreEqual(0, dropped.State.TotalLines);
    }
    [TestMethod]
    public void NoClearedLinesAwardsNoPoints()
    {
        Assert.AreEqual(0L, new DefaultScoringRule().CalculatePoints(0, 1));
    }

    [TestMethod]    public void CommandResultRejectsContradictoryStatus()
    {
        GameState state = new(new Board(), null, [], new PieceSequenceState(7, [], 0), 0, 1, 0, GamePhase.Ready);
        Assert.ThrowsExactly<ArgumentException>(() => new CommandResult(state, true, CommandRejection.Collision, []));
        Assert.ThrowsExactly<ArgumentException>(() => new CommandResult(state, false, CommandRejection.None, []));
    }
}
