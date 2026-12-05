using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public enum WreckEntityLifecycle
{
    Active,
    Destroyed,
    Removed
}

public sealed class WreckPhysicalData
{
    public float Mass { get; }
    public float Resistance { get; }
    public string CollisionType { get; }

    public WreckPhysicalData(float mass, float resistance, string collisionType)
    {
        if (float.IsNaN(mass) || float.IsInfinity(mass) || mass < 0f)
            throw new ArgumentOutOfRangeException(nameof(mass));
        if (float.IsNaN(resistance) || float.IsInfinity(resistance) || resistance < 0f)
            throw new ArgumentOutOfRangeException(nameof(resistance));
        if (string.IsNullOrWhiteSpace(collisionType))
            throw new ArgumentException("Collision type is required.", nameof(collisionType));

        Mass = mass;
        Resistance = resistance;
        CollisionType = collisionType.Trim();
    }
}

public sealed class WreckGameplayProfile
{
    public string DefinitionId { get; }
    public float? Health { get; }
    public float? Integrity { get; }
    public WreckPhysicalData PhysicalData { get; }

    public WreckGameplayProfile(
        string definitionId,
        float? health = null,
        float? integrity = null,
        WreckPhysicalData physicalData = null)
    {
        if (string.IsNullOrWhiteSpace(definitionId))
            throw new ArgumentException("Definition ID is required.", nameof(definitionId));
        ValidateUnitValue(health, nameof(health));
        ValidateUnitValue(integrity, nameof(integrity));

        DefinitionId = definitionId.Trim();
        Health = health;
        Integrity = integrity;
        PhysicalData = physicalData;
    }

    private static void ValidateUnitValue(float? value, string parameterName)
    {
        if (!value.HasValue)
            return;
        if (float.IsNaN(value.Value) || float.IsInfinity(value.Value) ||
            value.Value < 0f)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}

public sealed class WreckGameplayProfileLibrary
{
    private readonly Dictionary<string, WreckGameplayProfile> _profiles;

    public WreckGameplayProfileLibrary(
        IEnumerable<WreckGameplayProfile> profiles)
    {
        if (profiles == null)
            throw new ArgumentNullException(nameof(profiles));

        _profiles =
            new Dictionary<string, WreckGameplayProfile>(StringComparer.Ordinal);
        foreach (WreckGameplayProfile profile in profiles)
        {
            if (profile == null)
                throw new ArgumentException("Profiles cannot contain null entries.");
            if (!_profiles.TryAdd(profile.DefinitionId, profile))
                throw new ArgumentException(
                    $"Duplicate gameplay profile for '{profile.DefinitionId}'.");
        }
    }

    public bool TryResolve(string definitionId, out WreckGameplayProfile profile)
    {
        if (string.IsNullOrWhiteSpace(definitionId))
            throw new ArgumentException("Definition ID is required.", nameof(definitionId));
        return _profiles.TryGetValue(definitionId.Trim(), out profile);
    }

    public WreckGameplayProfile ResolveRequired(string definitionId)
    {
        if (!TryResolve(definitionId, out WreckGameplayProfile profile))
        {
            throw new InvalidOperationException(
                $"Missing required gameplay profile for DefinitionId '{definitionId}'.");
        }
        return profile;
    }
}

public sealed class WreckGameplayEntity
{
    public InstanceId InstanceId { get; }
    public InstanceId SourceInstanceId { get; }
    public string DefinitionId { get; }
    public WreckEntityLifecycle Lifecycle { get; private set; }
    public float? Health { get; private set; }
    public float? Integrity { get; private set; }
    public WreckPhysicalData PhysicalData { get; }

