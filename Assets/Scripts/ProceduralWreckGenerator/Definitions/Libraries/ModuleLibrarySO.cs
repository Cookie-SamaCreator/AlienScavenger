using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ModuleLibrary", menuName = "SpaceScavenger/PWG/Libraries/Modules")]
public sealed class ModuleLibrarySO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private List<ModuleDefinitionSO> definitions = new List<ModuleDefinitionSO>();

    public string Id => id;
    public IReadOnlyList<ModuleDefinitionSO> Definitions => definitions;
}
