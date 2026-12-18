using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ModuleDefinition", menuName = "SpaceScavenger/PWG/Definitions/Module")]
public sealed class ModuleDefinitionSO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private ModuleCategory category;
    [SerializeField] private GameObject prefab;
    [SerializeField] private Vector2Int footprint = new Vector2Int(1, 1);
    [SerializeField] private float selectionWeight = 1f;
    [SerializeField] private List<string> requiredTags = new List<string>();
    [SerializeField] private List<string> forbiddenTags = new List<string>();
    [SerializeField] private List<string> tags = new List<string>();

    public string Id => id;
    public string DisplayName => displayName;
    public ModuleCategory Category => category;
    public GameObject Prefab => prefab;
    public Vector2Int Footprint => footprint;
    public float SelectionWeight => selectionWeight;
    public IReadOnlyList<string> RequiredTags => requiredTags;
    public IReadOnlyList<string> ForbiddenTags => forbiddenTags;
    public IReadOnlyList<string> Tags => tags;

    public ModuleDefinition ToRuntime()
    {
        return new ModuleDefinition(
            id, displayName, category, new GridSize(footprint.x, footprint.y),
            selectionWeight, requiredTags, forbiddenTags, tags);
    }
}
