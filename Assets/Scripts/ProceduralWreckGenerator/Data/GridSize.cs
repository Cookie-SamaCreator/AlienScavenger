using System;

/// <summary>
/// Immutable, positive dimensions for a wreck generation grid.
/// </summary>
[Serializable]
public readonly struct GridSize : IEquatable<GridSize>
{
    #region Properties

    /// <summary>Number of grid columns.</summary>
    public int Width { get; }

    /// <summary>Number of grid rows.</summary>
    public int Height { get; }

    /// <summary>Total number of cells. Uses a <see cref="long"/> to avoid integer overflow.</summary>
    public readonly long CellCount => (long)Width * Height;

    /// <summary>True when both dimensions are positive. Default-constructed values are invalid.</summary>
    public readonly bool IsValid => Width > 0 && Height > 0;

    #endregion

    #region Construction

    /// <summary>Initializes positive grid dimensions.</summary>
    /// <param name="width">Number of columns.</param>
    /// <param name="height">Number of rows.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="width"/> or <paramref name="height"/> is not positive.
    /// </exception>
    public GridSize(int width, int height)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        Width = width;
        Height = height;
    }

    #endregion

    #region Equality

    /// <summary>Compares both grid dimensions.</summary>
    public readonly bool Equals(GridSize other)
    {
        return Width == other.Width && Height == other.Height;
    }

    /// <summary>Compares this size with another object.</summary>
    public override readonly bool Equals(object obj)
    {
        return obj is GridSize other && Equals(other);
    }

    /// <summary>Returns a hash combining width and height.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Width, Height);
    }

    /// <summary>Returns true when both dimensions are equal.</summary>
    public static bool operator ==(GridSize left, GridSize right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns true when either dimension differs.</summary>
    public static bool operator !=(GridSize left, GridSize right)
    {
        return !left.Equals(right);
    }

    #endregion

    #region Formatting

    public override readonly string ToString()
    {
        return $"{Width}x{Height}";
    }

    #endregion
}