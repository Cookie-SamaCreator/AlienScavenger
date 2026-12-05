using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public sealed class WreckGameplayWorld
{
    private readonly Dictionary<InstanceId, WreckGameplayEntity> _entities;
    private readonly Dictionary<FragmentId, WreckFragment> _fragments;
    private readonly WreckFragmentIdAllocator _fragmentIdAllocator;
    private readonly WreckFragmentFactory _fragmentFactory;
    private readonly WreckGrid _cells;
    private readonly ReadOnlyDictionary<InstanceId, WreckGameplayEntity> _readOnlyEntities;

    public string WorldId { get; }
    public IReadOnlyWreckGrid Grid => new WreckGridReadOnlyView(_cells);
    public IReadOnlyDictionary<InstanceId, WreckGameplayEntity> Entities =>
        _readOnlyEntities;
    public IReadOnlyDictionary<FragmentId, WreckFragment> Fragments =>
        new ReadOnlyDictionary<FragmentId, WreckFragment>(_fragments);

    public bool TryGetEntity(
        InstanceId instanceId,
        out WreckGameplayEntity entity)
    {
        return _entities.TryGetValue(instanceId, out entity);
    }

    public bool TakeDamage(
        InstanceId instanceId,
        float damage)
    {
        if (!TryGetEntity(instanceId, out WreckGameplayEntity entity))
            return false;

        return entity.TakeDamage(damage);
    }

    internal WreckGameplayWorld(
        string worldId,
        WreckGenerationResult snapshot,
        WreckGameplayProfileLibrary profiles)
    {
        if (string.IsNullOrWhiteSpace(worldId))
            throw new ArgumentException("World ID is required.", nameof(worldId));
        if (snapshot == null)
            throw new ArgumentNullException(nameof(snapshot));
        if (profiles == null)
            throw new ArgumentNullException(nameof(profiles));

        WorldId = worldId.Trim();
        _cells = CloneGrid(snapshot.Grid);
        _fragmentIdAllocator =
            new WreckFragmentIdAllocator(WorldId);
        _fragmentFactory = new WreckFragmentFactory();
        _entities =
            new Dictionary<InstanceId, WreckGameplayEntity>();
        _fragments =
            new Dictionary<FragmentId, WreckFragment>();

        foreach (GeneratedObject generated in snapshot.GeneratedObjects)
        {
            WreckGameplayProfile profile =
                profiles.ResolveRequired(generated.DefinitionId);
            AddEntity(new WreckGameplayEntity(
                generated.InstanceId,
                generated.InstanceId,
                generated.DefinitionId,
                profile));
        }

        foreach (GeneratedObject environment in snapshot.EnvironmentObjects)
        {
            WreckGameplayProfile profile =
                profiles.ResolveRequired(environment.DefinitionId);
            AddEntity(new WreckGameplayEntity(
                environment.InstanceId,
                environment.InstanceId,
                environment.DefinitionId,
                profile));
        }

        _readOnlyEntities =
            new ReadOnlyDictionary<InstanceId, WreckGameplayEntity>(_entities);
    }

    private void AddEntity(WreckGameplayEntity entity)
    {
        if (!_entities.TryAdd(entity.InstanceId, entity))
            throw new InvalidOperationException(
                $"Duplicate gameplay instance ID '{entity.InstanceId}'.");
    }

    public WreckFragment CreateFragment(
        InstanceId sourceInstanceId,
        FragmentId? parentFragmentId,
        IEnumerable<GridCoordinates> cellPositions,
        IEnumerable<InstanceId> elementInstanceIds)
    {
        if (!sourceInstanceId.IsValid)
            throw new ArgumentException(
                "SourceInstanceId must be valid.",
                nameof(sourceInstanceId));
        if (parentFragmentId.HasValue &&
            !parentFragmentId.Value.IsValid)
        {
            throw new ArgumentException(
                "ParentFragmentId must be valid when supplied.",
                nameof(parentFragmentId));
        }
        if (cellPositions == null)
            throw new ArgumentNullException(nameof(cellPositions));
        if (elementInstanceIds == null)
            throw new ArgumentNullException(nameof(elementInstanceIds));
        ValidateFragmentProvenance(
            sourceInstanceId,
            parentFragmentId);

        FragmentId fragmentId =
            _fragmentIdAllocator.Allocate();

        WreckFragment fragment =
            _fragmentFactory.Create(
                fragmentId,
                sourceInstanceId,
                parentFragmentId,
                cellPositions,
                elementInstanceIds);

        if (!_fragmentIdAllocator.IsForWorld(fragment.FragmentId) ||
            !_fragmentIdAllocator.IsAllocated(fragment.FragmentId))
        {
            throw new InvalidOperationException(
                "The constructed fragment does not belong to this world's allocated FragmentId.");
        }

        RegisterFragment(fragment);

        return fragment;
    }

    internal void RegisterFragment(WreckFragment fragment)
    {
        if (fragment == null)
            throw new ArgumentNullException(nameof(fragment));
        if (!_fragmentIdAllocator.IsForWorld(fragment.FragmentId) ||
            !_fragmentIdAllocator.IsAllocated(fragment.FragmentId))
        {
            throw new InvalidOperationException(
                "FragmentId is not allocated by this world.");
        }
        ValidateFragmentProvenance(
            fragment.SourceInstanceId,
            fragment.ParentFragmentId);
        if (!_fragments.TryAdd(fragment.FragmentId, fragment))
            throw new InvalidOperationException(
                $"FragmentId '{fragment.FragmentId}' was already registered.");
    }

    private void ValidateFragmentProvenance(
        InstanceId sourceInstanceId,
        FragmentId? parentFragmentId)
    {
        if (!sourceInstanceId.IsValid)
        {
            throw new ArgumentException(
                "SourceInstanceId must be valid.",
                nameof(sourceInstanceId));
        }
        if (!_entities.ContainsKey(sourceInstanceId))
        {
            throw new InvalidOperationException(
                $"SourceInstanceId '{sourceInstanceId}' is not registered in world '{WorldId}'.");
        }

        if (!parentFragmentId.HasValue)
            return;

        FragmentId parentId = parentFragmentId.Value;
        if (!parentId.IsValid)
        {
            throw new ArgumentException(
                "ParentFragmentId must be valid.",
                nameof(parentFragmentId));
        }
        if (!_fragments.TryGetValue(parentId, out WreckFragment parent))
        {
            throw new InvalidOperationException(
                $"ParentFragmentId '{parentId}' is not registered in world '{WorldId}'.");
        }
        if (parent.SourceInstanceId != sourceInstanceId)
        {
            throw new InvalidOperationException(
                "A fragment descendant must have the same SourceInstanceId as its parent.");
        }
    }

    public FragmentIdAllocatorState CaptureFragmentIdAllocatorState()
    {
        return _fragmentIdAllocator.CaptureState();
    }

    public void RestoreFragmentIdAllocatorState(
        FragmentIdAllocatorState state)
    {
        if (!StringComparer.Ordinal.Equals(state.WorldId, WorldId))
            throw new InvalidOperationException(
                "Restored FragmentId allocator state belongs to a different world.");

        HashSet<ulong> restoredConsumedCounters =
            new HashSet<ulong>(state.ConsumedCounters);

        ulong highestRegisteredCounter = 0;
        foreach (WreckFragment fragment in _fragments.Values)
        {
            ValidateFragmentProvenance(
                fragment.SourceInstanceId,
                fragment.ParentFragmentId);

            if (!FragmentId.TryParse(
                    fragment.FragmentId.ToSerializedString(),
                    out FragmentId parsed) ||
                parsed.Counter == 0)
            {
                throw new InvalidOperationException(
                    "The world contains a malformed registered FragmentId.");
            }

            if (!restoredConsumedCounters.Contains(parsed.Counter))
            {
                throw new InvalidOperationException(
                    "Restored allocator state omits a FragmentId already registered in this world.");
            }

            if (parsed.Counter > highestRegisteredCounter)
                highestRegisteredCounter = parsed.Counter;
        }

        if (state.LastAllocated < highestRegisteredCounter)
        {
            throw new InvalidOperationException(
                "Restored allocator state would reuse or move below a registered FragmentId.");
        }

        _fragmentIdAllocator.RestoreState(state);
    }

    public WreckGameplaySnapshot CreateSnapshot()
    {
        return new WreckGameplaySnapshot(
            WorldId,
            Grid,
            Entities,
            Fragments);
    }

    private static WreckGrid CloneGrid(IReadOnlyWreckGrid source)
    {
        WreckGrid clone = new WreckGrid(source.Size);
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                GridCoordinates position = new GridCoordinates(x, y);
                clone.SetCell(position, source.GetCell(position));
            }
        }
        return clone;
    }
}
