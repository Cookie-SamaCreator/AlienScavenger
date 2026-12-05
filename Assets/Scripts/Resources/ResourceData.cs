using System;
using UnityEngine;

[CreateAssetMenu(fileName = "ResourceData", menuName = "SpaceScavenger/Resources/ResourceData")]
public class ResourceData : ScriptableObject
{
    [SerializeField, HideInInspector] private string resourceId = string.Empty;

    public string resourceName = string.Empty;
    public Sprite resourceIcon;
    [Min(0)] public int resourceValue;
    [Min(0)] public int DefaultDropAmount;

    public string ResourceId => resourceId;

#if UNITY_EDITOR
    private void OnValidate()
    {
        string assetPath = UnityEditor.AssetDatabase.GetAssetPath(this);
        if (!string.IsNullOrEmpty(assetPath))
        {
            resourceId = UnityEditor.AssetDatabase.AssetPathToGUID(assetPath);
        }
    }
#endif
}

[Serializable]
public class ResourceInventoryEntry
{
    public ResourceData Data;
    public int Amount;

    public ResourceInventoryEntry(ResourceData data, int amount)
    {
        Data = data;
        Amount = amount;
    }
}

[Serializable]
public struct ResourceEntry
{
    public ResourceData data;
    [Range(0f, 100f)]
    public float dropChance; // in percentage (0-100)

    public ResourceEntry(ResourceData data, float dropChance)
    {
        this.data = data;
        this.dropChance = Mathf.Clamp(dropChance, 0f, 100f);
    }
}

[Serializable]
public class ResourceTable
{
    public int dropCount; // number of resources to drop
    public ResourceEntry[] resources;

    public ResourceTable(ResourceEntry[] resources)
    {
        this.resources = resources != null ? (ResourceEntry[])resources.Clone() : Array.Empty<ResourceEntry>();
    }
}
