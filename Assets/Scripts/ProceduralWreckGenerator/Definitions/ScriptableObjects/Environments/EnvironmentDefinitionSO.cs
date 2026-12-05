using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class SurfaceEnvironmentSettingsData
{
    [SerializeField, Range(0f, 1f)] public float slope;
    [SerializeField, Range(0f, 1f)] public float irregularity;
    [SerializeField, Range(0f, 1f)] public float placementConstraint;
}

[Serializable]
public sealed class AsteroidFieldSettingsData
{
    [SerializeField, Range(0f, 1f)] public float density;
    [SerializeField, Range(0f, 1f)] public float size;
    [SerializeField, Range(0f, 1f)] public float dispersion;
}

[Serializable]
public sealed class DeepSpaceSettingsData
{
    [SerializeField, Range(0f, 1f)] public float elementDistribution;
}

[CreateAssetMenu(fileName = "EnvironmentDefinition", menuName = "SpaceScavenger/PWG/Definitions/Environment")]
public sealed class EnvironmentDefinitionSO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private EnvironmentType environmentType;
    [SerializeField] private List<StructureType> allowedStructures = new List<StructureType>();
    [SerializeField] private SurfaceEnvironmentSettingsData surfaceSettings = new SurfaceEnvironmentSettingsData();
    [SerializeField] private AsteroidFieldSettingsData asteroidFieldSettings = new AsteroidFieldSettingsData();
    [SerializeField] private DeepSpaceSettingsData deepSpaceSettings = new DeepSpaceSettingsData();
    [SerializeField] private EnvironmentElementLibrarySO environmentElementLibrary;
    [SerializeField] private List<string> tags = new List<string>();

    public string Id => id;
    public string DisplayName => displayName;
    public EnvironmentType EnvironmentType => environmentType;
    public IReadOnlyList<StructureType> AllowedStructures => allowedStructures;
    public EnvironmentElementLibrarySO EnvironmentElementLibrary => environmentElementLibrary;
    public IReadOnlyList<string> Tags => tags;

    public EnvironmentDefinition ToRuntime()
    {
        SurfaceEnvironmentSettings runtimeSurface = null;
        AsteroidFieldSettings runtimeAsteroid = null;
        DeepSpaceSettings runtimeDeepSpace = null;

        if (environmentType == EnvironmentType.AsteroidSurface || environmentType == EnvironmentType.MoonSurface)
            runtimeSurface = new SurfaceEnvironmentSettings(
                surfaceSettings.slope, surfaceSettings.irregularity, surfaceSettings.placementConstraint);
        if (environmentType == EnvironmentType.AsteroidField)
            runtimeAsteroid = new AsteroidFieldSettings(
                asteroidFieldSettings.density, asteroidFieldSettings.size, asteroidFieldSettings.dispersion);
        if (environmentType == EnvironmentType.DeepSpace)
            runtimeDeepSpace = new DeepSpaceSettings(deepSpaceSettings.elementDistribution);

        return new EnvironmentDefinition(
            id, displayName, environmentType, allowedStructures,
            runtimeSurface, runtimeAsteroid, runtimeDeepSpace,
            environmentElementLibrary == null ? null : environmentElementLibrary.Id,
            tags);
    }
}
