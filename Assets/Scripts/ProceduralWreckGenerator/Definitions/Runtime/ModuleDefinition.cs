using System;
using System.Collections.Generic;

/// <summary>Intrinsic definition of a reusable wreck module.</summary>
public sealed class ModuleDefinition
{
    public string Id { get; }
    public string DisplayName { get; }
    public ModuleCategory Category { get; }
    public GridSize Footprint { get; }
    public float SelectionWeight { get; }
    public TagCollection RequiredTags { get; }
    public TagCollection ForbiddenTags { get; }
    public TagCollection Tags { get; }

    public ModuleDefinition(
        string id,
        string displayName,
        ModuleCategory category,
        GridSize footprint,
        float selectionWeight,
        IEnumerable<string> requiredTags,
        IEnumerable<string> forbiddenTags,
        IEnumerable<string> tags)
    {
        Id = MaterialDefinition.ValidateId(id);
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Display name is required.", nameof(displayName));
        if (!Enum.IsDefined(typeof(ModuleCategory), category))
            throw new ArgumentOutOfRangeException(nameof(category));
        if (!footprint.IsValid)
            throw new ArgumentException("Footprint must be positive.", nameof(footprint));
        if (float.IsNaN(selectionWeight) || float.IsInfinity(selectionWeight) || selectionWeight <= 0f)
            throw new ArgumentOutOfRangeException(nameof(selectionWeight));

        DisplayName = displayName.Trim();
        Category = category;
        Footprint = footprint;
        SelectionWeight = selectionWeight;
        RequiredTags = new TagCollection(requiredTags ?? Array.Empty<string>());
        ForbiddenTags = new TagCollection(forbiddenTags ?? Array.Empty<string>());
        Tags = new TagCollection(tags ?? Array.Empty<string>());

        foreach (string tag in RequiredTags)
        {
            if (ForbiddenTags.Contains(tag))
                throw new ArgumentException("A module tag cannot be both required and forbidden.");
        }
    }
}
