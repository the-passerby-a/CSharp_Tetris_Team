using Tetris.Core;

namespace Tetris.Application;

public sealed class AgentDecision
{
    public AgentDecision(long observedVersion, IEnumerable<GameCommand> commands)
    {
        if (observedVersion < 0) throw new ArgumentOutOfRangeException(nameof(observedVersion));
        ArgumentNullException.ThrowIfNull(commands);
        ObservedVersion = observedVersion;
        Commands = Array.AsReadOnly(commands.ToArray());
    }

    public long ObservedVersion { get; }
    public IReadOnlyList<GameCommand> Commands { get; }
}

public interface IAgent
{
    Task<AgentDecision> DecideAsync(GameSnapshot snapshot, CancellationToken cancellationToken);
}
