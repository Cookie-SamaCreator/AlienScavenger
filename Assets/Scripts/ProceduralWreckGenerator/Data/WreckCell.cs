using System;

/// <summary>
/// Immutable value describing the contents and integrity of one wreck grid cell.
/// </summary>
[Serializable]
public readonly struct WreckCell : IEquatable<WreckCell>
{
    #region Properties

    /// <summary>The structural role of this cell.</summary>
    public CellType Type { get; }

    /// <summary>Optional material identifier for an occupied cell.</summary>
    public string MaterialId { get; }

    /// <summary>Optional structural element identifier used to resolve its Rule Tile.</summary>
    public string StructuralElementId { get; }

    /// <summary>Current integrity in the range from zero to one.</summary>
    public float Integrity { get; }

    /// <summary>True when this cell contains a structural element.</summary>
    public readonly bool IsOccupied => Type != CellType.Empty;

    /// <summary>True when this is an occupied cell with no remaining integrity.</summary>
    public readonly bool IsDestroyed => IsOccupied && Integrity <= 0f;

    /// <summary>Canonical empty cell value.</summary>
    public static WreckCell Empty => default;

    #endregion

    #region Construction

    /// <summary>Creates a wreck cell with the requested type, material, and integrity.</summary>
    /// <param name="type">Structural role of the cell.</param>
    /// <param name="materialId">Material identifier; required for occupied cells and prohibited for empty cells.</param>
    /// <param name="integrity">Remaining integrity from zero to one.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown for an invalid cell type or integrity outside the supported range.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when material or integrity rules are violated.
    /// </exception>
    public WreckCell(
        CellType type,
        string materialId,
        float integrity = 1f,
        string structuralElementId = null)
    {
        if (!Enum.IsDefined(typeof(CellType), type))
            throw new ArgumentOutOfRangeException(nameof(type));

        if (type == CellType.Empty)
        {
            if (!string.IsNullOrEmpty(materialId))
                throw new ArgumentException(
                    "An empty cell cannot have a material.",
                    nameof(materialId));

            if (integrity != 0f)
                throw new ArgumentException(
                    "An empty cell must have zero integrity.",
                    nameof(integrity));

            Type = CellType.Empty;
            MaterialId = null;
            StructuralElementId = null;
            Integrity = 0f;
            return;
        }

        if (string.IsNullOrWhiteSpace(materialId))
            throw new ArgumentException(
                "An occupied cell requires a material ID.",
                nameof(materialId));

        if (float.IsNaN(integrity) ||
            float.IsInfinity(integrity) ||
            integrity < 0f ||
            integrity > 1f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(integrity),
                "Integrity must be between 0 and 1.");
        }
        if (structuralElementId != null &&
            string.IsNullOrWhiteSpace(structuralElementId))
            throw new ArgumentException(
                "Structural element ID cannot be empty when supplied.",
                nameof(structuralElementId));

        Type = type;
        MaterialId = materialId;
        Integrity = integrity;
        StructuralElementId = structuralElementId;
    }

    #endregion

    #region Updates

    /// <summary>Returns a copy with updated integrity.</summary>
    public readonly WreckCell WithIntegrity(float integrity)
    {
        return new WreckCell(
            Type,
            MaterialId,
            integrity,
            StructuralElementId);
    }

    /// <summary>Returns a copy with a different material identifier.</summary>
    public readonly WreckCell WithMaterial(string materialId)
    {
        return new WreckCell(
            Type,
            materialId,
            Integrity,
            StructuralElementId);
    }

    public readonly WreckCell WithStructuralElement(string structuralElementId)
    {
        if (Type == CellType.Empty)
            throw new InvalidOperationException(
                "An empty cell cannot reference a structural element.");

        return new WreckCell(
            Type,
            MaterialId,
            Integrity,
            structuralElementId);
    }

    #endregion

    #region Equality

    /// <summary>Compares type, material, and integrity.</summary>
    public readonly bool Equals(WreckCell other)
    {
        return Type == other.Type &&
               MaterialId == other.MaterialId &&
               StructuralElementId == other.StructuralElementId &&
               Integrity.Equals(other.Integrity);
    }

    /// <summary>Compares this cell with another object.</summary>
    public override readonly bool Equals(object obj)
    {
        return obj is WreckCell other && Equals(other);
    }

    /// <summary>Returns a hash based on all cell value components.</summary>
    public override readonly int GetHashCode()
    {
        return HashCode.Combine(
            Type,
            MaterialId,
            StructuralElementId,
            Integrity);
    }

    /// <summary>Returns true when all cell value components are equal.</summary>
    public static bool operator ==(WreckCell left, WreckCell right)
    {
        return left.Equals(right);
    }

    /// <summary>Returns true when any cell value component differs.</summary>
    public static bool operator !=(WreckCell left, WreckCell right)
    {
        return !left.Equals(right);
    }

    #endregion
}
