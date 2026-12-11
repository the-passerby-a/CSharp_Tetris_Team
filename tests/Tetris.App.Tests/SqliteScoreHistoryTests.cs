using Microsoft.Data.Sqlite;
using Tetris.Application;
using Tetris.Infrastructure;

namespace Tetris.App.Tests;

[TestClass]
public sealed class SqliteScoreHistoryTests
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "tetris-history-" + Guid.NewGuid());
    private string Database => Path.Combine(_folder, "history.db");
    private SqliteScoreHistory Store => new(Database);
    private static RoundScore Round(int number, long score = 0) =>
        new(Guid.NewGuid(), DateTimeOffset.UnixEpoch.AddSeconds(number), score, 1 + number / 10, number);

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [TestMethod]
    public async Task FirstLaunchHasAnEmptyLeaderboard()
    {
        var result = await Store.GetTopTenAsync();
        Assert.AreEqual(StorageFailure.None, result.Failure);
        Assert.IsEmpty(result.Scores);
    }

    [TestMethod]
    public async Task ReloadKeepsTopTenInNumericOrderWithRecentTiesFirst()
    {
        var games = Enumerable.Range(0, 14).Select(i => Round(i, i / 3 * 100L)).ToArray();
        foreach (var game in games.Reverse())
            Assert.AreEqual(StorageFailure.None, await Store.RecordAsync(game));

        var result = await new SqliteScoreHistory(Database).GetTopTenAsync();
        Assert.AreEqual(StorageFailure.None, result.Failure);
        CollectionAssert.AreEqual(games.Reverse().Take(10).ToArray(), result.Scores.ToArray());
    }

    [TestMethod]
    public async Task RetryingOneRoundDoesNotDiscardAnotherIdenticalZeroScore()
    {
        var first = Round(0);
        var second = first with { RoundId = Guid.NewGuid() };
        foreach (var game in new[] { first, first, second })
            Assert.AreEqual(StorageFailure.None, await Store.RecordAsync(game));
        var result = await Store.GetTopTenAsync();
        CollectionAssert.AreEquivalent(new[] { first, second }, result.Scores.ToArray());
    }

    [TestMethod]
    public async Task CorruptDatabaseReportsFailureAndPreservesOriginalBytes()
    {
        Directory.CreateDirectory(_folder);
        byte[] original = "damaged leaderboard database"u8.ToArray();
        await File.WriteAllBytesAsync(Database, original);
        Assert.AreEqual(StorageFailure.InvalidData, (await Store.GetTopTenAsync()).Failure);
        Assert.AreEqual(StorageFailure.InvalidData, await Store.RecordAsync(Round(1)));
        CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(Database));
    }

    [TestMethod]
    public async Task ExclusiveLockReturnsBusyAndAllowsSavingAfterUnlock()
    {
        var prior = Round(1);
        var next = Round(2);
        Assert.AreEqual(StorageFailure.None, await Store.RecordAsync(prior));
        using (var blocker = new SqliteConnection(new SqliteConnectionStringBuilder
               { DataSource = Database, Pooling = false }.ToString()))
        {
            blocker.Open();
            using var command = blocker.CreateCommand();
            command.CommandText = "BEGIN EXCLUSIVE";
            command.ExecuteNonQuery();
            Assert.AreEqual(StorageFailure.Busy, await Store.RecordAsync(next));
            Assert.AreEqual(StorageFailure.Busy, (await Store.GetTopTenAsync()).Failure);
        }
        Assert.AreEqual(StorageFailure.None, await Store.RecordAsync(next));
        CollectionAssert.AreEquivalent(new[] { prior, next }, (await Store.GetTopTenAsync()).Scores.ToArray());
    }

    [TestMethod]
    public async Task FileBlockingSaveDirectoryIsReported()
    {
        await File.WriteAllTextAsync(_folder, "keep");
        try
        {
            Assert.AreEqual(StorageFailure.IoError, await Store.RecordAsync(Round(1)));
            Assert.AreEqual("keep", await File.ReadAllTextAsync(_folder));
        }
        finally { File.Delete(_folder); }
    }
}
