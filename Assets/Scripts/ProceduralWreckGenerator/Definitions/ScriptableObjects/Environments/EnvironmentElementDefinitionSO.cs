using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnvironmentElementDefinition", menuName = "AlienSalvager/PWG/Definitions/Environment Element")]
public sealed class EnvironmentElementDefinitionSO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private EnvironmentElementCategory category;
    [SerializeField] private bool hasFootprint;
    [SerializeField] private Vector2Int footprint = new Vector2Int(1, 1);
    [SerializeField] private float selectionWeight = 1f;
    [SerializeField] private bool isDestructible;
    [SerializeField] private List<string> tags = new List<string>();

    public string Id => id;
    public string DisplayName => displayName;
    public EnvironmentElementCategory Category => category;
    public bool HasFootprint => hasFootprint;
    public Vector2Int Footprint => footprint;
    public float SelectionWeight => selectionWeight;
    public bool IsDestructible => isDestructible;
    public IReadOnlyList<string> Tags => tags;

    public EnvironmentElementDefinition ToRuntime()
    {
        GridSize? runtimeFootprint = hasFootprint
            ? new GridSize?(new GridSize(footprint.x, footprint.y))
            : null;

        return new EnvironmentElementDefinition(
            id, displayName, category, runtimeFootprint,
            selectionWeight, isDestructible, tags);
    }
}
