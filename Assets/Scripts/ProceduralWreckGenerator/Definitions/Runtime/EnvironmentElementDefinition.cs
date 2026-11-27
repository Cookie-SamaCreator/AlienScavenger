using System;
using System.Collections.Generic;

/// <summary>Independent environment element definition, separate from structural elements.</summary>
public sealed class EnvironmentElementDefinition
{
    public string Id { get; }
    public string DisplayName { get; }
    public EnvironmentElementCategory Category { get; }
    public GridSize? Footprint { get; }
    public float SelectionWeight { get; }
    public bool IsDestructible { get; }
    public TagCollection Tags { get; }

    public EnvironmentElementDefinition(
        string id,
        string displayName,
        EnvironmentElementCategory category,
        GridSize? footprint,
        float selectionWeight,
        bool isDestructible,
        IEnumerable<string> tags)
    {
        Id = MaterialDefinition.ValidateId(id);
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Display name is required.", nameof(displayName));
        if (!Enum.IsDefined(typeof(EnvironmentElementCategory), category))
            throw new ArgumentOutOfRangeException(nameof(category));
        if (footprint.HasValue && !footprint.Value.IsValid)
            throw new ArgumentException("Footprint must be positive.", nameof(footprint));
        if (float.IsNaN(selectionWeight) || float.IsInfinity(selectionWeight) || selectionWeight <= 0f)
            throw new ArgumentOutOfRangeException(nameof(selectionWeight));

        DisplayName = displayName.Trim();
        Category = category;
        Footprint = footprint;
        SelectionWeight = selectionWeight;
        IsDestructible = isDestructible;
        Tags = new TagCollection(tags ?? Array.Empty<string>());
    }
}
