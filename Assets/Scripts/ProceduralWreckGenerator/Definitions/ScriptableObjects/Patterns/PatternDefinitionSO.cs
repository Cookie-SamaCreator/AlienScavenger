using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PatternCellData
{
    [SerializeField] public int x;
    [SerializeField] public int y;
    [SerializeField] public StructuralElementDefinitionSO structuralElement;
    [SerializeField] public CellType type = CellType.Structural;
    [SerializeField] public MaterialDefinitionSO material;
    [SerializeField] public bool isRequired = true;
    [SerializeField] public bool canBeModified = true;
}

/// <summary>Editable source asset for a predefined logical pattern.</summary>
[CreateAssetMenu(fileName = "PatternDefinition", menuName = "SpaceScavenger/PWG/Definitions/Pattern")]
public sealed class PatternDefinitionSO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private PatternCategory category;
    [SerializeField] private Vector2Int dimensions = new Vector2Int(1, 1);
    [SerializeField] private List<PatternCellData> cells = new List<PatternCellData>();
    [SerializeField] private ElementRotation allowedRotations = ElementRotation.All;
    [SerializeField] private float selectionWeight = 1f;
    [SerializeField] private List<string> tags = new List<string>();

    public string Id => id;
    public string DisplayName => displayName;
    public PatternCategory Category => category;
    public Vector2Int Dimensions => dimensions;
    public IReadOnlyList<PatternCellData> Cells => cells;
    public ElementRotation AllowedRotations => allowedRotations;
    public float SelectionWeight => selectionWeight;
    public IReadOnlyList<string> Tags => tags;

    public PatternDefinition ToRuntime()
    {
        var runtimeCells = new List<PatternCellDefinition>();
        if (cells != null)
        {
            foreach (PatternCellData cell in cells)
            {
                if (cell == null)
                    throw new InvalidOperationException("Pattern '" + name + "' contains a null cell.");
                if (cell.structuralElement != null)
                {
                    if (cell.structuralElement.DefaultMaterial == null)
                    {
                        throw new InvalidOperationException(
                            "Structural element '" +
                            cell.structuralElement.name +
                            "' has no default material.");
                    }

                    runtimeCells.Add(new PatternCellDefinition(
                        cell.x,
                        cell.y,
                        cell.structuralElement.CellType,
                        cell.structuralElement.Id,
                        cell.structuralElement.DefaultMaterial.Id,
                        cell.isRequired,
                        cell.canBeModified));
                    continue;
                }

                if (cell.material == null)
                    throw new InvalidOperationException(
                        "Pattern '" + name + "' contains a cell with no material.");

                runtimeCells.Add(new PatternCellDefinition(
                    cell.x, cell.y, cell.type, cell.material.Id,
                    cell.isRequired, cell.canBeModified));
            }
        }

        return new PatternDefinition(
            id, displayName, category, dimensions.x, dimensions.y,
            runtimeCells,
            ElementRotationUtility.Normalize(allowedRotations),
            selectionWeight,
            tags);
    }

    public void SetDimensions(Vector2Int value)
    {
        dimensions = new Vector2Int(
            Mathf.Max(1, value.x),
            Mathf.Max(1, value.y));
        cells.RemoveAll(cell =>
            cell == null ||
            cell.x < 0 ||
            cell.y < 0 ||
            cell.x >= dimensions.x ||
            cell.y >= dimensions.y);
    }

    public void PaintCell(
        int x,
        int y,
        StructuralElementDefinitionSO structuralElement)
    {
        if (x < 0 || y < 0 || x >= dimensions.x || y >= dimensions.y)
            throw new ArgumentOutOfRangeException(
                nameof(x),
                "Painted cell is outside pattern bounds.");
        if (structuralElement == null)
            throw new ArgumentNullException(nameof(structuralElement));

        PatternCellData existing =
            cells.Find(cell => cell != null && cell.x == x && cell.y == y);
        if (existing == null)
        {
            existing = new PatternCellData();
            cells.Add(existing);
        }

        existing.x = x;
        existing.y = y;
        existing.structuralElement = structuralElement;
        existing.type = structuralElement.CellType;
        existing.material = structuralElement.DefaultMaterial;
    }

    public void ClearCell(int x, int y)
    {
        cells.RemoveAll(cell =>
            cell != null && cell.x == x && cell.y == y);
    }

    public StructuralElementDefinitionSO GetStructuralElementAt(int x, int y)
    {
        PatternCellData cell =
            cells.Find(item => item != null && item.x == x && item.y == y);
        return cell != null ? cell.structuralElement : null;
    }
}
