namespace Tetris.Core;

public sealed class Board
{
    public const int Width = 12;
    public const int Height = 16;

    private readonly string?[,] _cells;

    public Board() : this(new string?[Width, Height]) { }

    private Board(string?[,] cells) => _cells = cells;

    public string? GetCell(int column, int row)
    {
        ValidatePosition(column, row);
        return _cells[column, row];
    }

    public Board WithCell(int column, int row, string? pieceId)
    {
        ValidatePosition(column, row);
        if (pieceId is not null && string.IsNullOrWhiteSpace(pieceId))
            throw new ArgumentException("A piece ID cannot be blank.", nameof(pieceId));

        Board copy = Clone();
        copy._cells[column, row] = pieceId;
        return copy;
    }

    public Board Clone() => new((string?[,])_cells.Clone());

    private static void ValidatePosition(int column, int row)
    {
        if (column < 0 || column >= Width)
            throw new ArgumentOutOfRangeException(nameof(column));
        if (row < 0 || row >= Height)
            throw new ArgumentOutOfRangeException(nameof(row));
    }
}
