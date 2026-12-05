using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PatternCellData
{
    [SerializeField] public int x;
    [SerializeField] public int y;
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
            runtimeCells, allowedRotations, selectionWeight, tags);
    }
}
