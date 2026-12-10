namespace Tetris.Core;

public sealed class StandardPieceCatalog : IPieceCatalog
{
    private readonly Dictionary<string, PieceDefinition> _pieces;
    public StandardPieceCatalog()
    {
        _pieces = new Dictionary<string, PieceDefinition>(StringComparer.Ordinal)
        {
            ["I"] = Def("I", [(-1,0),(0,0),(1,0),(2,0)]),
            ["O"] = Def("O", [(0,0),(1,0),(0,1),(1,1)]),
            ["T"] = Def("T", [(-1,0),(0,0),(1,0),(0,-1)]),
            ["S"] = Def("S", [(0,0),(1,0),(-1,1),(0,1)]),
            ["Z"] = Def("Z", [(-1,0),(0,0),(0,1),(1,1)]),
            ["J"] = Def("J", [(-1,0),(0,0),(1,0),(-1,1)]),
            ["L"] = Def("L", [(-1,0),(0,0),(1,0),(1,1)])
        };
    }
    public IReadOnlyCollection<string> PieceIds => _pieces.Keys.ToArray();
    public bool TryGet(string id, out PieceDefinition? definition) => _pieces.TryGetValue(id, out definition);

    private static PieceDefinition Def(string id, (int x, int y)[] cells)
    {
        var rotations = new List<CellOffset[]>();
        var current = cells.Select(c => new CellOffset(c.x, c.y)).ToArray();
        for (int i = 0; i < 4; i++)
        {
            rotations.Add(current);
            if (id != "O") current = current.Select(c => new CellOffset(-c.Y, c.X)).ToArray();
        }
        return new PieceDefinition(id, rotations);
    }
}

public sealed class SevenBagGenerator
{
    private readonly string[] _ids = ["I", "O", "T", "S", "Z", "J", "L"];
    public PieceSequenceState Create(int seed) => new((uint)seed == 0 ? 0x9E3779B9u : (uint)seed, [], 0);
    public string Next(ref PieceSequenceState state)
    {
        var bag = state.Bag.ToArray(); int index = state.NextIndex; ulong random = state.RandomState;
        if (index >= bag.Length)
        {
            bag = _ids.ToArray();
            for (int i = bag.Length - 1; i > 0; i--)
            {
                random = NextRandom(random);
                int j = (int)(random % (ulong)(i + 1));
                (bag[i], bag[j]) = (bag[j], bag[i]);
            }
            index = 0;
        }
        string result = bag[index++]; state = new PieceSequenceState(random, bag, index); return result;
    }
    private static ulong NextRandom(ulong x) { x ^= x << 13; x ^= x >> 7; x ^= x << 17; return x == 0 ? 0x9E3779B9u : x; }
}

public sealed class DefaultScoringRule : IScoringRule
{
    public long CalculatePoints(int clearedLines, int level)
    {
        if (clearedLines < 0) throw new ArgumentOutOfRangeException(nameof(clearedLines));
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
        return checked(clearedLines * 100L);
    }
}

public sealed class LinearLevelSpeedRule : ILevelSpeedRule
{
    public const int DefaultInitialIntervalMs = 300;
    public const int DefaultMaximumSpeedIntervalMs = 150;
    public const int DefaultCapLevel = 10;
    public int InitialIntervalMs { get; }
    public int MaximumSpeedIntervalMs { get; }
    public int CapLevel { get; }
    public LinearLevelSpeedRule(int initialIntervalMs = DefaultInitialIntervalMs, int maximumSpeedIntervalMs = DefaultMaximumSpeedIntervalMs, int capLevel = DefaultCapLevel)
    {
        if (maximumSpeedIntervalMs <= 0 || initialIntervalMs < maximumSpeedIntervalMs || capLevel < 2)
            throw new ArgumentOutOfRangeException(nameof(initialIntervalMs), "Require initial interval >= max-speed interval > 0 and cap level >= 2.");
        InitialIntervalMs = initialIntervalMs; MaximumSpeedIntervalMs = maximumSpeedIntervalMs; CapLevel = capLevel;
    }
    public int GetLevel(int totalLines) => totalLines < 0 ? throw new ArgumentOutOfRangeException(nameof(totalLines)) : checked(totalLines / 10 + 1);
    public TimeSpan GetDropInterval(int level)
    {
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
        double t = Math.Clamp((double)(level - 1) / (CapLevel - 1), 0, 1);
        int ms = (int)Math.Round(InitialIntervalMs + (MaximumSpeedIntervalMs - InitialIntervalMs) * t, MidpointRounding.AwayFromZero);
        return TimeSpan.FromMilliseconds(Math.Max(1, ms));
    }
}
