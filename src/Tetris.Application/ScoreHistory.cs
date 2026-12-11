namespace Tetris.Application;

public sealed record RoundScore(Guid RoundId, DateTimeOffset FinishedAt, long Score, int Level, int Lines);

public sealed record LeaderboardResult(IReadOnlyList<RoundScore> Scores, StorageFailure Failure);

public interface IScoreHistory
{
    Task<StorageFailure> RecordAsync(RoundScore score);
    Task<LeaderboardResult> GetTopTenAsync();
}
