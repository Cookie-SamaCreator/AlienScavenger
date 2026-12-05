using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnvironmentLibrary", menuName = "SpaceScavenger/PWG/Libraries/Environments")]
public sealed class EnvironmentLibrarySO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private List<EnvironmentDefinitionSO> definitions = new List<EnvironmentDefinitionSO>();

    public string Id => id;
    public IReadOnlyList<EnvironmentDefinitionSO> Definitions => definitions;
}
