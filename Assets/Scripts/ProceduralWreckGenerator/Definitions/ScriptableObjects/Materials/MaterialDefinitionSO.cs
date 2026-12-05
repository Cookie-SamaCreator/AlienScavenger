using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Editable source asset for one runtime material definition.</summary>
[CreateAssetMenu(fileName = "MaterialDefinition", menuName = "SpaceScavenger/PWG/Definitions/Material")]
public sealed class MaterialDefinitionSO : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private MaterialCategory category;
    [SerializeField] private float hardness = 1f;
    [SerializeField] private float density = 1f;
    [SerializeField, Range(0f, 1f)] private float baseIntegrity = 1f;
    [SerializeField] private List<string> tags = new List<string>();

    public string Id => id;
    public string DisplayName => displayName;
    public MaterialCategory Category => category;
    public float Hardness => hardness;
    public float Density => density;
    public float BaseIntegrity => baseIntegrity;
    public IReadOnlyList<string> Tags => tags;

    /// <summary>Converts serialized data into an independent runtime object.</summary>
    public MaterialDefinition ToRuntime()
    {
        return new MaterialDefinition(
            id, displayName, category, hardness, density, baseIntegrity, tags);
    }
}
