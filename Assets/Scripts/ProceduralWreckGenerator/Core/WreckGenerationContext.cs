using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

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
    private readonly List<GeneratedObject> _generatedObjects;
    private readonly ReadOnlyCollection<GeneratedObject> _readOnlyGeneratedObjects;
    private readonly WreckIdentityRegistry _identityRegistry;

    #endregion

    #region Properties

    /// <summary>Immutable settings that control this generation run.</summary>
    public WreckGenerationConfig Config { get; }

    /// <summary>Mutable grid being built during this generation run.</summary>
    public WreckGrid Grid { get; }

    public int Seed => Config.Seed;

    /// <summary>Environment data maintained separately from <see cref="Grid"/>.</summary>
    public WreckEnvironmentData Environment { get; }

    /// <summary>Optional validated runtime content set for this generation run.</summary>
    public WreckContentSet Content { get; }

    /// <summary>Objects that have passed placement and currently belong to this generation.</summary>
    public IReadOnlyList<GeneratedObject> GeneratedObjects => _readOnlyGeneratedObjects;
    public WreckIdentityRegistry IdentityRegistry => _identityRegistry;

    public bool EnvironmentPrepared { get; private set; }
    public bool StructureGenerated { get; private set; }
    public bool CivilizationApplied { get; private set; }
    public bool ObjectsPlaced { get; private set; }
    public bool DamageApplied { get; private set; }
    public bool EnvironmentFinalized { get; private set; }
    public bool IsGenerationComplete =>
        EnvironmentPrepared &&
        StructureGenerated &&
        CivilizationApplied &&
        ObjectsPlaced &&
        DamageApplied &&
        EnvironmentFinalized;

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
        : this(config, maxCellCount, randomProviderFactory, null)
    {
    }

    /// <summary>Creates context state and optionally binds a validated runtime content set.</summary>
    public WreckGenerationContext(
        WreckGenerationConfig config,
        int maxCellCount,
        Func<int, IRandomProvider> randomProviderFactory,
        WreckContentSet content)
    {
        Config = config ?? throw new ArgumentNullException(nameof(config));
        Content = content;
        Grid = new WreckGrid(Config.GridSize, maxCellCount);
        Environment = new WreckEnvironmentData();
        _generatedObjects = new List<GeneratedObject>();
        _readOnlyGeneratedObjects = _generatedObjects.AsReadOnly();
        _identityRegistry = new WreckIdentityRegistry();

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

    #region Phase state

    internal void MarkEnvironmentPrepared() { EnvironmentPrepared = true; }
    internal void MarkStructureGenerated() { StructureGenerated = true; }
    internal void MarkCivilizationApplied() { CivilizationApplied = true; }
    internal void MarkObjectsPlaced() { ObjectsPlaced = true; }
    internal void MarkDamageApplied() { DamageApplied = true; }
    internal void MarkEnvironmentFinalized() { EnvironmentFinalized = true; }

    #endregion

    #region Generated objects

    public InstanceId CreateAndRegisterInstanceId(
        string generatorId,
        string logicalKey,
        string structuralFingerprint = null)
    {
        WreckWorldIdentity worldIdentity =
            new WreckWorldIdentity(
                Config.Seed,
                Config.ConfigId,
                Config.GeneratorAlgorithmVersion,
                Config.ContentVersion);
        WreckObjectIdentity objectIdentity =
            new WreckObjectIdentity(
                generatorId,
                logicalKey,
                structuralFingerprint);
        WreckCanonicalIdentity canonicalIdentity =
            new WreckCanonicalIdentity(
                worldIdentity,
                objectIdentity);
        InstanceId instanceId =
            InstanceId.FromCanonicalIdentity(canonicalIdentity);
        return _identityRegistry.Register(
            logicalKey,
            canonicalIdentity,
            instanceId);
    }

    /// <summary>Adds a successfully placed object and rejects duplicate instance IDs or invalid grid footprints.</summary>
    public bool TryAddGeneratedObject(GeneratedObject generatedObject)
    {
        if (generatedObject == null)
            throw new ArgumentNullException(nameof(generatedObject));

        for (int i = 0; i < _generatedObjects.Count; i++)
        {
            if (_generatedObjects[i].InstanceId ==
                generatedObject.InstanceId)
            {
                return false;
            }
        }

        if (generatedObject.OccupiesGrid &&
            (!Grid.ContainsArea(
                generatedObject.Position,
                generatedObject.RotatedFootprint.Value)))
        {
            return false;
        }

        _generatedObjects.Add(generatedObject);
        return true;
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

    /// <summary>
    /// Stable stream seed derivation. Existing stream IDs preserve their derived seeds.
    /// The order of random calls within a stream determines subsequent values.
    /// </summary>
    public static int DeriveSeed(int baseSeed, GenerationRandomStream stream)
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
