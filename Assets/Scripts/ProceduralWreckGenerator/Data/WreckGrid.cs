using System;

/// <summary>Read-only access to a wreck-grid snapshot.</summary>
public interface IReadOnlyWreckGrid
{
    GridSize Size { get; }
    int Width { get; }
    int Height { get; }
    int CellCount { get; }

    bool Contains(GridCoordinates position);
    bool ContainsArea(GridCoordinates origin, GridSize area);
    bool IsAreaEmpty(GridCoordinates origin, GridSize area);
    bool TryGetCell(GridCoordinates position, out WreckCell cell);
    WreckCell GetCell(GridCoordinates position);
    int GetOccupiedCellCount();
}

/// <summary>
/// A read-only view over snapshot-owned grid data.
/// It deliberately provides no access to the backing <see cref="WreckGrid"/>.
/// </summary>
public sealed class WreckGridReadOnlyView : IReadOnlyWreckGrid
{
    private readonly WreckGrid _grid;

    internal WreckGridReadOnlyView(WreckGrid grid)
    {
        _grid = grid ?? throw new ArgumentNullException(nameof(grid));
    }

    public GridSize Size => _grid.Size;
    public int Width => _grid.Width;
    public int Height => _grid.Height;
    public int CellCount => _grid.CellCount;

    public bool Contains(GridCoordinates position)
    {
        return _grid.Contains(position);
    }

    public bool ContainsArea(GridCoordinates origin, GridSize area)
    {
        return _grid.ContainsArea(origin, area);
    }

    public bool IsAreaEmpty(GridCoordinates origin, GridSize area)
    {
        return _grid.IsAreaEmpty(origin, area);
    }

    public bool TryGetCell(GridCoordinates position, out WreckCell cell)
    {
        return _grid.TryGetCell(position, out cell);
    }

    public WreckCell GetCell(GridCoordinates position)
    {
        return _grid.GetCell(position);
    }

    public int GetOccupiedCellCount()
    {
        return _grid.GetOccupiedCellCount();
    }
}

/// <summary>
/// Mutable grid storage that owns one <see cref="WreckCell"/> for each grid position.
/// </summary>
public sealed class WreckGrid
{
    #region Fields

    private readonly WreckCell[] cells;

    #endregion

    #region Properties

    public GridSize Size { get; }
    public int Width => Size.Width;
    public int Height => Size.Height;

    /// <summary>Number of cells owned by this grid.</summary>
    public int CellCount => cells.Length;

    #endregion

    #region Construction

    public WreckGrid(
        GridSize size,
        int maxCellCount = 1_000_000)
    {
        if (!size.IsValid)
            throw new ArgumentException(
                "Invalid grid size.",
                nameof(size));

        if (maxCellCount <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(maxCellCount));

        if (size.CellCount > maxCellCount ||
            size.CellCount > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(size),
                "Grid exceeds the maximum allowed cell count.");
        }

        cells = new WreckCell[(int)size.CellCount];
        Size = size;
    }

    #endregion

    #region Access

    /// <summary>Returns true when the position is inside the grid.</summary>
    public bool Contains(GridCoordinates position)
    {
        return position.X >= 0 &&
               position.Y >= 0 &&
               position.X < Width &&
               position.Y < Height;
    }

    /// <summary>Returns true when the area is valid and completely inside the grid.</summary>
    public bool ContainsArea(
        GridCoordinates origin,
        GridSize area)
    {
        if (!area.IsValid)
            return false;

        return origin.X >= 0 &&
               origin.Y >= 0 &&
               (long)origin.X + area.Width <= Width &&
               (long)origin.Y + area.Height <= Height;
    }

    /// <summary>Returns true when the area is in bounds and every cell is empty.</summary>
    public bool IsAreaEmpty(
        GridCoordinates origin,
        GridSize area)
    {
        if (!ContainsArea(origin, area))
            return false;

        for (int y = 0; y < area.Height; y++)
        {
            int rowStart = (origin.Y + y) * Width + origin.X;
            int rowEnd = rowStart + area.Width;

            for (int index = rowStart; index < rowEnd; index++)
            {
                if (cells[index].IsOccupied)
                    return false;
            }
        }

        return true;
    }

    /// <summary>Sets every in-bounds cell in the area to the supplied value.</summary>
    public void SetArea(
        GridCoordinates origin,
        GridSize area,
        WreckCell cell)
    {
        ValidateArea(origin, area);

        for (int y = 0; y < area.Height; y++)
        {
            int rowStart = (origin.Y + y) * Width + origin.X;
            int rowEnd = rowStart + area.Width;

            for (int index = rowStart; index < rowEnd; index++)
                cells[index] = cell;
        }
    }

    /// <summary>Replaces every in-bounds cell in the area with <see cref="WreckCell.Empty"/>.</summary>
    public void ClearArea(
        GridCoordinates origin,
        GridSize area)
    {
        ValidateArea(origin, area);

        for (int y = 0; y < area.Height; y++)
        {
            int rowStart = (origin.Y + y) * Width + origin.X;
            Array.Clear(cells, rowStart, area.Width);
        }
    }

    /// <summary>Counts structural, armor, and other occupied cells.</summary>
    public int GetOccupiedCellCount()
    {
        int occupiedCount = 0;

        for (int index = 0; index < cells.Length; index++)
        {
            if (cells[index].IsOccupied)
                occupiedCount++;
        }

        return occupiedCount;
    }

    /// <summary>Attempts to read a cell without throwing for out-of-bounds positions.</summary>
    public bool TryGetCell(
        GridCoordinates position,
        out WreckCell cell)
    {
        if (!Contains(position))
        {
            cell = WreckCell.Empty;
            return false;
        }
        cell = cells[GetIndex(position)];
        return true;
    }

    /// <summary>Reads a cell or throws when the position is outside the grid.</summary>
    public WreckCell GetCell(GridCoordinates position)
    {
        if (!Contains(position))
        {
            throw new ArgumentOutOfRangeException(
                nameof(position),
                $"Position {position} is outside grid {Size}.");
        }

        return cells[GetIndex(position)];
    }

    /// <summary>Writes a cell or throws when the position is outside the grid.</summary>
    public void SetCell(
        GridCoordinates position,
        WreckCell cell)
    {
        if (!Contains(position))
        {
            throw new ArgumentOutOfRangeException(
                nameof(position),
                $"Position {position} is outside grid {Size}.");
        }

        cells[GetIndex(position)] = cell;
    }

    #endregion

    #region Operations

    /// <summary>Replaces every cell with the empty-cell value.</summary>
    public void Clear()
    {
        Array.Clear(cells, 0, cells.Length);
    }

    /// <summary>Replaces every cell with the supplied value.</summary>
    public void Fill(WreckCell cell)
    {
        Array.Fill(cells, cell);
    }

    /// <summary>Creates an independent copy with the same dimensions and cell contents.</summary>
    public WreckGrid Clone()
    {
        WreckGrid clone = new(
            Size,
            cells.Length);
        Array.Copy(
            cells,
            clone.cells,
            cells.Length);
        return clone;
    }

    #endregion

    #region Helpers

    private void ValidateArea(
        GridCoordinates origin,
        GridSize area)
    {
        if (!area.IsValid)
            throw new ArgumentException(
                "Area dimensions must be positive.",
                nameof(area));

        if (!ContainsArea(origin, area))
            throw new ArgumentOutOfRangeException(
                nameof(origin),
                $"Area at {origin} with size {area} is outside grid {Size}.");
    }

    private int GetIndex(GridCoordinates position)
    {
        long index = (long)position.Y * Width + position.X;
        return checked((int)index);
    }

    #endregion
}

