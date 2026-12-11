using Microsoft.Data.Sqlite;
using Tetris.Application;

namespace Tetris.Infrastructure;

public sealed class SqliteScoreHistory : IScoreHistory
{
    private readonly string _path;

    public SqliteScoreHistory(string? path = null)
    {
        _path = path ?? Path.Combine(AppContext.BaseDirectory, "Save", "Default", "history.db");
    }

    public Task<StorageFailure> RecordAsync(RoundScore score) => Task.Run(() =>
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            using var connection = Open(SqliteOpenMode.ReadWriteCreate);
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS rounds (
                    round_id TEXT PRIMARY KEY NOT NULL,
                    finished_ms INTEGER NOT NULL,
                    score INTEGER NOT NULL CHECK(score >= 0),
                    level INTEGER NOT NULL CHECK(level >= 1),
                    lines INTEGER NOT NULL CHECK(lines >= 0)
                );
                CREATE INDEX IF NOT EXISTS rounds_ranking ON rounds(score DESC, finished_ms DESC, round_id);
                INSERT INTO rounds(round_id, finished_ms, score, level, lines)
                VALUES ($id, $time, $score, $level, $lines)
                ON CONFLICT(round_id) DO NOTHING;
                """;
            command.Parameters.AddWithValue("$id", score.RoundId.ToString("D"));
            command.Parameters.AddWithValue("$time", score.FinishedAt.ToUnixTimeMilliseconds());
            command.Parameters.AddWithValue("$score", score.Score);
            command.Parameters.AddWithValue("$level", score.Level);
            command.Parameters.AddWithValue("$lines", score.Lines);
            command.ExecuteNonQuery();
            transaction.Commit();
            return StorageFailure.None;
        }
        catch (Exception ex) when (Classify(ex) is { } failure)
        {
            return failure;
        }
    });

    public Task<LeaderboardResult> GetTopTenAsync() => Task.Run(() =>
    {
        try
        {
            // A new installation has no history. Access errors should still be reported.
            try { File.GetAttributes(_path); }
            catch (FileNotFoundException) { return new LeaderboardResult([], StorageFailure.None); }
            catch (DirectoryNotFoundException) { return new LeaderboardResult([], StorageFailure.None); }

            using var connection = Open(SqliteOpenMode.ReadOnly);
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT round_id, finished_ms, score, level, lines FROM rounds
                ORDER BY score DESC, finished_ms DESC, round_id LIMIT 10;
                """;
            using var reader = command.ExecuteReader();
            var scores = new List<RoundScore>();
            while (reader.Read())
            {
                scores.Add(new RoundScore(Guid.Parse(reader.GetString(0)),
                    DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(1)),
                    reader.GetInt64(2), checked((int)reader.GetInt64(3)), checked((int)reader.GetInt64(4))));
            }
            return new LeaderboardResult(scores, StorageFailure.None);
        }
        catch (Exception ex) when (Classify(ex) is { } failure)
        {
            return new LeaderboardResult([], failure);
        }
    });

    private SqliteConnection Open(SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = _path, Mode = mode, DefaultTimeout = 1, Pooling = false
        }.ToString());
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static StorageFailure? Classify(Exception ex) => ex switch
    {
        SqliteException { SqliteErrorCode: 5 or 6 } => StorageFailure.Busy,
        SqliteException { SqliteErrorCode: 3 or 8 } or UnauthorizedAccessException => StorageFailure.AccessDenied,
        SqliteException { SqliteErrorCode: 1 or 11 or 19 or 26 } or FormatException or
            InvalidCastException or InvalidOperationException or ArgumentOutOfRangeException or OverflowException
            => StorageFailure.InvalidData,
        SqliteException or IOException => StorageFailure.IoError,
        _ => null
    };
}
