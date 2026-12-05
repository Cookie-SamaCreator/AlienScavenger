using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StructuralLibrary", menuName = "SpaceScavenger/PWG/Libraries/Structural")]
public sealed class StructuralLibrarySO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private List<StructuralElementDefinitionSO> definitions = new List<StructuralElementDefinitionSO>();

    public string Id => id;
    public IReadOnlyList<StructuralElementDefinitionSO> Definitions => definitions;
}
