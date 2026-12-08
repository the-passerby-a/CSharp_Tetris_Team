namespace Tetris.Core;

public sealed class PieceSequenceState
{
    private readonly IReadOnlyList<string> _bag;

    public PieceSequenceState(ulong randomState, IEnumerable<string> bag, int nextIndex)
    {
        ArgumentNullException.ThrowIfNull(bag);
        string[] copy = bag.ToArray();
        if (copy.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("The bag contains an empty piece ID.", nameof(bag));
        if (nextIndex < 0 || nextIndex > copy.Length)
            throw new ArgumentOutOfRangeException(nameof(nextIndex));

        RandomState = randomState;
        _bag = Array.AsReadOnly(copy);
        NextIndex = nextIndex;
    }

    public ulong RandomState { get; }
    public IReadOnlyList<string> Bag => _bag;
    public int NextIndex { get; }

    public PieceSequenceState Clone() => new(RandomState, _bag, NextIndex);
}
