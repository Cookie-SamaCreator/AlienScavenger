using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PatternLibrary", menuName = "SpaceScavenger/PWG/Libraries/Patterns")]
public sealed class PatternLibrarySO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private List<PatternDefinitionSO> definitions = new List<PatternDefinitionSO>();

    public string Id => id;
    public IReadOnlyList<PatternDefinitionSO> Definitions => definitions;
}
