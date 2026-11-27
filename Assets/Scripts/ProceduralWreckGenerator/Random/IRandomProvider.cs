/// <summary>Provides the random values used during procedural generation.</summary>
public interface IRandomProvider
{
    uint NextUInt();
    /// <summary>Returns an integer in the half-open range [minInclusive, maxExclusive).</summary>
    int NextInt(int minInclusive, int maxExclusive);

    /// <summary>Returns an integer in the half-open range [0, maxExclusive).</summary>
    int NextInt(int maxExclusive);

    /// <summary>Returns a float in the half-open range [0, 1).</summary>
    float NextFloat();

    /// <summary>Returns a float in the half-open range [minInclusive, maxExclusive).</summary>
    float NextFloat(float minInclusive, float maxExclusive);

    /// <summary>Returns a boolean with equal probability.</summary>
    bool NextBool();

    /// <summary>Returns true with the specified probability in [0, 1].</summary>
    bool NextBool(float probability);

    bool Chance(float probability);
}
