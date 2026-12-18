using System;

/// <summary>One occupied-cell construction instruction in a predefined pattern.</summary>
public sealed class PatternCellDefinition
{
    public int X { get; }
    public int Y { get; }
    public CellType Type { get; }
    public string StructuralElementId { get; }
    public string MaterialId { get; }
    public bool IsRequired { get; }
    public bool CanBeModified { get; }

    public PatternCellDefinition(
        int x,
        int y,
        CellType type,
        string materialId,
        bool isRequired,
        bool canBeModified)
        : this(x, y, type, null, materialId, isRequired, canBeModified)
    {
    }

    public PatternCellDefinition(
        int x,
        int y,
        CellType type,
        string structuralElementId,
        string materialId,
        bool isRequired,
        bool canBeModified)
    {
        if (!Enum.IsDefined(typeof(CellType), type) || type == CellType.Empty)
            throw new ArgumentOutOfRangeException(nameof(type));
        if (string.IsNullOrWhiteSpace(materialId))
            throw new ArgumentException("A pattern cell requires a material ID.", nameof(materialId));
        if (structuralElementId != null &&
            string.IsNullOrWhiteSpace(structuralElementId))
            throw new ArgumentException(
                "Structural element ID cannot be empty when supplied.",
                nameof(structuralElementId));

        X = x;
        Y = y;
        Type = type;
        StructuralElementId = structuralElementId;
        MaterialId = materialId.Trim();
        IsRequired = isRequired;
        CanBeModified = canBeModified;
    }
}
