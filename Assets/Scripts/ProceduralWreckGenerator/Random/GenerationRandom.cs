using System;
using System.Collections.Generic;

/// <summary>Deterministic pseudo-random values for one generation stream.</summary>
public sealed class GenerationRandom : IRandomProvider
{
    #region Fields

    private uint _state;

    #endregion

    #region Construction

    public GenerationRandom(int seed)
    {
        _state = unchecked((uint)seed);

        // Xorshift32 cannot produce values from a zero state.
        if (_state == 0)
            _state = 0x6D2B79F5u;
    }

    #endregion

    #region Integer generation

    /// <summary>Generates an unsigned pseudo-random integer.</summary>
    public uint NextUInt()
    {
        uint value = _state;
        value ^= value << 13;
        value ^= value >> 17;
        value ^= value << 5;
        _state = value;
        return value;
    }

    /// <summary>Generates an integer in the half-open range [minInclusive, maxExclusive).</summary>
    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (minInclusive >= maxExclusive)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxExclusive),
                "Max must be greater than min.");
        }

        ulong range = (ulong)((long)maxExclusive - (long)minInclusive);
        const ulong uintSpace = (ulong)uint.MaxValue + 1ul;
        ulong threshold = uintSpace % range;
        ulong value;
        do
        {
            value = NextUInt();
        }
        while (value < threshold);

        long result = (long)minInclusive + (long)(value % range);
        return checked((int)result);
    }

    /// <summary>Generates an integer in the half-open range [0, maxExclusive).</summary>
    public int NextInt(int maxExclusive)
    {
        return NextInt(0, maxExclusive);
    }

    #endregion

    #region Collection operations

    /// <summary>Shuffles a list in place using the Fisher-Yates algorithm.</summary>
    public void Shuffle<T>(IList<T> list)
    {
        if (list == null)
            throw new ArgumentNullException(nameof(list));

        for (int i = list.Count - 1; i > 0; i--)
        {
            int swapIndex = NextInt(i + 1);
            T value = list[i];
            list[i] = list[swapIndex];
            list[swapIndex] = value;
        }
    }

    /// <summary>Returns a uniformly selected item from a non-empty list.</summary>
    public T Pick<T>(IReadOnlyList<T> list)
    {
        if (list == null)
            throw new ArgumentNullException(nameof(list));

        if (list.Count == 0)
        {
            throw new ArgumentException(
                "Cannot pick an item from an empty list.",
                nameof(list));
        }

        return list[NextInt(list.Count)];
    }

    #endregion

    #region Floating-point generation

    /// <summary>Generates a float in the half-open range [0, 1).</summary>
    public float NextFloat()
    {
        return (NextUInt() >> 8) * (1f / 16777216f);
    }

    /// <summary>Generates a float in the half-open range [minInclusive, maxExclusive).</summary>
    public float NextFloat(
        float minInclusive,
        float maxExclusive)
    {
        if (float.IsNaN(minInclusive) ||
            float.IsNaN(maxExclusive) ||
            float.IsInfinity(minInclusive) ||
            float.IsInfinity(maxExclusive) ||
            minInclusive >= maxExclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive));
        }

        // Use double for the span to avoid overflow between large finite float bounds.
        double result = minInclusive +
                        (double)NextFloat() * ((double)maxExclusive - minInclusive);
        float roundedResult = (float)result;
        return roundedResult < maxExclusive ? roundedResult : minInclusive;
    }

    #endregion

    #region Boolean generation

    /// <summary>Returns true with the specified probability in [0, 1].</summary>
    public bool Chance(float probability)
    {
        if (float.IsNaN(probability) ||
            float.IsInfinity(probability) ||
            probability < 0f ||
            probability > 1f)
        {
            throw new ArgumentOutOfRangeException(nameof(probability));
        }

        if (probability <= 0f)
            return false;

        if (probability >= 1f)
            return true;

        return NextFloat() < probability;
    }

    /// <summary>Returns a pseudo-random boolean with equal probability.</summary>
    public bool NextBool()
    {
        return (NextUInt() & 0x80000000u) != 0;
    }

    /// <summary>Returns true with the specified probability in [0, 1].</summary>
    public bool NextBool(float probability)
    {
        return Chance(probability);
    }

    #endregion
}
