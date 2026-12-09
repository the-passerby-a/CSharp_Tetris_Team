namespace Tetris.Core;

public sealed record GameTuningOptions
{
    public int InitialDropIntervalMs { get; init; } = 300;
    public int MaximumSpeedIntervalMs { get; init; } = 150;
    public int SpeedCapLevel { get; init; } = 10;
    public int LockDelayMs { get; init; } = 500;
    public int MaximumLockResets { get; init; } = 15;
    public int KeyRepeatIntervalMs { get; init; } = 500;
    public int SoftDropRepeatIntervalMs { get; init; } = 35;
    public int AiDecisionBudgetMs { get; init; } = 100;
    public int AiCommandBatchLimit { get; init; } = 32;

    public GameTuningOptions Validate()
    {
        if (MaximumSpeedIntervalMs <= 0 || InitialDropIntervalMs < MaximumSpeedIntervalMs || SpeedCapLevel < 2 ||
            LockDelayMs < 0 || MaximumLockResets < 0 || KeyRepeatIntervalMs < 50 || SoftDropRepeatIntervalMs < 10 || AiDecisionBudgetMs < 1 || AiCommandBatchLimit < 1)
            throw new ArgumentOutOfRangeException(nameof(GameTuningOptions), "One or more tuning values are invalid.");
        return this;
    }
}


