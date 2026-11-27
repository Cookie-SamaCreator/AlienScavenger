using System;
using System.Collections.Generic;
using UnityEngine;

public class LootGenerator : Singleton<LootGenerator>
{
    private const float DROP_AMOUNT_VARIATION = 0.3f;

    private struct WeightedResource
    {
        public ResourceData data;
        public float chance;

        public WeightedResource(ResourceData data, float chance)
        {
            this.data = data;
            this.chance = chance;
        }
    }

    [Serializable]
    private struct DifficultyAmountMultiplier
    {
        public Difficulty difficulty;
        [Min(0f)] public float multiplier;

        public DifficultyAmountMultiplier(Difficulty difficulty, float multiplier)
        {
            this.difficulty = difficulty;
            this.multiplier = multiplier;
        }
    }

    [SerializeField] private DifficultyAmountMultiplier[] difficultyMultipliers =
    {
        new(Difficulty.Easy, 0.5f),
        new(Difficulty.Normal, 1f),
        new(Difficulty.Hard, 2f)
    };

    public ResourceInventoryEntry[] GenerateLoot(ResourceTable resourceTable, float lootMultiplier = 1f)
    {
        if (resourceTable == null || resourceTable.resources == null || resourceTable.resources.Length == 0)
        {
            Debug.LogWarning("[LootGenerator] Resource table is null or empty. No loot generated.", this);
            return Array.Empty<ResourceInventoryEntry>();
        }

        if (float.IsNaN(lootMultiplier) || float.IsInfinity(lootMultiplier) || lootMultiplier < 0f)
        {
            Debug.LogWarning("[LootGenerator] Loot multiplier must be a finite, non-negative value.", this);
            return Array.Empty<ResourceInventoryEntry>();
        }

        List<WeightedResource> remainingResources = BuildWeightedResources(resourceTable.resources, out float totalChance);
        int dropLimit = Mathf.Min(Mathf.Max(0, resourceTable.dropCount), remainingResources.Count);
        List<ResourceInventoryEntry> loot = new(dropLimit);
        float amountMultiplier = GetAmountMultiplier(GetCurrentDifficulty()) * lootMultiplier;

        for (int i = 0; i < dropLimit && totalChance > 0f; i++)
        {
            float randomValue = UnityEngine.Random.Range(0f, totalChance);
            float cumulativeChance = 0f;
            int selectedIndex = -1;

            for (int j = 0; j < remainingResources.Count; j++)
            {
                cumulativeChance += remainingResources[j].chance;
                if (randomValue < cumulativeChance)
                {
                    selectedIndex = j;
                    break;
                }
            }

            // Random.Range can return its upper bound for floats, so use the last entry in that case.
            if (selectedIndex < 0)
            {
                selectedIndex = remainingResources.Count - 1;
            }

            WeightedResource selected = remainingResources[selectedIndex];
            loot.Add(new ResourceInventoryEntry(selected.data, GetAmountToDrop(selected.data, amountMultiplier)));
            totalChance -= selected.chance;
            remainingResources.RemoveAt(selectedIndex);
        }

        return loot.ToArray();
    }

    private static List<WeightedResource> BuildWeightedResources(
        ResourceEntry[] entries,
        out float totalChance)
    {
        List<WeightedResource> weightedResources = new(entries.Length);
        Dictionary<ResourceData, int> resourceIndices = new(entries.Length);
        totalChance = 0f;

        foreach (ResourceEntry entry in entries)
        {
            float chance = entry.data != null ? Mathf.Clamp(entry.dropChance, 0f, 100f) : 0f;
            if (chance <= 0f)
            {
                continue;
            }

            // Combine duplicate rows so one resource can only be selected once.
            if (resourceIndices.TryGetValue(entry.data, out int existingIndex))
            {
                WeightedResource existing = weightedResources[existingIndex];
                existing.chance += chance;
                weightedResources[existingIndex] = existing;
            }
            else
            {
                resourceIndices.Add(entry.data, weightedResources.Count);
                weightedResources.Add(new WeightedResource(entry.data, chance));
            }

            totalChance += chance;
        }

        return weightedResources;
    }

    private static Difficulty GetCurrentDifficulty()
    {
        return GameManager.Instance != null
            ? GameManager.Instance.CurrentDifficulty
            : Difficulty.Normal;
    }

    private float GetAmountMultiplier(Difficulty difficulty)
    {
        float multiplier = 1f;
        if (difficultyMultipliers == null)
        {
            return multiplier;
        }

        foreach (DifficultyAmountMultiplier setting in difficultyMultipliers)
        {
            if (setting.difficulty == difficulty)
            {
                return Mathf.Max(0f, setting.multiplier);
            }
        }

        return multiplier;
    }

    private static int GetAmountToDrop(ResourceData resourceData, float multiplier)
    {
        float scaledAmount = Mathf.Max(0, resourceData.DefaultDropAmount) * multiplier;
        if (scaledAmount >= int.MaxValue / (1f + DROP_AMOUNT_VARIATION))
        {
            return int.MaxValue;
        }

        float variedAmount = UnityEngine.Random.Range(
            scaledAmount * (1f - DROP_AMOUNT_VARIATION),
            scaledAmount * (1f + DROP_AMOUNT_VARIATION));
        return Mathf.Max(1, Mathf.RoundToInt(variedAmount));
    }
}
