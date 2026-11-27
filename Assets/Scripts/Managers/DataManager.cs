using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class DataManager : Singleton<DataManager>
{
    #region Configuration and state

    private const string SaveFileName = "AlienSalvagerSaveData.json";

    [Header("Default Save File")]
    [SerializeField, Min(0)] private int startingCredits;
    [SerializeField] private List<Cannon.PayloadEntry> startingPayload = new();
    [SerializeField] private List<ResourceInventoryEntry> startingResources = new();
    [SerializeField] private List<ResourceData> resourceCatalog = new();
    [SerializeField] private List<ShopOffer> shopOffersCatalog = new();

    private SaveData saveData;
    private bool hasLoaded;
    private bool shopOffersLoaded;
    private ResourceData[] resourcesFolderData;
    private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    public List<Cannon.PayloadEntry> StartingPayload => startingPayload;
    public List<ResourceInventoryEntry> StartingResources => startingResources;
    public int StartingCredits => startingCredits;
    public List<ResourceData> ResourceCatalog => resourceCatalog;
    public List<ShopOffer> ShopOffers => shopOffersCatalog;

    #endregion

    #region Initialization and catalogs

    private void Start()
    {
        LoadResources();
        LoadShopOffers();
        Load();
        GameManager gameManager = GameManager.Instance;
        if (gameManager != null)
        {
            gameManager.InitializeGame();
        }
    }

    public ResourceData[] LoadResources()
    {
        resourcesFolderData = Resources.LoadAll<ResourceData>("ResourceData");
        return resourcesFolderData;
    }

    private void LoadShopOffers()
    {
        if (shopOffersLoaded)
        {
            return;
        }

        shopOffersCatalog ??= new List<ShopOffer>();

        ShopOffer[] shopOffers = Resources.LoadAll<ShopOffer>("ShopOffer");
        foreach (ShopOffer offer in shopOffers)
        {
            if (offer != null && !shopOffersCatalog.Contains(offer))
            {
                shopOffersCatalog.Add(offer);
            }
        }

        shopOffersLoaded = true;
    }

    #endregion

    #region Save and load

    public void Save(SaveData currentSaveData, bool writeToDisk = true)
    {
        if (currentSaveData == null)
        {
            Debug.LogError("[DataManager] Cannot save null save data.", this);
            return;
        }

        saveData = currentSaveData;
        if (writeToDisk)
        {
            Save();
        }
    }

    public void Save()
    {
        if (saveData == null)
        {
            Debug.LogError("[DataManager] Cannot save before data has been loaded or generated.", this);
            return;
        }

        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(SavePath, JsonUtility.ToJson(saveData, true));
        }
        catch (IOException exception)
        {
            Debug.LogError($"[DataManager] Could not write save file at '{SavePath}': {exception.Message}", this);
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError($"[DataManager] Permission denied while writing save file at '{SavePath}': {exception.Message}", this);
        }
    }

    public void Load()
    {
        if (hasLoaded)
        {
            return;
        }

        hasLoaded = true;
        if (!File.Exists(SavePath))
        {
            GenerateSaveData();
            return;
        }

        try
        {
            string json = File.ReadAllText(SavePath);
            saveData = JsonUtility.FromJson<SaveData>(json);
        }
        catch (IOException exception)
        {
            Debug.LogError($"[DataManager] Could not read save file at '{SavePath}': {exception.Message}", this);
            GenerateSaveData();
            return;
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError($"[DataManager] Permission denied while reading save file at '{SavePath}': {exception.Message}", this);
            GenerateSaveData();
            return;
        }
        catch (ArgumentException exception)
        {
            Debug.LogError($"[DataManager] Save file at '{SavePath}' is invalid: {exception.Message}", this);
            GenerateSaveData();
            return;
        }

        if (saveData == null)
        {
            Debug.LogError($"[DataManager] Save file at '{SavePath}' could not be deserialized. Starting with new data.", this);
            GenerateSaveData();
            return;
        }

        // Older save files may not contain inventory lists.
        saveData.payloadEntries ??= new List<SavedPayloadEntry>();
        saveData.resourceEntries ??= new List<SavedResourceEntry>();
    }

    public SaveData GetSaveData() => saveData;

    #endregion

    #region Resource and shop lookup

    public ResourceData FindResourceData(string resourceId, string resourceName)
    {
        return GetResourceByID(resourceId)
            ?? FindResourceInList(resourceCatalog, null, resourceName)
            ?? FindResourceInList(LoadResourcesIfNeeded(), null, resourceName);
    }

    public ResourceData GetResourceByID(string resourceId)
    {
        if (string.IsNullOrEmpty(resourceId))
        {
            return null;
        }

        return FindResourceInList(resourceCatalog, resourceId, null)
            ?? FindResourceInList(LoadResourcesIfNeeded(), resourceId, null);
    }

    public List<ShopOffer> GetShopOffersByCategory(ShopCategory category)
    {
        LoadShopOffers();
        List<ShopOffer> offers = new(shopOffersCatalog.Count);
        foreach (ShopOffer offer in shopOffersCatalog)
        {
            if (offer != null && offer.Category == category)
            {
                offers.Add(offer);
            }
        }

        return offers;
    }

    #endregion

    #region Save reset and application lifecycle

    public void EraseSaveData()
    {
        try
        {
            File.Delete(SavePath);
        }
        catch (IOException exception)
        {
            Debug.LogError($"[DataManager] Could not erase save file at '{SavePath}': {exception.Message}", this);
            return;
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError($"[DataManager] Permission denied while erasing save file at '{SavePath}': {exception.Message}", this);
            return;
        }

        hasLoaded = true;
        GenerateSaveData();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetAfterSaveErased();
        }

        if (EnergyManager.Instance != null)
        {
            EnergyManager.Instance.ResetAfterSaveErased();
        }
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused && saveData != null)
        {
            Save();
        }
    }

    private void OnApplicationQuit()
    {
        if (saveData != null)
        {
            Save();
        }
    }

    #endregion

    #region Default save generation

    private void GenerateSaveData()
    {
        saveData = new SaveData
        {
            PlayerCredits = Mathf.Max(0, startingCredits),
            HasPayloadData = true,
            HasResourceData = true
        };

        if (startingPayload != null)
        {
            foreach (Cannon.PayloadEntry entry in startingPayload)
            {
                if (entry != null && entry.ProjectileData != null)
                {
                    saveData.payloadEntries.Add(new SavedPayloadEntry
                    {
                        ProjectileId = entry.ProjectileData.name,
                        Amount = Mathf.Max(0, entry.Amount)
                    });
                }
            }
        }

        if (startingResources != null)
        {
            foreach (ResourceInventoryEntry entry in startingResources)
            {
                if (entry != null && entry.Data != null && entry.Amount > 0)
                {
                    saveData.resourceEntries.Add(new SavedResourceEntry
                    {
                        ResourceId = entry.Data.ResourceId,
                        ResourceName = entry.Data.name,
                        Amount = entry.Amount
                    });
                }
            }
        }

        Save();
    }

    #endregion

    #region Lookup helpers

    private static ResourceData FindResourceInList(
        IEnumerable<ResourceData> resourceDataList,
        string resourceId,
        string resourceName)
    {
        bool hasResourceId = !string.IsNullOrEmpty(resourceId);
        bool hasResourceName = !string.IsNullOrEmpty(resourceName);
        if (resourceDataList == null || (!hasResourceId && !hasResourceName))
        {
            return null;
        }

        foreach (ResourceData resourceData in resourceDataList)
        {
            if (resourceData == null)
            {
                continue;
            }

            if (hasResourceId && resourceData.ResourceId == resourceId)
            {
                return resourceData;
            }

            if (hasResourceName && resourceData.name == resourceName)
            {
                return resourceData;
            }
        }

        return null;
    }

    private ResourceData[] LoadResourcesIfNeeded()
    {
        return resourcesFolderData ?? LoadResources();
    }

    #endregion
}

#region Serialized save models

public enum Difficulty
{
    Easy,
    Normal,
    Hard
}

[Serializable]
public class SaveData
{
    public int PlayerCredits;
    public string PlayerName;
    public int PlayerLevel;
    public float PlayerXP;
    public string PlayerID;
    public bool HasEnergyData;
    public int CurrentEnergy;
    public int MaxEnergy;
    public long NextEnergyRechargeUtcTicks;
    public bool HasPayloadData;
    public List<SavedPayloadEntry> payloadEntries = new();
    public bool HasResourceData;
    public List<SavedResourceEntry> resourceEntries = new();
}

[Serializable]
public class SavedPayloadEntry
{
    public string ProjectileId;
    public int Amount;
}

[Serializable]
public class SavedResourceEntry
{
    public string ResourceId;
    public string ResourceName;
    public int Amount;
}

#endregion
