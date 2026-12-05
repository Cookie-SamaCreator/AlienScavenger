using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CivilizationDefinition", menuName = "SpaceScavenger/PWG/Definitions/Civilization")]
public sealed class CivilizationDefinitionSO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private CivilizationType civilizationType;
    [SerializeField] private List<MaterialLibrarySO> materialLibraries = new List<MaterialLibrarySO>();
    [SerializeField] private List<StructuralLibrarySO> structuralLibraries = new List<StructuralLibrarySO>();
    [SerializeField] private List<PatternLibrarySO> patternLibraries = new List<PatternLibrarySO>();
    [SerializeField] private List<ModuleLibrarySO> moduleLibraries = new List<ModuleLibrarySO>();
    [SerializeField] private List<string> tags = new List<string>();

    public string Id => id;
    public string DisplayName => displayName;
    public CivilizationType CivilizationType => civilizationType;
    public IReadOnlyList<MaterialLibrarySO> MaterialLibraries => materialLibraries;
    public IReadOnlyList<StructuralLibrarySO> StructuralLibraries => structuralLibraries;
    public IReadOnlyList<PatternLibrarySO> PatternLibraries => patternLibraries;
    public IReadOnlyList<ModuleLibrarySO> ModuleLibraries => moduleLibraries;
    public IReadOnlyList<string> Tags => tags;

    public CivilizationDefinition ToRuntime()
    {
        var materialIds = new List<string>();
        foreach (MaterialLibrarySO library in materialLibraries)
            if (library != null) materialIds.Add(library.Id);

        var structuralIds = new List<string>();
        foreach (StructuralLibrarySO library in structuralLibraries)
            if (library != null) structuralIds.Add(library.Id);

        var patternIds = new List<string>();
        foreach (PatternLibrarySO library in patternLibraries)
            if (library != null) patternIds.Add(library.Id);

        var moduleIds = new List<string>();
        foreach (ModuleLibrarySO library in moduleLibraries)
            if (library != null) moduleIds.Add(library.Id);

        return new CivilizationDefinition(
            id, displayName, civilizationType,
            materialIds,
            structuralIds,
            patternIds,
            moduleIds,
            tags);
    }
}
