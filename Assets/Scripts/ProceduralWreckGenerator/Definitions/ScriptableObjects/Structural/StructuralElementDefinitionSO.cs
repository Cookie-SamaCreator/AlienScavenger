using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Editable source asset for one logical structural element.</summary>
[CreateAssetMenu(fileName = "StructuralElementDefinition", menuName = "SpaceScavenger/PWG/Definitions/Structural Element")]
public sealed class StructuralElementDefinitionSO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private StructuralElementCategory category;
    [SerializeField] private MaterialDefinitionSO defaultMaterial;
    [SerializeField] private TileBase ruleTile;
    [SerializeField] private CellType cellType = CellType.Structural;
    [SerializeField] private Vector2Int footprint = new Vector2Int(1, 1);
    [SerializeField] private float structuralStrength = 1f;
    [SerializeField] private ElementRotation allowedRotations = ElementRotation.All;
    [SerializeField] private List<string> tags = new List<string>();

    public string Id => id;
    public string DisplayName => displayName;
    public StructuralElementCategory Category => category;
    public MaterialDefinitionSO DefaultMaterial => defaultMaterial;
    public TileBase RuleTile => ruleTile;
    public CellType CellType => cellType;
    public Vector2Int Footprint => footprint;
    public float StructuralStrength => structuralStrength;
    public ElementRotation AllowedRotations => allowedRotations;
    public IReadOnlyList<string> Tags => tags;

    public StructuralElementDefinition ToRuntime()
    {
        if (defaultMaterial == null)
            throw new System.InvalidOperationException(
                "Structural element '" + name + "' has no default material.");

        return new StructuralElementDefinition(
            id, displayName, category, defaultMaterial.Id, cellType,
            new GridSize(footprint.x, footprint.y),
            structuralStrength,
            ElementRotationUtility.Normalize(allowedRotations),
            tags);
    }
}
