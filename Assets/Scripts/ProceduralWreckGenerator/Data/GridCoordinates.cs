using System;

/// <summary>
/// Immutable integer coordinate within a wreck generation grid.
/// </summary>
[Serializable]
public readonly struct GridCoordinates : IEquatable<GridCoordinates>
{
    #region Properties

    /// <summary>Horizontal grid position, measured from the left edge.</summary>
    public int X { get; }

    /// <summary>Vertical grid position, measured from the top edge.</summary>
    public int Y { get; }

    #endregion

    #region Construction

    /// <summary>Initializes a grid coordinate.</summary>
    /// <param name="x">Horizontal grid position.</param>
    /// <param name="y">Vertical grid position.</param>
    public GridCoordinates(int x, int y)
    {
        X = x;
        Y = y;
    }

    #endregion

    #region Equality

    /// <summary>Compares both coordinate components.</summary>
    public readonly bool Equals(GridCoordinates other)
    {
        return X == other.X && Y == other.Y;
    }

    /// <summary>Compares this coordinate with another object.</summary>
    public override readonly bool Equals(object obj)
    {
        return obj is GridCoordinates other && Equals(other);
    }

    /// <summary>Combines both coordinate components into a stable hash value.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(X, Y);
    }

    /// <summary>Returns true when both coordinates are equal.</summary>
    public static bool operator ==(GridCoordinates left, GridCoordinates right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns true when either coordinate component differs.</summary>
    public static bool operator !=(GridCoordinates left, GridCoordinates right)
    {
        return !left.Equals(right);
    }

    #endregion

    #region Operators

    /// <summary>Returns the checked component-wise sum of two coordinates.</summary>
    /// <exception cref="OverflowException">Thrown when a component exceeds the integer range.</exception>
    public static GridCoordinates operator +(GridCoordinates left, GridCoordinates right)
    {
        return new GridCoordinates(
            checked(left.X + right.X),
            checked(left.Y + right.Y));
    }

    /// <summary>Returns the checked component-wise difference of two coordinates.</summary>
    /// <exception cref="OverflowException">Thrown when a component exceeds the integer range.</exception>
    public static GridCoordinates operator -(GridCoordinates left, GridCoordinates right)
    {
        return new GridCoordinates(
            checked(left.X - right.X),
            checked(left.Y - right.Y));
    }

    #endregion

    #region Formatting

    public override readonly string ToString()
    {
        return $"({X}, {Y})";
    }

    #endregion
}