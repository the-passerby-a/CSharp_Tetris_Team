using System.Xml.Linq;
using Tetris.Application;
using Tetris.Infrastructure;

namespace Tetris.App.Tests;

[TestClass]
public sealed class XmlHighScoreStoreTests
{
    private string _directory = null!;
    private string _path = null!;
    private XmlHighScoreStore _store = null!;

    [TestInitialize]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), "tetris-highscore-tests", Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_directory, "Save", "Default", "highscore.xml");
        _store = new XmlHighScoreStore(_path);
    }

    [TestCleanup]
    public void CleanUp()
    {
        if (!Directory.Exists(_directory)) return;
        foreach (string path in Directory.EnumerateFiles(_directory, "*", SearchOption.AllDirectories))
            File.SetAttributes(path, FileAttributes.Normal);
        Directory.Delete(_directory, recursive: true);
    }

    [TestMethod]
    public async Task MissingFileReturnsZeroAndFirstScoreSurvivesReload()
    {
        var missing = await _store.LoadAsync();
        Assert.AreEqual(StorageFailure.Missing, missing.Failure);
        Assert.AreEqual(0L, missing.Score);
        Assert.IsTrue((await _store.SaveAsync(500)).Succeeded);
        var loaded = await new XmlHighScoreStore(_path).LoadAsync();
        Assert.IsTrue(loaded.Succeeded);
        Assert.AreEqual(500L, loaded.Score);
        var xml = XDocument.Load(_path);
        Assert.AreEqual("1", (string?)xml.Root?.Attribute("Version"));
        Assert.AreEqual("500", (string?)xml.Root?.Element("Score"));
    }

    [TestMethod]
    public async Task LowerScoreNeverReplacesExistingRecord()
    {
        await _store.SaveAsync(500);
        Assert.IsTrue((await _store.SaveAsync(100)).Succeeded);
        Assert.AreEqual(500L, (await _store.LoadAsync()).Score);
        Assert.IsFalse(Directory.EnumerateFiles(Path.GetDirectoryName(_path)!, "*.tmp").Any());
    }

    [TestMethod]
    [DataRow("<HighScore>")]
    [DataRow("<HighScore Version=\"2\"><Score>100</Score></HighScore>")]
    [DataRow("<HighScore Version=\"1\"><Score>-1</Score></HighScore>")]
    [DataRow("<HighScore Version=\"1\"><Score>999999999999999999999</Score></HighScore>")]
    [DataRow("<!DOCTYPE x [<!ENTITY y '100'>]><HighScore Version=\"1\"><Score>&y;</Score></HighScore>")]
    public async Task InvalidFileIsReportedAndNeverOverwritten(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        await File.WriteAllTextAsync(_path, content);
        var result = await _store.LoadAsync();
        Assert.AreEqual(StorageFailure.InvalidData, result.Failure);
        Assert.AreEqual(0L, result.Score);
        Assert.AreEqual(StorageFailure.InvalidData, (await _store.SaveAsync(200)).Failure);
        Assert.AreEqual(content, await File.ReadAllTextAsync(_path));
    }

    [TestMethod]
    public async Task ExclusiveFileLockReturnsBusyForReadAndWrite()
    {
        await _store.SaveAsync(100);
        using (var held = new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.AreEqual(StorageFailure.Busy, (await _store.LoadAsync()).Failure);
            Assert.AreEqual(StorageFailure.Busy, (await _store.SaveAsync(200)).Failure);
        }
        Assert.AreEqual(100L, (await _store.LoadAsync()).Score);
        Assert.IsTrue((await _store.SaveAsync(200)).Succeeded);
        Assert.AreEqual(200L, (await _store.LoadAsync()).Score);
    }

    [TestMethod]
    public async Task ReadOnlyScoreFileKeepsPreviousRecord()
    {
        await _store.SaveAsync(100);
        File.SetAttributes(_path, FileAttributes.ReadOnly);
        var result = await _store.SaveAsync(300);
        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual(100L, (await _store.LoadAsync()).Score);
    }
    [TestMethod]
    public async Task UnwritableTargetReturnsFailureWithoutCrashing()
    {
        Directory.CreateDirectory(_path);
        var result = await _store.SaveAsync(300);
        Assert.IsFalse(result.Succeeded);
        Assert.AreNotEqual(StorageFailure.None, result.Failure);
        Assert.IsTrue(Directory.Exists(_path));
    }

    [TestMethod]
    public async Task RejectsNegativeScoreAndHonorsCancellation()
    {
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => _store.SaveAsync(-1));
        using var canceled = new CancellationTokenSource();
        canceled.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => _store.LoadAsync(canceled.Token));
    }
}
