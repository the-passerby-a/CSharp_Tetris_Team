using Tetris.Core;

namespace Tetris.Application;

public enum StorageFailure { None, Missing, InvalidData, AccessDenied, Busy, IoError }

public sealed record HighScoreLoadResult(long Score, StorageFailure Failure)
{
    public bool Succeeded => Failure == StorageFailure.None;
}

public sealed record HighScoreSaveResult(StorageFailure Failure)
{
    public bool Succeeded => Failure == StorageFailure.None;
}

public interface IHighScoreStore
{
    Task<HighScoreLoadResult> LoadAsync(CancellationToken cancellationToken = default);
    Task<HighScoreSaveResult> SaveAsync(long score, CancellationToken cancellationToken = default);
}

public sealed class GameRuleSet
{
    public GameRuleSet(IPieceCatalog pieces, IScoringRule scoring, ILevelSpeedRule speed)
    {
        Pieces = pieces ?? throw new ArgumentNullException(nameof(pieces));
        Scoring = scoring ?? throw new ArgumentNullException(nameof(scoring));
        Speed = speed ?? throw new ArgumentNullException(nameof(speed));
    }

    public IPieceCatalog Pieces { get; }
    public IScoringRule Scoring { get; }
    public ILevelSpeedRule Speed { get; }
}

public sealed record ConfigurationLoadResult(GameRuleSet Rules, bool UsedFallback, string? Diagnostic);

public interface IGameConfigurationLoader
{
    Task<ConfigurationLoadResult> LoadAsync(CancellationToken cancellationToken = default);
}
