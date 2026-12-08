using Tetris.Application;
using Tetris.Core;

namespace Tetris.App.Tests;

[TestClass]
public sealed class SnapshotContractTests
{
    [TestMethod]
    public void SnapshotDoesNotExposeWritableBoard()
    {
        GameState state = new(new Board(), null, ["I"], new PieceSequenceState(42, [], 0), 0, 1, 0, GamePhase.Ready);
        GameSnapshot snapshot = new(1, state);

        Board changed = snapshot.Board.WithCell(0, 0, "I");

        Assert.AreEqual("I", changed.GetCell(0, 0));
        Assert.IsNull(snapshot.Board.GetCell(0, 0));
        Assert.IsNull(snapshot.CloneState().Board.GetCell(0, 0));
    }

    [TestMethod]
    public void AgentDecisionCopiesCommandList()
    {
        GameCommand[] commands = [new(GameCommandKind.MoveLeft)];
        AgentDecision decision = new(2, commands);

        commands[0] = new(GameCommandKind.HardDrop);

        Assert.AreEqual(GameCommandKind.MoveLeft, decision.Commands[0].Kind);
    }
}
