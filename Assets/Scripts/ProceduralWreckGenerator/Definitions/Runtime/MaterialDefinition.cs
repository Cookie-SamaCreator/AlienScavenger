using System;
using System.Collections.Generic;

/// <summary>Runtime material data with no Unity object references.</summary>
public sealed class MaterialDefinition
{
    public string Id { get; }
    public string DisplayName { get; }
    public MaterialCategory Category { get; }
    public float Hardness { get; }
    public float Density { get; }
    public float BaseIntegrity { get; }
    public TagCollection Tags { get; }

    public MaterialDefinition(
        string id,
        string displayName,
        MaterialCategory category,
        float hardness,
        float density,
        float baseIntegrity,
        IEnumerable<string> tags)
    {
        Id = ValidateId(id);
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Display name is required.", nameof(displayName));
        if (!Enum.IsDefined(typeof(MaterialCategory), category))
            throw new ArgumentOutOfRangeException(nameof(category));
        if (!IsFinitePositive(hardness))
            throw new ArgumentOutOfRangeException(nameof(hardness));
        if (!IsFinitePositive(density))
            throw new ArgumentOutOfRangeException(nameof(density));
        if (float.IsNaN(baseIntegrity) || float.IsInfinity(baseIntegrity) ||
            baseIntegrity < 0f || baseIntegrity > 1f)
            throw new ArgumentOutOfRangeException(nameof(baseIntegrity));

        DisplayName = displayName.Trim();
        Category = category;
        Hardness = hardness;
        Density = density;
        BaseIntegrity = baseIntegrity;
        Tags = new TagCollection(tags ?? Array.Empty<string>());
    }

    internal static string ValidateId(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Trim() != id)
            throw new ArgumentException("A stable content identifier is required.", nameof(id));
        return id;
    }

    private static bool IsFinitePositive(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
    }
}
