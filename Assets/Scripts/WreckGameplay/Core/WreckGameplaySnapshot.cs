using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public sealed class WreckGameplaySnapshot
{
    private readonly ReadOnlyDictionary<InstanceId, WreckGameplayEntity> _entities;
    private readonly ReadOnlyDictionary<FragmentId, WreckFragment> _fragments;
    private readonly WreckGrid _grid;

    public string WorldId { get; }
    public IReadOnlyWreckGrid Grid => new WreckGridReadOnlyView(_grid);
    public IReadOnlyDictionary<InstanceId, WreckGameplayEntity> Entities => _entities;
    public IReadOnlyDictionary<FragmentId, WreckFragment> Fragments => _fragments;

    public WreckGameplaySnapshot(
        string worldId,
        IReadOnlyWreckGrid grid,
        IReadOnlyDictionary<InstanceId, WreckGameplayEntity> entities,
        IReadOnlyDictionary<FragmentId, WreckFragment> fragments)
    {
        if (string.IsNullOrWhiteSpace(worldId))
            throw new ArgumentException("World ID is required.", nameof(worldId));
        if (grid == null)
            throw new ArgumentNullException(nameof(grid));
        if (entities == null)
            throw new ArgumentNullException(nameof(entities));
        if (fragments == null)
            throw new ArgumentNullException(nameof(fragments));

        foreach (InstanceId entityId in entities.Keys)
        {
            if (!entityId.IsValid)
                throw new ArgumentException(
                    "Entity snapshot cannot contain an invalid InstanceId.");
        }
        foreach (FragmentId fragmentId in fragments.Keys)
        {
            if (!fragmentId.IsValid)
                throw new ArgumentException(
                    "Fragment snapshot cannot contain an invalid FragmentId.");
        }

        WorldId = worldId.Trim();
        _grid = new WreckGrid(grid.Size);
        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                GridCoordinates position = new GridCoordinates(x, y);
                _grid.SetCell(position, grid.GetCell(position));
            }
        }

        _entities =
            new ReadOnlyDictionary<InstanceId, WreckGameplayEntity>(
                new Dictionary<InstanceId, WreckGameplayEntity>(entities));
        _fragments =
            new ReadOnlyDictionary<FragmentId, WreckFragment>(
                new Dictionary<FragmentId, WreckFragment>(fragments));
    }
}
