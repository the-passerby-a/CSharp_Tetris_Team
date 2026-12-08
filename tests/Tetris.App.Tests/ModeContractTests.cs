using Tetris.Application;
using Tetris.Core;

namespace Tetris.App.Tests;

[TestClass]
public sealed class ModeContractTests
{
    [TestMethod]
    public void HumanVsAiNeedsTwoBoards()
    {
        GameSnapshot board = CreateSnapshot();
        Assert.ThrowsExactly<ArgumentException>(() => new ModeSnapshot(SessionMode.HumanVsAi, board));
        Assert.IsNotNull(new ModeSnapshot(SessionMode.HumanVsAi, board, CreateSnapshot()).Opponent);
    }

    [TestMethod]
    public void SinglePlayerCannotReceiveOpponentBoard()
    {
        GameSnapshot board = CreateSnapshot();
        Assert.ThrowsExactly<ArgumentException>(() => new ModeSnapshot(SessionMode.SinglePlayer, board, CreateSnapshot()));
    }

    private static GameSnapshot CreateSnapshot() => new(0,
        new GameState(new Board(), null, [], new PieceSequenceState(1, [], 0), 0, 1, 0, GamePhase.Ready));
}
