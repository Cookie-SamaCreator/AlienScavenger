using System;
using System.Collections.Generic;

/// <summary>Runtime definition for one logical structural-grid element.</summary>
public sealed class StructuralElementDefinition
{
    public string Id { get; }
    public string DisplayName { get; }
    public StructuralElementCategory Category { get; }
    public string DefaultMaterialId { get; }
    public CellType CellType { get; }
    public GridSize Footprint { get; }
    public float StructuralStrength { get; }
    public ElementRotation AllowedRotations { get; }
    public TagCollection Tags { get; }

    public StructuralElementDefinition(
        string id,
        string displayName,
        StructuralElementCategory category,
        string defaultMaterialId,
        CellType cellType,
        GridSize footprint,
        float structuralStrength,
        ElementRotation allowedRotations,
        IEnumerable<string> tags)
    {
        Id = MaterialDefinition.ValidateId(id);
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Display name is required.", nameof(displayName));
        if (!Enum.IsDefined(typeof(StructuralElementCategory), category))
            throw new ArgumentOutOfRangeException(nameof(category));

        DefaultMaterialId = MaterialDefinition.ValidateId(defaultMaterialId);
        if (!Enum.IsDefined(typeof(CellType), cellType) || cellType == CellType.Empty)
            throw new ArgumentOutOfRangeException(nameof(cellType));
        if (!footprint.IsValid)
            throw new ArgumentException("Footprint must be positive.", nameof(footprint));
        if (float.IsNaN(structuralStrength) || float.IsInfinity(structuralStrength) || structuralStrength <= 0f)
            throw new ArgumentOutOfRangeException(nameof(structuralStrength));
        ValidateRotations(allowedRotations);

        DisplayName = displayName.Trim();
        Category = category;
        CellType = cellType;
        Footprint = footprint;
        StructuralStrength = structuralStrength;
        AllowedRotations = allowedRotations;
        Tags = new TagCollection(tags ?? Array.Empty<string>());
    }

    internal static void ValidateRotations(ElementRotation rotations)
    {
        const ElementRotation validFlags =
            ElementRotation.Rotate0 | ElementRotation.Rotate90 |
            ElementRotation.Rotate180 | ElementRotation.Rotate270;

        if (rotations == ElementRotation.None ||
            (rotations & ~validFlags) != ElementRotation.None)
            throw new ArgumentOutOfRangeException(nameof(rotations));
    }
}
