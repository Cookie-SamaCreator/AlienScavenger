using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public sealed class EnvironmentGenerationResult
{
    private readonly ReadOnlyCollection<GeneratedObject> _objects;

    public IReadOnlyList<GeneratedObject> Objects => _objects;

    public EnvironmentGenerationResult(IEnumerable<GeneratedObject> objects)
    {
        if (objects == null)
            throw new ArgumentNullException(nameof(objects));

        List<GeneratedObject> copy = new(objects);
        HashSet<string> instanceIds = new(StringComparer.Ordinal);
        for (int i = 0; i < copy.Count; i++)
        {
            if (copy[i] == null)
                throw new ArgumentException(
                    "Environment objects cannot contain null entries.",
                    nameof(objects));

            if (copy[i].OccupiesGrid)
                throw new ArgumentException(
                    "Environment objects cannot occupy the structural grid.",
                    nameof(objects));

            if (!instanceIds.Add(copy[i].InstanceId))
            {
                throw new ArgumentException(
                    $"Duplicate environment object instance ID '{copy[i].InstanceId}'.",
                    nameof(objects));
            }
        }

        _objects = copy.AsReadOnly();
    }
}