    internal WreckGameplayEntity(
        InstanceId instanceId,
        InstanceId sourceInstanceId,
        string definitionId,
        WreckGameplayProfile profile)
    {
        if (!instanceId.IsValid)
            throw new ArgumentException(
                "InstanceId must be valid.",
                nameof(instanceId));
        if (!sourceInstanceId.IsValid)
            throw new ArgumentException(
                "SourceInstanceId must be valid.",
                nameof(sourceInstanceId));
        InstanceId = instanceId;
        SourceInstanceId = sourceInstanceId;
        DefinitionId = definitionId;
        Lifecycle = WreckEntityLifecycle.Active;
        Health = profile == null ? null : profile.Health;
        Integrity = profile == null ? null : profile.Integrity;
        PhysicalData = profile == null ? null : profile.PhysicalData;
    }

    public void Destroy()
    {
        if (Lifecycle == WreckEntityLifecycle.Destroyed)
            return;
        if (Lifecycle == WreckEntityLifecycle.Removed)
            throw new InvalidOperationException(
                $"Entity '{InstanceId}' cannot be destroyed after removal.");
        Lifecycle = WreckEntityLifecycle.Destroyed;
    }

    public bool TakeDamage(float damage)
    {
        if (Lifecycle != WreckEntityLifecycle.Active || damage <= 0f ||
            float.IsNaN(damage) || float.IsInfinity(damage))
        {
            return false;
        }

        if (Health.HasValue)
        {
            Health = System.Math.Max(0f, Health.Value - damage);
            if (Health.Value <= 0f)
            {
                Destroy();
                return true;
            }
            return false;
        }

        if (Integrity.HasValue)
        {
            Integrity = System.Math.Max(0f, Integrity.Value - damage);
            if (Integrity.Value <= 0f)
            {
                Destroy();
                return true;
            }
        }

        return false;
    }

    public void Remove()
    {
        if (Lifecycle != WreckEntityLifecycle.Destroyed)
            throw new InvalidOperationException(
                $"Entity '{InstanceId}' must be destroyed before removal.");
        Lifecycle = WreckEntityLifecycle.Removed;
    }
}

public sealed class WreckFragment
{
    private readonly ReadOnlyCollection<GridCoordinates> _cellPositions;
    private readonly ReadOnlyCollection<InstanceId> _elementInstanceIds;
    public FragmentId FragmentId { get; }
    public InstanceId SourceInstanceId { get; }
    public FragmentId? ParentFragmentId { get; }
    public IReadOnlyList<GridCoordinates> CellPositions => _cellPositions;
    public IReadOnlyList<InstanceId> ElementInstanceIds => _elementInstanceIds;

    internal WreckFragment(
        FragmentId fragmentId,
        InstanceId sourceInstanceId,
        FragmentId? parentFragmentId,
        IEnumerable<GridCoordinates> cellPositions,
        IEnumerable<InstanceId> elementInstanceIds)
    {
        if (!fragmentId.IsValid)
            throw new ArgumentException(
                "FragmentId must be a valid allocated identifier.",
                nameof(fragmentId));
        if (!sourceInstanceId.IsValid)
            throw new ArgumentException(
                "SourceInstanceId must be valid.",
                nameof(sourceInstanceId));
        if (parentFragmentId.HasValue && !parentFragmentId.Value.IsValid)
            throw new ArgumentException(
                "ParentFragmentId must be valid when supplied.",
                nameof(parentFragmentId));
        if (cellPositions == null)
            throw new ArgumentNullException(nameof(cellPositions));
        if (elementInstanceIds == null)
            throw new ArgumentNullException(nameof(elementInstanceIds));
        foreach (InstanceId elementInstanceId in elementInstanceIds)
        {
            if (!elementInstanceId.IsValid)
                throw new ArgumentException(
                    "ElementInstanceIds cannot contain invalid identifiers.",
                    nameof(elementInstanceIds));
        }

        FragmentId = fragmentId;
        SourceInstanceId = sourceInstanceId;
        ParentFragmentId = parentFragmentId;
        _cellPositions =
            new List<GridCoordinates>(cellPositions).AsReadOnly();
        _elementInstanceIds =
            new List<InstanceId>(elementInstanceIds).AsReadOnly();
    }
}
