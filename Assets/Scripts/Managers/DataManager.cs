using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class DataManager : Singleton<DataManager>
{
    [Serializable]
    private class StructureFilterIconEntry
    {
        public PayloadProfileStructureFilter Filter =
            PayloadProfileStructureFilter.Any;
        public Sprite Icon = null;
    }

    [Serializable]
    private class CivilizationFilterIconEntry
    {
        public PayloadProfileCivilizationFilter Filter =
            PayloadProfileCivilizationFilter.Any;
        public Sprite Icon = null;
    }

    [Serializable]
    private class EnvironmentFilterIconEntry
    {
        public PayloadProfileEnvironmentFilter Filter =
            PayloadProfileEnvironmentFilter.Any;
        public Sprite Icon = null;
    }

    [Serializable]
    private class DifficultyFilterColorEntry
    {
        public PayloadProfileDifficultyFilter Filter =
            PayloadProfileDifficultyFilter.Any;
        public Color Color = Color.white;
    }

    #region Configuration and state

    private const string SaveFileName = "AlienSalvagerSaveData.json";

    [Header("Default Save File")]
    [SerializeField, Min(0)] private int startingCredits;
    [SerializeField, Min(1)] private int startingMaxPayloadSize = 5;
    [SerializeField] private List<Cannon.PayloadEntry> startingPayload = new();
    [SerializeField] private List<ProjectileData> startingUnlockedProjectiles = new();
    [SerializeField] private List<ResourceInventoryEntry> startingResources = new();
    [SerializeField] private List<ResourceData> resourceCatalog = new();
    [SerializeField] private List<ProjectileData> projectileCatalog = new();
    [SerializeField] private List<ShopOffer> shopOffersCatalog = new();
    [SerializeField] private List<MissionParameters> missionParametersCatalog = new();

    [Header("Testing")]
    [SerializeField] private bool autoReset;

    [Header("Default Assets")]
    [SerializeField] private Sprite defaultMissionIcon;

    [Header("Filters Asset")]
    [SerializeField] private Sprite defaultStructureIcon; // Use the default if the corresponding filter icon is null
    [SerializeField] private Sprite defaultCivilizationIcon;
    [SerializeField] private Sprite defaultEnvironmentIcon;
    [SerializeField] private List<StructureFilterIconEntry> structureFilterIcons = new();
    [SerializeField] private List<CivilizationFilterIconEntry> civilizationFilterIcons = new();
    [SerializeField] private List<EnvironmentFilterIconEntry> environmentFilterIcons = new();
    [SerializeField] private List<DifficultyFilterColorEntry> difficultyFilterColors = new();

    //[SerializeField] private Sprite alienCivilizationIcon;
    //[SerializeField] private Sprite humanCivilizationIcon;
    //[SerializeField] private Sprite anyCivilizationIcon;

    private SaveData saveData;
    private bool hasLoaded;
    private bool shopOffersLoaded;
    private bool missionParametersLoaded;
    private ResourceData[] resourcesFolderData;
    private string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    public List<Cannon.PayloadEntry> StartingPayload => startingPayload;
    public List<ProjectileData> StartingUnlockedProjectiles => startingUnlockedProjectiles;
    public List<ResourceInventoryEntry> StartingResources => startingResources;
    public int StartingCredits => startingCredits;
    public int StartingMaxPayloadSize => Mathf.Max(1, startingMaxPayloadSize);
    public List<ResourceData> ResourceCatalog => resourceCatalog;
    public List<ShopOffer> ShopOffers => shopOffersCatalog;
    public List<MissionParameters> MissionParametersCatalog => missionParametersCatalog;

    public Sprite DefaultMissionIcon => defaultMissionIcon;

    #endregion

    #region Initialization and catalogs

    private void Start()
    {
        LoadResources();
        LoadShopOffers();
        LoadMissionParameters();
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

    public MissionParameters[] LoadMissionParameters()
    {
        missionParametersLoaded = true;
        missionParametersCatalog ??=
            new List<MissionParameters>();

        MissionParameters[] parameters =
            Resources.LoadAll<MissionParameters>(
                "MissionParameters");

        missionParametersCatalog.Clear();
        HashSet<MissionParameters> unique =
            new();
        foreach (MissionParameters parameter in parameters)
        {
            if (parameter != null && unique.Add(parameter))
                missionParametersCatalog.Add(parameter);
        }

        return missionParametersCatalog.ToArray();
    }

    public MissionParameters FindMissionParameters(
        string missionId)
    {
        if (string.IsNullOrWhiteSpace(missionId))
            return null;

        if (!missionParametersLoaded)
            LoadMissionParameters();

        foreach (MissionParameters parameters
                 in missionParametersCatalog)
        {
            if (parameters != null &&
                StringComparer.OrdinalIgnoreCase.Equals(
                    parameters.MissionId,
                    missionId.Trim()))
            {
                return parameters;
            }
        }

        return null;
    }

    #endregion

    #region Save and load

    public void Save(SaveData currentSaveData, bool writeToDisk = true)
    {
        TrySave(currentSaveData, writeToDisk);
    }

    public bool TrySave(SaveData currentSaveData, bool writeToDisk = true)
    {
        if (currentSaveData == null)
        {
            Debug.LogError("[DataManager] Cannot save null save data.", this);
            return false;
        }

        saveData = currentSaveData;
        return !writeToDisk || TrySave();
    }

    public void Save()
    {
        TrySave();
    }

    public bool TrySave()
    {
        if (saveData == null)
        {
            Debug.LogError("[DataManager] Cannot save before data has been loaded or generated.", this);
            return false;
        }

        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(SavePath, JsonUtility.ToJson(saveData, true));
            return true;
        }
        catch (IOException exception)
        {
            Debug.LogError($"[DataManager] Could not write save file at '{SavePath}': {exception.Message}", this);
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError($"[DataManager] Permission denied while writing save file at '{SavePath}': {exception.Message}", this);
        }

        return false;
    }

    public void Load()
    {
        if (hasLoaded)
        {
            return;
        }

        if (autoReset && TryDeleteSaveFile())
        {
            GenerateSaveData();
            hasLoaded = true;
            Debug.LogWarning(
                "[DataManager] Auto Reset is enabled. Starting with fresh save data.",
                this);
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
        saveData.unlockedProjectileEntries ??= new List<SavedProjectileEntry>();
        saveData.resourceEntries ??= new List<SavedResourceEntry>();
        saveData.payloadProfiles ??= new List<PayloadProfile>();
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

    public ProjectileData FindProjectileData(
        string projectileId,
        string projectileName)
    {
        string legacyProjectileName = string.IsNullOrWhiteSpace(projectileName)
            ? projectileId
            : projectileName;

        if (projectileCatalog != null)
        {
            foreach (ProjectileData projectile in projectileCatalog)
            {
                ProjectileData found = MatchProjectile(
                    projectile,
                    projectileId,
                    legacyProjectileName);
                if (found != null)
                    return found;
            }
        }

        if (startingPayload != null)
        {
            foreach (Cannon.PayloadEntry entry in startingPayload)
            {
                ProjectileData found = MatchProjectile(
                    entry != null ? entry.ProjectileData : null,
                    projectileId,
                    legacyProjectileName);
                if (found != null)
                    return found;
            }
        }

        if (startingUnlockedProjectiles != null)
        {
            foreach (ProjectileData projectile in startingUnlockedProjectiles)
            {
                ProjectileData found = MatchProjectile(
                    projectile,
                    projectileId,
                    legacyProjectileName);
                if (found != null)
                    return found;
            }
        }

        LoadShopOffers();
        foreach (ShopOffer offer in shopOffersCatalog)
        {
            ProjectileData found = MatchProjectile(
                offer != null ? offer.ProjectileData : null,
                projectileId,
                legacyProjectileName);
            if (found != null)
                return found;
        }

        return null;
    }

    private static ProjectileData MatchProjectile(
        ProjectileData projectileData,
        string projectileId,
        string projectileName)
    {
        if (projectileData == null)
            return null;

        if (!string.IsNullOrWhiteSpace(projectileId)
            && StringComparer.OrdinalIgnoreCase.Equals(
                projectileData.ProjectileId,
                projectileId.Trim()))
            return projectileData;

        if (!string.IsNullOrWhiteSpace(projectileName)
            && StringComparer.OrdinalIgnoreCase.Equals(
                projectileData.name,
                projectileName.Trim()))
            return projectileData;

        return null;
    }

    public Sprite GetStructureIcon(PayloadProfileStructureFilter filter)
    {
        if (structureFilterIcons != null)
        {
            foreach (StructureFilterIconEntry entry in structureFilterIcons)
            {
                if (entry != null && entry.Filter == filter && entry.Icon != null)
                    return entry.Icon;
            }
        }

        return defaultStructureIcon;
    }

    public Sprite GetCivilizationIcon(PayloadProfileCivilizationFilter filter)
    {
        if (civilizationFilterIcons != null)
        {
            foreach (CivilizationFilterIconEntry entry in civilizationFilterIcons)
            {
                if (entry != null && entry.Filter == filter && entry.Icon != null)
                    return entry.Icon;
            }
        }

        return defaultCivilizationIcon;
    }

    public Sprite GetEnvironmentIcon(PayloadProfileEnvironmentFilter filter)
    {
        if (environmentFilterIcons != null)
        {
            foreach (EnvironmentFilterIconEntry entry in environmentFilterIcons)
            {
                if (entry != null && entry.Filter == filter && entry.Icon != null)
                    return entry.Icon;
            }
        }

        return defaultEnvironmentIcon;
    }

    public string GetDifficultyLetter(PayloadProfileDifficultyFilter filter)
    {
        string difficultyName = filter.ToString();
        return difficultyName.Length > 0
            ? char.ToUpperInvariant(difficultyName[0]).ToString()
            : string.Empty;
    }

    public Color GetDifficultyColor(PayloadProfileDifficultyFilter filter)
    {
        if (difficultyFilterColors != null)
        {
            foreach (DifficultyFilterColorEntry entry in difficultyFilterColors)
            {
                if (entry != null && entry.Filter == filter)
                {
                    Color color = entry.Color;
                    color.a = 1f;
                    return color;
                }
            }
        }

        switch (filter)
        {
            case PayloadProfileDifficultyFilter.Easy:
                return Color.green;
            case PayloadProfileDifficultyFilter.Normal:
                return Color.yellow;
            case PayloadProfileDifficultyFilter.Hard:
                return Color.red;
            default:
                return Color.white;
        }
    }

    #endregion

    #region Save reset and application lifecycle

    public void EraseSaveData()
    {
        if (!TryDeleteSaveFile())
        {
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

    private bool TryDeleteSaveFile()
    {
        try
        {
            File.Delete(SavePath);
            return true;
        }
        catch (IOException exception)
        {
            Debug.LogError($"[DataManager] Could not erase save file at '{SavePath}': {exception.Message}", this);
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError($"[DataManager] Permission denied while erasing save file at '{SavePath}': {exception.Message}", this);
            return false;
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
            HasMaxPayloadSize = true,
            MaxPayloadSize = StartingMaxPayloadSize,
            HasPayloadData = true,
            HasUnlockedProjectileData = true,
            HasResourceData = true,
            HasPayloadProfileSettings = true,
            UsePayloadProfiles = true,
            payloadProfiles = new List<PayloadProfile>()
        };

        if (startingPayload != null)
        {
            foreach (Cannon.PayloadEntry entry in startingPayload)
            {
                if (entry != null && entry.ProjectileData != null)
                {
                    saveData.payloadEntries.Add(new SavedPayloadEntry
                    {
                        ProjectileId = entry.ProjectileData.ProjectileId,
                        ProjectileName = entry.ProjectileData.name,
                        Amount = Mathf.Max(0, entry.Amount)
                    });
                }
            }
        }

        if (startingUnlockedProjectiles != null)
        {
            foreach (ProjectileData projectile in startingUnlockedProjectiles)
            {
                if (projectile != null)
                {
                    saveData.unlockedProjectileEntries.Add(new SavedProjectileEntry
                    {
                        ProjectileId = projectile.ProjectileId,
                        ProjectileName = projectile.name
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
    public bool HasUnlockedProjectileData;
    public List<SavedProjectileEntry> unlockedProjectileEntries = new();
    public bool HasMaxPayloadSize;
    public int MaxPayloadSize;
    public bool HasPayloadProfileSettings;
    public bool UsePayloadProfiles;
    public List<PayloadProfile> payloadProfiles = new();
    public bool HasResourceData;
    public List<SavedResourceEntry> resourceEntries = new();
}

[Serializable]
public class SavedPayloadEntry
{
    public string ProjectileId;
    public string ProjectileName;
    public int Amount;
}

[Serializable]
public class SavedProjectileEntry
{
    public string ProjectileId;
    public string ProjectileName;
}

[Serializable]
public class SavedResourceEntry
{
    public string ResourceId;
    public string ResourceName;
    public int Amount;
}

#endregion
