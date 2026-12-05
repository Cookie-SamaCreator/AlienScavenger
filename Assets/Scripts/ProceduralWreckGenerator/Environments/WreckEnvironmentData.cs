using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

/// <summary>
/// Environment-only generation data kept outside <see cref="WreckGrid"/>.
/// </summary>
public sealed class WreckEnvironmentData
{
    private readonly List<GeneratedObject> _obstacles;
    private readonly ReadOnlyCollection<GeneratedObject> _readOnlyObstacles;

    public WreckEnvironmentData()
    {
        _obstacles = new List<GeneratedObject>();
        _readOnlyObstacles = _obstacles.AsReadOnly();
    }

    public IReadOnlyList<GeneratedObject> Obstacles => _readOnlyObstacles;

    public void ClearEnvironment()
    {
        _obstacles.Clear();
    }

    public bool TryAddObstacle(GeneratedObject obstacle)
    {
        if (obstacle == null)
            throw new ArgumentNullException(nameof(obstacle));

        if (obstacle.OccupiesGrid)
            return false;

        for (int i = 0; i < _obstacles.Count; i++)
        {
            if (_obstacles[i].InstanceId == obstacle.InstanceId)
                return false;
        }

        _obstacles.Add(obstacle);
        return true;
    }
}
