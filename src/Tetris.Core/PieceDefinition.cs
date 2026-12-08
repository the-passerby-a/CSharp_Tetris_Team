using System.Collections.ObjectModel;

namespace Tetris.Core;

public readonly record struct CellOffset(int X, int Y);

public readonly record struct PiecePlacement(string PieceId, int X, int Y, int Rotation);

public sealed class PieceDefinition
{
    private readonly IReadOnlyList<IReadOnlyList<CellOffset>> _rotations;

    public PieceDefinition(string id, IEnumerable<IEnumerable<CellOffset>> rotations)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("A piece ID is required.", nameof(id));
        ArgumentNullException.ThrowIfNull(rotations);

        var copied = rotations.Select(rotation =>
        {
            ArgumentNullException.ThrowIfNull(rotation);
            CellOffset[] cells = rotation.ToArray();
            if (cells.Length == 0 || cells.Length != cells.Distinct().Count())
                throw new ArgumentException("Each rotation needs distinct cells.", nameof(rotations));
            return (IReadOnlyList<CellOffset>)Array.AsReadOnly(cells);
        }).ToArray();
        if (copied.Length == 0)
            throw new ArgumentException("At least one rotation is required.", nameof(rotations));

        Id = id;
        _rotations = new ReadOnlyCollection<IReadOnlyList<CellOffset>>(copied);
    }

    public string Id { get; }
    public IReadOnlyList<IReadOnlyList<CellOffset>> Rotations => _rotations;
}
