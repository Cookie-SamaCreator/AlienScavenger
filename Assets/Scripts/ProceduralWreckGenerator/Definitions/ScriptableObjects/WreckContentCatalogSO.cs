using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(
    fileName = "WreckContentCatalog",
    menuName = "SpaceScavenger/PWG/Content Catalog")]
public sealed class WreckContentCatalogSO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private CivilizationType civilizationType =
        CivilizationType.Human;
    [SerializeField] private EnvironmentDefinitionSO environment;
    [SerializeField] private List<MaterialDefinitionSO> materials = new();
    [SerializeField] private List<StructuralElementDefinitionSO> structuralElements = new();
    [SerializeField] private List<PatternDefinitionSO> patterns = new();
    [SerializeField] private List<ModuleDefinitionSO> modules = new();
    [SerializeField] private List<EnvironmentElementDefinitionSO> environmentElements = new();

    public string Id => id;
    public string DisplayName => displayName;
    public CivilizationType CivilizationType => civilizationType;
    public EnvironmentDefinitionSO Environment => environment;
    public IReadOnlyList<MaterialDefinitionSO> Materials => materials;
    public IReadOnlyList<StructuralElementDefinitionSO> StructuralElements =>
        structuralElements;
    public IReadOnlyList<PatternDefinitionSO> Patterns => patterns;
    public IReadOnlyList<ModuleDefinitionSO> Modules => modules;
    public IReadOnlyList<EnvironmentElementDefinitionSO> EnvironmentElements =>
        environmentElements;

    public WreckVisualLibrary CreateVisualLibrary()
    {
        var visuals = new List<WreckVisualDefinition>();
        var mappings = new List<WreckVisualMapping>();
        foreach (StructuralElementDefinitionSO element in structuralElements)
        {
            if (element == null || element.RuleTile == null)
                continue;

            string visualId = "visual.structural." + element.Id;
            visuals.Add(new WreckVisualDefinition(
                visualId,
                WreckVisualRepresentation.Tilemap,
                "tile." + element.Id));
            mappings.Add(new WreckVisualMapping(
                "structural:" + element.Id,
                visualId));
        }

        foreach (ModuleDefinitionSO module in modules)
        {
            if (module == null || module.Prefab == null)
                continue;

            string visualId = "visual.module." + module.Id;
            visuals.Add(new WreckVisualDefinition(
                visualId,
                WreckVisualRepresentation.Prefab,
                "prefab." + module.Id));
            mappings.Add(new WreckVisualMapping(module.Id, visualId));
        }

        return new WreckVisualLibrary(visuals, mappings);
    }

    public void RegisterPresentationAssets(
        WreckUnityPresentationRenderer renderer)
    {
        if (renderer == null)
            throw new System.ArgumentNullException(nameof(renderer));

        foreach (StructuralElementDefinitionSO element in structuralElements)
        {
            if (element != null && element.RuleTile != null)
                renderer.RegisterTile(
                    "tile." + element.Id,
                    element.RuleTile);
        }

        foreach (ModuleDefinitionSO module in modules)
        {
            if (module != null && module.Prefab != null)
                renderer.RegisterPrefab(
                    "prefab." + module.Id,
                    module.Prefab);
        }
    }
}
