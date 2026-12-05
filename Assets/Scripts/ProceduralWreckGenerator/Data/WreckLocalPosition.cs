using System;

/// <summary>
/// Immutable float position local to the wreck origin.
/// It is independent of Unity units and grid coordinates.
/// </summary>
[Serializable]
public readonly struct WreckLocalPosition : IEquatable<WreckLocalPosition>
{
    public float X { get; }
    public float Y { get; }

    public WreckLocalPosition(float x, float y)
    {
        if (float.IsNaN(x) || float.IsInfinity(x) ||
            float.IsNaN(y) || float.IsInfinity(y))
        {
            throw new ArgumentOutOfRangeException(
                "Position components must be finite.");
        }

        X = x;
        Y = y;
    }

    public bool Equals(WreckLocalPosition other)
    {
        return X.Equals(other.X) && Y.Equals(other.Y);
    }

    public override bool Equals(object obj)
    {
        return obj is WreckLocalPosition other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(X, Y);
    }

    public override string ToString()
    {
        return $"({X}, {Y})";
    }
}
