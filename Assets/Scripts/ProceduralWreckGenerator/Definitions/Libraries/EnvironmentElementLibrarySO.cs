using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EnvironmentElementLibrary", menuName = "AlienSalvager/PWG/Libraries/Environment Elements")]
public sealed class EnvironmentElementLibrarySO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private List<EnvironmentElementDefinitionSO> definitions = new List<EnvironmentElementDefinitionSO>();

    public string Id => id;
    public IReadOnlyList<EnvironmentElementDefinitionSO> Definitions => definitions;
}
