using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MaterialLibrary", menuName = "SpaceScavenger/PWG/Libraries/Materials")]
public sealed class MaterialLibrarySO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private List<MaterialDefinitionSO> definitions = new List<MaterialDefinitionSO>();

    public string Id => id;
    public IReadOnlyList<MaterialDefinitionSO> Definitions => definitions;
}
