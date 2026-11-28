using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

/// <summary>Immutable specialized settings for one environment type.</summary>
public sealed class SurfaceEnvironmentSettings
{
    public float Slope { get; }
    public float Irregularity { get; }
    public float PlacementConstraint { get; }

    public SurfaceEnvironmentSettings(float slope, float irregularity, float placementConstraint)
    {
        Slope = ValidateNormalized(slope, nameof(slope));
        Irregularity = ValidateNormalized(irregularity, nameof(irregularity));
        PlacementConstraint = ValidateNormalized(placementConstraint, nameof(placementConstraint));
    }

    internal static float ValidateNormalized(float value, string name)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f || value > 1f)
            throw new ArgumentOutOfRangeException(name);
        return value;
    }
}

public sealed class AsteroidFieldSettings
{
    public float Density { get; }
    public float Size { get; }
    public float Dispersion { get; }

    public AsteroidFieldSettings(float density, float size, float dispersion)
    {
        Density = SurfaceEnvironmentSettings.ValidateNormalized(density, nameof(density));
        Size = SurfaceEnvironmentSettings.ValidateNormalized(size, nameof(size));
        Dispersion = SurfaceEnvironmentSettings.ValidateNormalized(dispersion, nameof(dispersion));
    }
}

public sealed class DeepSpaceSettings
{
    public float ElementDistribution { get; }

    public DeepSpaceSettings(float elementDistribution)
    {
        ElementDistribution = SurfaceEnvironmentSettings.ValidateNormalized(
            elementDistribution, nameof(elementDistribution));
    }
}

/// <summary>Runtime environment definition used without any dependency on WreckGrid.</summary>
public sealed class EnvironmentDefinition
{
    private readonly ReadOnlyCollection<StructureType> _allowedStructures;

    public string Id { get; }
    public string DisplayName { get; }
    public EnvironmentType EnvironmentType { get; }
    public IReadOnlyList<StructureType> AllowedStructures => _allowedStructures;
    public SurfaceEnvironmentSettings SurfaceSettings { get; }
    public AsteroidFieldSettings AsteroidFieldSettings { get; }
    public DeepSpaceSettings DeepSpaceSettings { get; }
    public string EnvironmentElementLibraryId { get; }
    public TagCollection Tags { get; }

    public EnvironmentDefinition(
        string id,
        string displayName,
        EnvironmentType environmentType,
        IEnumerable<StructureType> allowedStructures,
        SurfaceEnvironmentSettings surfaceSettings,
        AsteroidFieldSettings asteroidFieldSettings,
        DeepSpaceSettings deepSpaceSettings,
        IEnumerable<string> tags)
        : this(
            id,
            displayName,
            environmentType,
            allowedStructures,
            surfaceSettings,
            asteroidFieldSettings,
            deepSpaceSettings,
            null,
            tags)
    {
    }

    public EnvironmentDefinition(
        string id,
        string displayName,
        EnvironmentType environmentType,
        IEnumerable<StructureType> allowedStructures,
        SurfaceEnvironmentSettings surfaceSettings,
        AsteroidFieldSettings asteroidFieldSettings,
        DeepSpaceSettings deepSpaceSettings,
        string environmentElementLibraryId,
        IEnumerable<string> tags)
    {
        Id = MaterialDefinition.ValidateId(id);
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Display name is required.", nameof(displayName));
        if (!Enum.IsDefined(typeof(EnvironmentType), environmentType))
            throw new ArgumentOutOfRangeException(nameof(environmentType));

        var structures = new List<StructureType>();
        var seen = new HashSet<StructureType>();
        if (allowedStructures != null)
        {
            foreach (StructureType structure in allowedStructures)
            {
                if (!Enum.IsDefined(typeof(StructureType), structure))
                    throw new ArgumentOutOfRangeException(nameof(allowedStructures));
                if (seen.Add(structure))
                    structures.Add(structure);
            }
        }

        DisplayName = displayName.Trim();
        EnvironmentType = environmentType;
        _allowedStructures = structures.AsReadOnly();
        SurfaceSettings = surfaceSettings;
        AsteroidFieldSettings = asteroidFieldSettings;
        DeepSpaceSettings = deepSpaceSettings;
        if (environmentElementLibraryId != null &&
            (string.IsNullOrWhiteSpace(environmentElementLibraryId) ||
             environmentElementLibraryId.Trim() != environmentElementLibraryId))
        {
            throw new ArgumentException(
                "Environment element library ID is invalid.",
                nameof(environmentElementLibraryId));
        }
        EnvironmentElementLibraryId = environmentElementLibraryId;
        Tags = new TagCollection(tags ?? Array.Empty<string>());
    }

    public bool Supports(StructureType structureType)
    {
        return _allowedStructures.Contains(structureType);
    }
}
