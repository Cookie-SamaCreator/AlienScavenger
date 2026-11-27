using System;
using System.Collections.Generic;

/// <summary>
/// Holds the configuration, mutable grid, and deterministic random streams for one generation run.
/// This data-only context has no dependency on Unity scene objects or components.
/// </summary>
public sealed class WreckGenerationContext
{
    #region Fields

    private static readonly GenerationRandomStream[] RandomStreams =
        (GenerationRandomStream[])Enum.GetValues(typeof(GenerationRandomStream));

    private readonly Dictionary<GenerationRandomStream, IRandomProvider> _randomStreams;

    #endregion

    #region Properties

    /// <summary>Immutable settings that control this generation run.</summary>
    public WreckGenerationConfig Config { get; }

    /// <summary>Mutable grid being built during this generation run.</summary>
    public WreckGrid Grid { get; }

    public int Seed => Config.Seed;

    #endregion

    #region Construction

    /// <summary>Creates generation state and one seeded provider for each random stream.</summary>
    /// <param name="config">Validated settings for this generation run.</param>
    /// <param name="maxCellCount">Maximum number of grid cells to allocate.</param>
    /// <param name="randomProviderFactory">
    /// Optional factory receiving each derived stream seed. It should return a new provider per call;
    /// when omitted, <see cref="GenerationRandom"/> is used.
    /// </param>
    public WreckGenerationContext(
        WreckGenerationConfig config,
        int maxCellCount = 1_000_000,
        Func<int, IRandomProvider> randomProviderFactory = null)
    {
        Config = config ?? throw new ArgumentNullException(nameof(config));
        Grid = new WreckGrid(Config.GridSize, maxCellCount);

        _randomStreams =
            new Dictionary<GenerationRandomStream, IRandomProvider>(RandomStreams.Length);

        Func<int, IRandomProvider> createProvider =
            randomProviderFactory ?? CreateDefaultRandomProvider;

        foreach (GenerationRandomStream stream in RandomStreams)
        {
            int streamSeed = DeriveSeed(Config.Seed, stream);
            IRandomProvider provider = createProvider(streamSeed);

            if (provider == null)
            {
                throw new InvalidOperationException(
                    "The random provider factory returned null.");
            }

            _randomStreams.Add(stream, provider);
        }
    }

    private static IRandomProvider CreateDefaultRandomProvider(int seed)
    {
        return new GenerationRandom(seed);
    }

    #endregion

    #region Random streams

    /// <summary>
    /// Returns the same stateful provider for the requested stream on each call.
    /// Different streams have independent derived seeds.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The stream is not defined.</exception>
    public IRandomProvider GetRandomStream(GenerationRandomStream stream)
    {
        if (!_randomStreams.TryGetValue(stream, out IRandomProvider provider))
        {
            throw new ArgumentOutOfRangeException(
                nameof(stream),
                stream,
                "Invalid random stream.");
        }

        return provider;
    }

    #endregion

    #region Seed derivation

    private static int DeriveSeed(int baseSeed, GenerationRandomStream stream)
    {
        unchecked
        {
            uint value = (uint)baseSeed;
            value ^= ((uint)stream + 1u) * 0x9E3779B9u;

            // Mix the base seed with the stream ID to derive its initial state.
            value ^= value >> 16;
            value *= 0x85EBCA6Bu;
            value ^= value >> 13;
            value *= 0xC2B2AE35u;
            value ^= value >> 16;

            return (int)value;
        }
    }

    #endregion
}
