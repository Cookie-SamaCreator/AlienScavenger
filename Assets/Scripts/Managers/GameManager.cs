using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Cannon;

public class GameManager : Singleton<GameManager>
{
    #region Constants and state

    private const string MAIN_MENU_SCENE_STRING = "MainMenu_Scene";
    private int credits;
    private DataManager dataManager;

    // Keep unsaved inventory fields out of credit-only saves until initialization completes.
    private bool payloadInitialized;
    private bool resourcesInitialized;
    private bool gameInitialized;
    private bool payloadProfilesInitialized;
    private bool unlockedProjectilesInitialized;
    private Difficulty currentDifficulty = Difficulty.Normal;
    private int maxPayloadSize = 5;
    private bool usePayloadProfiles;
    private List<PayloadProfile> payloadProfiles = new();
    private List<ProjectileData> unlockedProjectiles = new();

    #endregion

    #region Public state

    public List<PayloadEntry> PlayerPayload { get; private set; } = new();
    public List<ResourceInventoryEntry> PlayerResources { get; private set; } = new();

    public int Credits => credits;
    public Difficulty CurrentDifficulty => currentDifficulty;
    public int MaxPayloadSize => Mathf.Max(1, maxPayloadSize);
    public bool UsePayloadProfiles => usePayloadProfiles;

    #endregion

    #region Lifecycle and initialization

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
        {
            return;
        }

        dataManager = DataManager.Instance;
    }

    private void Start()
    {
        RefreshCreditsDisplay();
    }

    public bool InitializeGame()
    {
        if (gameInitialized)
        {
            return true;
        }

        if (dataManager == null)
        {
            dataManager = DataManager.Instance;
        }

        if (dataManager == null)
        {
            Debug.LogError("[GameManager] Cannot initialize because no DataManager is available.", this);
            return false;
        }

        dataManager.Load();
        SaveData saveData = dataManager.GetSaveData();
        credits = saveData != null ? Mathf.Max(0, saveData.PlayerCredits) : 0;

        PlayerPayload = saveData != null && saveData.HasPayloadData
            ? RestorePayload(saveData)
            : CopyPayload(dataManager.StartingPayload);
        PlayerResources = saveData != null && saveData.HasResourceData
            ? RestoreResources(saveData)
            : CopyResources(dataManager.StartingResources);
        maxPayloadSize = saveData != null && saveData.HasMaxPayloadSize
            ? Mathf.Max(1, saveData.MaxPayloadSize)
            : dataManager.StartingMaxPayloadSize;
        payloadProfiles = RestorePayloadProfiles(saveData);
        unlockedProjectiles = RestoreUnlockedProjectiles(saveData);
        usePayloadProfiles = ShouldUsePayloadProfiles(
            saveData,
            payloadProfiles);
        payloadInitialized = true;
        resourcesInitialized = true;
        payloadProfilesInitialized = true;
        gameInitialized = true;

        if (saveData != null
            && (!saveData.HasPayloadData
                || !saveData.HasResourceData
                || !saveData.HasMaxPayloadSize
                || !saveData.HasPayloadProfileSettings
                || !saveData.HasUnlockedProjectileData))
        {
            SaveProgress();
        }

        RefreshCreditsDisplay();
        return true;
    }

    private bool EnsureGameInitialized()
    {
        return InitializeGame();
    }

    #endregion

    #region Credits and shop

    public void AddCredits(int amount)
    {
        credits += amount;
        RefreshCreditsDisplay();
        SaveProgress();
    }

    public void AddCredits()
    {
        AddCredits(1);
    }

    public bool CanSpendCredits(int amount)
    {
        return amount >= 0 && credits >= amount;
    }

    public void SpendCredits(int amount)
    {
        if (!CanSpendCredits(amount))
        {
            Debug.LogWarning("[GameManager.SpendCredits] Transaction cancelled, not enough credits.");
            return;
        }

        credits -= amount;
        RefreshCreditsDisplay();
        SaveProgress();
    }

    public bool CanPurchaseOffer(ShopOffer offer)
    {
        if (!EnsureGameInitialized()
            || offer == null
            || offer.Amount <= 0
            || !CanSpendCredits(offer.Price))
        {
            return false;
        }

        return offer.Category switch
        {
            ShopCategory.Ammo => offer.ProjectileData != null
                                && CanAddPayloadEntry(offer.ProjectileData, offer.Amount),
            ShopCategory.Resources => offer.ResourceData != null
                                && CanAddResource(offer.ResourceData, offer.Amount),
            _ => false,
        };
    }

    public bool TryPurchaseOffer(ShopOffer offer)
    {
        if (!CanPurchaseOffer(offer))
        {
            if (offer != null
                && (offer.Category == ShopCategory.Cannon || offer.Category == ShopCategory.Collector))
            {
                Debug.LogWarning(
                    $"[GameManager] The {offer.Category} shop category has no supported inventory implementation yet.",
                    this);
            }

            return false;
        }

        // Keep the inventory update in memory; SpendCredits commits the completed transaction.
        bool offerAdded;
        switch (offer.Category)
        {
            case ShopCategory.Ammo:
                offerAdded = AddPayloadEntry(offer.ProjectileData, offer.Amount, false) == offer.Amount;
                if (offerAdded)
                    AddUnlockedProjectile(offer.ProjectileData);
                break;
            case ShopCategory.Resources:
                offerAdded = AddResource(offer.ResourceData, offer.Amount, false);
                break;
            default:
                return false;
        }

        if (!offerAdded)
        {
            Debug.LogError($"[GameManager] Could not grant the purchased offer '{offer.DisplayName}'.", this);
            return false;
        }

        SpendCredits(offer.Price);
        return true;
    }

    private void RefreshCreditsDisplay()
    {
        UIManager uiManager = UIManager.Instance;
        if (uiManager != null)
        {
            uiManager.RefreshCredits(credits);
        }
    }

    #endregion

    #region Resource inventory

    public bool AddResource(ResourceData data, int amount, bool save = true)
    {
        if (data == null)
        {
            Debug.LogError("[GameManager] Cannot add a resource because no ResourceData was provided.", this);
            return false;
        }

        if (amount <= 0)
        {
            Debug.LogWarning("[GameManager] Cannot add a non-positive amount to the player inventory.", this);
            return false;
        }

        if (!EnsureGameInitialized() || !resourcesInitialized)
        {
            return false;
        }

        ResourceInventoryEntry entry = FindResourceEntry(data);
        int updatedAmount;
        if (entry == null)
        {
            entry = new ResourceInventoryEntry(data, amount);
            PlayerResources.Add(entry);
            updatedAmount = amount;
        }
        else
        {
            if (entry.Amount > int.MaxValue - amount)
            {
                Debug.LogError($"[GameManager] Adding {amount} of '{data.name}' would exceed the inventory amount limit.", this);
                return false;
            }

            entry.Amount += amount;
            updatedAmount = entry.Amount;
        }

        Debug.Log($"[GameManager] Added {amount} '{data.name}' to inventory. Total: {updatedAmount}.", this);
        RefreshResourcesDisplay();
        SaveProgress(save);
        return true;
    }

    private bool CanAddResource(ResourceData data, int amount)
    {
        if (amount <= 0)
        {
            return false;
        }

        ResourceInventoryEntry entry = FindResourceEntry(data);
        return entry == null || entry.Amount <= int.MaxValue - amount;
    }

    private ResourceInventoryEntry FindResourceEntry(ResourceData data)
    {
        foreach (ResourceInventoryEntry entry in PlayerResources)
        {
            if (entry != null && entry.Data == data)
            {
                return entry;
            }
        }

        return null;
    }

    public bool SpendResource(ResourceData data, int amount)
    {
        if (data == null)
        {
            Debug.LogError("[GameManager] Cannot spend a resource because no ResourceData was provided.", this);
            return false;
        }

        if (amount <= 0)
        {
            Debug.LogWarning("[GameManager] Cannot spend a non-positive amount from the player inventory.", this);
            return false;
        }

        if (!EnsureGameInitialized() || !resourcesInitialized)
        {
            return false;
        }

        ResourceInventoryEntry entry = FindResourceEntry(data);
        if (entry == null || entry.Amount < amount)
        {
            return false;
        }

        entry.Amount -= amount;
        int remainingAmount = entry.Amount;
        if (remainingAmount == 0)
        {
            PlayerResources.Remove(entry);
        }

        Debug.Log($"[GameManager] Removed {amount} '{data.name}' from inventory. Remaining: {remainingAmount}.", this);
        RefreshResourcesDisplay();
        SaveProgress();
        return true;
    }

    private void RefreshResourcesDisplay()
    {
        UIManager uiManager = UIManager.Instance;
        if (uiManager != null)
        {
            uiManager.RefreshResourcesDisplay();
        }
    }

    public int GetResourceAmount(ResourceData data)
    {
        if (data == null)
        {
            Debug.LogError("[GameManager] Cannot get a resource amount without ResourceData.", this);
            return 0;
        }

        if (!EnsureGameInitialized() || !resourcesInitialized)
        {
            return 0;
        }

        ResourceInventoryEntry entry = FindResourceEntry(data);
        return entry != null ? entry.Amount : 0;
    }
    #endregion

    #region Payload inventory

    /// <summary>Adds ammunition for a projectile up to its configured capacity.</summary>
    /// <returns>The number of items actually added.</returns>
    public int AddPayloadEntry(ProjectileData projectileData, int amount = 1, bool save = true)
    {
        if (projectileData == null)
        {
            Debug.LogError("[GameManager] Cannot add payload because no ProjectileData was provided.", this);
            return 0;
        }

        if (amount <= 0)
        {
            Debug.LogWarning("[GameManager] Cannot add a non-positive amount to the player payload.", this);
            return 0;
        }

        if (!EnsureGameInitialized() || !payloadInitialized)
        {
            return 0;
        }

        int maxCapacity = Mathf.Max(0, projectileData.MaxCapacity);
        int existingAmount = 0;
        int firstEntryIndex = -1;

        for (int i = 0; i < PlayerPayload.Count; i++)
        {
            PayloadEntry entry = PlayerPayload[i];
            if (entry == null || entry.ProjectileData != projectileData)
            {
                continue;
            }

            if (firstEntryIndex < 0)
            {
                firstEntryIndex = i;
            }

            existingAmount += Mathf.Min(
                Mathf.Max(0, entry.Amount),
                maxCapacity - existingAmount);
        }

        int amountAdded = Mathf.Min(amount, Mathf.Max(0, maxCapacity - existingAmount));
        if (amountAdded <= 0)
        {
            return 0;
        }

        int updatedAmount = existingAmount + amountAdded;
        if (firstEntryIndex < 0)
        {
            PlayerPayload.Add(new PayloadEntry(projectileData, updatedAmount));
        }
        else
        {
            PlayerPayload[firstEntryIndex] = new PayloadEntry(projectileData, updatedAmount);
            for (int i = PlayerPayload.Count - 1; i > firstEntryIndex; i--)
            {
                if (PlayerPayload[i] != null && PlayerPayload[i].ProjectileData == projectileData)
                {
                    PlayerPayload.RemoveAt(i);
                }
            }
        }

        SaveProgress(save);
        return amountAdded;
    }

    private bool CanAddPayloadEntry(ProjectileData projectileData, int amount)
    {
        if (projectileData == null || amount <= 0)
        {
            return false;
        }

        int maxCapacity = Mathf.Max(0, projectileData.MaxCapacity);
        int existingAmount = 0;
        // Count duplicate records too, so older or malformed saves cannot exceed capacity.
        foreach (PayloadEntry entry in PlayerPayload)
        {
            if (entry == null || entry.ProjectileData != projectileData)
            {
                continue;
            }

            existingAmount += Mathf.Min(
                Mathf.Max(0, entry.Amount),
                Mathf.Max(0, maxCapacity - existingAmount));
        }

        return amount <= maxCapacity - existingAmount;
    }

    #endregion

    #region Payload capacity and profiles

    public ProjectileData[] GetUnlockedProjectiles()
    {
        if (!EnsureGameInitialized())
            return Array.Empty<ProjectileData>();

        return unlockedProjectiles.ToArray();
    }

    public bool IsProjectileUnlocked(ProjectileData projectileData)
    {
        if (projectileData == null || !EnsureGameInitialized())
            return false;

        return unlockedProjectiles.Any(
            unlocked => unlocked == projectileData
                || (!string.IsNullOrWhiteSpace(projectileData.ProjectileId)
                    && StringComparer.OrdinalIgnoreCase.Equals(
                        unlocked.ProjectileId,
                        projectileData.ProjectileId)));
    }

    public bool TryUnlockProjectile(ProjectileData projectileData, bool save = true)
    {
        if (projectileData == null)
        {
            Debug.LogError("[GameManager] Cannot unlock a projectile without ProjectileData.", this);
            return false;
        }

        if (!EnsureGameInitialized())
            return false;

        if (IsProjectileUnlocked(projectileData))
            return true;

        if (!AddUnlockedProjectile(projectileData))
            return false;

        if (!save || SaveProgress())
            return true;

        unlockedProjectiles.Remove(projectileData);
        SaveProgress(false);
        return false;
    }

    public int GetPlayerPayloadAmount(ProjectileData projectileData)
    {
        if (projectileData == null || !EnsureGameInitialized())
            return 0;

        long total = 0;
        foreach (PayloadEntry entry in PlayerPayload)
        {
            if (entry != null && entry.ProjectileData == projectileData)
                total += Mathf.Max(0, entry.Amount);
        }

        return (int)Math.Min(int.MaxValue, total);
    }

    public PayloadLoadoutEntry[] GetPlayerPayloadSnapshot()
    {
        if (!EnsureGameInitialized())
            return Array.Empty<PayloadLoadoutEntry>();

        List<PayloadLoadoutEntry> snapshot = new(PlayerPayload.Count);
        HashSet<ProjectileData> addedProjectiles = new();
        foreach (PayloadEntry entry in PlayerPayload)
        {
            if (entry == null
                || entry.ProjectileData == null
                || !addedProjectiles.Add(entry.ProjectileData))
                continue;

            int amount = GetPlayerPayloadAmount(entry.ProjectileData);
            if (amount > 0)
                snapshot.Add(new PayloadLoadoutEntry(entry.ProjectileData, amount));
        }

        return snapshot.ToArray();
    }

    public bool TryConsumePlayerPayload(ProjectileData projectileData)
    {
        if (projectileData == null || !EnsureGameInitialized() || !payloadInitialized)
            return false;

        for (int i = 0; i < PlayerPayload.Count; i++)
        {
            PayloadEntry entry = PlayerPayload[i];
            if (entry == null || entry.ProjectileData != projectileData || entry.Amount <= 0)
                continue;

            PlayerPayload[i] = new PayloadEntry(projectileData, entry.Amount - 1);
            if (SaveProgress())
                return true;

            PlayerPayload[i] = entry;
            SaveProgress(false);
            return false;
        }

        Debug.LogWarning(
            $"[GameManager] Cannot consume '{projectileData.name}': no ammunition remains in the player inventory.",
            this);
        return false;
    }

    public bool TryUpgradeMaxPayloadSize(int amount)
    {
        if (!EnsureGameInitialized() || amount <= 0)
        {
            if (amount <= 0)
                Debug.LogWarning("[GameManager] Payload capacity upgrade must be positive.", this);
            return false;
        }

        if (amount > int.MaxValue - maxPayloadSize)
        {
            Debug.LogError("[GameManager] Payload capacity upgrade exceeds the supported limit.", this);
            return false;
        }

        int previousCapacity = maxPayloadSize;
        maxPayloadSize += amount;
        if (SaveProgress())
            return true;

        maxPayloadSize = previousCapacity;
        SaveProgress(false);
        return false;
    }

    public PayloadProfile[] GetPayloadProfiles()
    {
        if (!EnsureGameInitialized())
            return Array.Empty<PayloadProfile>();

        PayloadProfile[] copies = new PayloadProfile[payloadProfiles.Count];
        for (int i = 0; i < payloadProfiles.Count; i++)
            copies[i] = payloadProfiles[i].Copy();
        return copies;
    }

    public bool TrySetUsePayloadProfiles(bool enabled)
    {
        if (!EnsureGameInitialized())
            return false;

        bool previousValue = usePayloadProfiles;
        usePayloadProfiles = enabled;
        if (SaveProgress())
            return true;

        usePayloadProfiles = previousValue;
        SaveProgress(false);
        return false;
    }

    public bool TrySavePayloadProfile(PayloadProfile profile)
    {
        if (profile == null || !EnsureGameInitialized())
            return false;

        PayloadProfile copy = profile.Copy();
        if (string.IsNullOrWhiteSpace(copy.ProfileName))
        {
            Debug.LogError("[GameManager] A payload profile must have a name.", this);
            return false;
        }
        copy.ProfileName = copy.ProfileName.Trim();

        if (!TryValidateProfile(copy))
            return false;

        if (string.IsNullOrWhiteSpace(copy.ProfileId))
            copy.ProfileId = Guid.NewGuid().ToString("N");
        else
            copy.ProfileId = copy.ProfileId.Trim();

        int existingIndex = payloadProfiles.FindIndex(
            item => StringComparer.Ordinal.Equals(item.ProfileId, copy.ProfileId));
        List<PayloadProfile> previousProfiles = CopyProfiles(payloadProfiles);
        if (copy.IsFavorite)
        {
            foreach (PayloadProfile existing in payloadProfiles)
                existing.IsFavorite = false;
        }

        if (existingIndex >= 0)
            payloadProfiles[existingIndex] = copy;
        else
            payloadProfiles.Add(copy);

        if (SaveProgress())
        {
            payloadProfilesInitialized = true;
            return true;
        }

        payloadProfiles = previousProfiles;
        SaveProgress(false);
        return false;
    }

    public bool TryDeletePayloadProfile(string profileId)
    {
        if (!EnsureGameInitialized() || string.IsNullOrWhiteSpace(profileId))
            return false;

        int index = payloadProfiles.FindIndex(
            profile => StringComparer.Ordinal.Equals(profile.ProfileId, profileId));
        if (index < 0)
        {
            Debug.LogWarning(
                $"[GameManager] Payload profile '{profileId}' could not be found.",
                this);
            return false;
        }

        List<PayloadProfile> previousProfiles = CopyProfiles(payloadProfiles);
        bool previousSetting = usePayloadProfiles;
        bool removedFavorite = payloadProfiles[index].IsFavorite;
        payloadProfiles.RemoveAt(index);
        if (removedFavorite && payloadProfiles.Count > 0)
            payloadProfiles[0].IsFavorite = true;
        if (payloadProfiles.Count == 0)
            usePayloadProfiles = false;

        if (SaveProgress())
            return true;

        payloadProfiles = previousProfiles;
        usePayloadProfiles = previousSetting;
        SaveProgress(false);
        return false;
    }

    public bool TryCreateLoadout(
        PayloadProfile profile,
        out PayloadLoadoutEntry[] loadout)
    {
        loadout = Array.Empty<PayloadLoadoutEntry>();
        if (profile == null || profile.Entries == null || profile.Entries.Count == 0)
            return false;

        List<PayloadLoadoutEntry> resolved = new(profile.Entries.Count);
        foreach (PayloadProfileEntry entry in profile.Entries)
        {
            if (entry == null || entry.ProjectileData == null || entry.Amount <= 0)
            {
                Debug.LogError(
                    $"[GameManager] Payload profile '{profile.ProfileName}' has an unresolved or invalid projectile entry.",
                    this);
                return false;
            }

            resolved.Add(new PayloadLoadoutEntry(entry.ProjectileData, entry.Amount));
        }

        loadout = resolved.ToArray();
        return true;
    }

    public bool TryPlayMission(
        MissionParameters parameters,
        PayloadProfile profile)
    {
        if (parameters == null)
        {
            Debug.LogError(
                "[GameManager] Cannot launch a mission without MissionParameters.",
                this);
            return false;
        }

        if (!TryCreateLoadout(profile, out PayloadLoadoutEntry[] loadout))
        {
            Debug.LogError(
                "[GameManager] Cannot launch the mission with the selected payload profile.",
                this);
            return false;
        }

        return TryPlayMission(parameters, loadout, profile);
    }

    public PayloadLoadoutEntry[] CreateDefaultLoadout(int maximumShots)
    {
        if (!EnsureGameInitialized() || maximumShots <= 0)
            return Array.Empty<PayloadLoadoutEntry>();

        int remaining = Mathf.Min(MaxPayloadSize, maximumShots);
        List<PayloadLoadoutEntry> loadout = new();
        HashSet<ProjectileData> addedProjectiles = new();
        foreach (PayloadEntry entry in PlayerPayload)
        {
            if (remaining <= 0)
                break;
            if (entry == null
                || entry.ProjectileData == null
                || entry.Amount <= 0
                || !addedProjectiles.Add(entry.ProjectileData))
                continue;

            int amount = Mathf.Min(
                GetPlayerPayloadAmount(entry.ProjectileData),
                remaining);
            loadout.Add(new PayloadLoadoutEntry(entry.ProjectileData, amount));
            remaining -= amount;
        }

        return loadout.ToArray();
    }

    private bool TryValidateProfile(PayloadProfile profile)
    {
        if (!Enum.IsDefined(
                typeof(PayloadProfileStructureFilter),
                profile.StructureFilter)
            || !Enum.IsDefined(
                typeof(PayloadProfileCivilizationFilter),
                profile.CivilizationFilter)
            || !Enum.IsDefined(
                typeof(PayloadProfileEnvironmentFilter),
                profile.EnvironmentFilter)
            || !Enum.IsDefined(
                typeof(PayloadProfileDifficultyFilter),
                profile.DifficultyFilter))
        {
            Debug.LogError(
                $"[GameManager] Payload profile '{profile.ProfileName}' has an invalid filter value.",
                this);
            return false;
        }

        if (profile.Entries == null || profile.Entries.Count == 0)
        {
            Debug.LogError("[GameManager] A payload profile must contain at least one projectile.", this);
            return false;
        }

        long totalShots = 0;
        HashSet<ProjectileData> projectiles = new();
        foreach (PayloadProfileEntry entry in profile.Entries)
        {
            if (entry == null || entry.ProjectileData == null || entry.Amount <= 0)
            {
                Debug.LogError(
                    $"[GameManager] Payload profile '{profile.ProfileName}' contains an invalid entry.",
                    this);
                return false;
            }

            if (!projectiles.Add(entry.ProjectileData))
            {
                Debug.LogError(
                    $"[GameManager] Payload profile '{profile.ProfileName}' contains the same projectile more than once.",
                    this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(entry.ProjectileData.ProjectileId))
            {
                Debug.LogError(
                    $"[GameManager] Projectile '{entry.ProjectileData.name}' has no stable ID.",
                    this);
                return false;
            }

            if (entry.Amount > entry.ProjectileData.MaxCapacity)
            {
                Debug.LogError(
                    $"[GameManager] The amount of '{entry.ProjectileData.name}' exceeds its per-projectile capacity.",
                    this);
                return false;
            }

            if (!IsProjectileUnlocked(entry.ProjectileData))
            {
                Debug.LogError(
                    $"[GameManager] Projectile '{entry.ProjectileData.name}' in profile '{profile.ProfileName}' is not unlocked.",
                    this);
                return false;
            }

            totalShots += entry.Amount;
            if (totalShots > MaxPayloadSize)
            {
                Debug.LogError(
                    $"[GameManager] Payload profile '{profile.ProfileName}' exceeds the player's payload capacity of {MaxPayloadSize}.",
                    this);
                return false;
            }
        }

        return true;
    }

    private static List<PayloadProfile> CopyProfiles(
        IEnumerable<PayloadProfile> source)
    {
        List<PayloadProfile> copies = new();
        if (source == null)
            return copies;

        foreach (PayloadProfile profile in source)
        {
            if (profile != null)
                copies.Add(profile.Copy());
        }

        return copies;
    }

    #endregion

    #region Save reset and inventory restoration

    public void ResetAfterSaveErased()
    {
        SaveData saveData = dataManager.GetSaveData();
        credits = saveData != null ? Mathf.Max(0, saveData.PlayerCredits) : 0;
        maxPayloadSize = saveData != null && saveData.HasMaxPayloadSize
            ? Mathf.Max(1, saveData.MaxPayloadSize)
            : dataManager.StartingMaxPayloadSize;
        PlayerPayload.Clear();
        if (saveData != null && saveData.HasPayloadData)
        {
            PlayerPayload.AddRange(RestorePayload(saveData));
        }
        PlayerResources = saveData != null && saveData.HasResourceData
            ? RestoreResources(saveData)
            : CopyResources(dataManager.StartingResources);
        payloadProfiles = RestorePayloadProfiles(saveData);
        unlockedProjectiles = RestoreUnlockedProjectiles(saveData);
        usePayloadProfiles = ShouldUsePayloadProfiles(
            saveData,
            payloadProfiles);

        payloadInitialized = true;
        resourcesInitialized = true;
        payloadProfilesInitialized = true;
        unlockedProjectilesInitialized = true;
        gameInitialized = true;

        RefreshCreditsDisplay();
    }

    private List<PayloadEntry> RestorePayload(SaveData saveData)
    {
        if (saveData.payloadEntries == null)
        {
            return new List<PayloadEntry>();
        }

        List<PayloadEntry> restoredPayload = new(saveData.payloadEntries.Count);
        foreach (SavedPayloadEntry savedEntry in saveData.payloadEntries)
        {
            if (savedEntry == null)
            {
                continue;
            }

            ProjectileData projectileData = dataManager.FindProjectileData(
                savedEntry.ProjectileId,
                savedEntry.ProjectileName);
            if (projectileData == null)
            {
                Debug.LogWarning(
                    $"[GameManager] Saved projectile '{savedEntry.ProjectileName ?? savedEntry.ProjectileId}' could not be found in the projectile catalog and will be skipped.",
                    this);
                continue;
            }

            restoredPayload.Add(
                new PayloadEntry(projectileData, Mathf.Max(0, savedEntry.Amount)));
        }

        return restoredPayload;
    }

    private List<PayloadProfile> RestorePayloadProfiles(SaveData saveData)
    {
        List<PayloadProfile> restoredProfiles = new();
        if (saveData == null || saveData.payloadProfiles == null)
            return restoredProfiles;

        bool favoriteProfileFound = false;
        foreach (PayloadProfile savedProfile in saveData.payloadProfiles)
        {
            if (savedProfile == null)
                continue;

            PayloadProfile profile = savedProfile.Copy();
            if (string.IsNullOrWhiteSpace(profile.ProfileId))
                profile.ProfileId = Guid.NewGuid().ToString("N");
            if (profile.Entries == null)
                profile.Entries = new List<PayloadProfileEntry>();

            for (int i = profile.Entries.Count - 1; i >= 0; i--)
            {
                PayloadProfileEntry entry = profile.Entries[i];
                if (entry == null)
                {
                    profile.Entries.RemoveAt(i);
                    continue;
                }

                ProjectileData data = dataManager.FindProjectileData(
                    entry.ProjectileId,
                    entry.ProjectileName);
                entry.Resolve(data);
                if (data == null)
                {
                    Debug.LogWarning(
                        $"[GameManager] Projectile '{entry.ProjectileName ?? entry.ProjectileId}' in profile '{profile.ProfileName}' could not be resolved.",
                        this);
                }
            }

            if (profile.IsFavorite && favoriteProfileFound)
                profile.IsFavorite = false;
            else if (profile.IsFavorite)
                favoriteProfileFound = true;

            restoredProfiles.Add(profile);
        }

        return restoredProfiles;
    }

    private static bool ShouldUsePayloadProfiles(
        SaveData saveData,
        List<PayloadProfile> profiles)
    {
        if (profiles == null || profiles.Count == 0)
            return false;

        return saveData == null
            || !saveData.HasPayloadProfileSettings
            || saveData.UsePayloadProfiles;
    }

    private List<ProjectileData> RestoreUnlockedProjectiles(SaveData saveData)
    {
        List<ProjectileData> restored = new();
        if (dataManager.StartingUnlockedProjectiles != null)
        {
            foreach (ProjectileData projectile in dataManager.StartingUnlockedProjectiles)
                AddUnlockedProjectile(restored, projectile);
        }

        if (saveData != null && saveData.HasUnlockedProjectileData)
        {
            if (saveData.unlockedProjectileEntries != null)
            {
                foreach (SavedProjectileEntry savedProjectile in saveData.unlockedProjectileEntries)
                {
                    if (savedProjectile == null)
                        continue;

                    ProjectileData projectile = dataManager.FindProjectileData(
                        savedProjectile.ProjectileId,
                        savedProjectile.ProjectileName);
                    if (projectile == null)
                    {
                        Debug.LogWarning(
                            $"[GameManager] Unlocked projectile '{savedProjectile.ProjectileName ?? savedProjectile.ProjectileId}' could not be resolved.",
                            this);
                        continue;
                    }

                    AddUnlockedProjectile(restored, projectile);
                }
            }
        }
        else
        {
            foreach (PayloadEntry entry in PlayerPayload)
            {
                if (entry != null && entry.Amount > 0)
                    AddUnlockedProjectile(restored, entry.ProjectileData);
            }

            foreach (PayloadProfile profile in payloadProfiles)
            {
                if (profile == null || profile.Entries == null)
                    continue;

                foreach (PayloadProfileEntry entry in profile.Entries)
                {
                    if (entry != null)
                        AddUnlockedProjectile(restored, entry.ProjectileData);
                }
            }
        }

        unlockedProjectilesInitialized = true;
        return restored;
    }

    private bool AddUnlockedProjectile(ProjectileData projectileData)
    {
        return AddUnlockedProjectile(unlockedProjectiles, projectileData);
    }

    private static bool AddUnlockedProjectile(
        List<ProjectileData> destination,
        ProjectileData projectileData)
    {
        if (destination == null
            || projectileData == null
            || string.IsNullOrWhiteSpace(projectileData.ProjectileId))
            return false;

        bool alreadyUnlocked = destination.Any(
            unlocked => unlocked == projectileData
                || StringComparer.OrdinalIgnoreCase.Equals(
                    unlocked.ProjectileId,
                    projectileData.ProjectileId));
        if (alreadyUnlocked)
            return false;

        destination.Add(projectileData);
        return true;
    }

    private List<ResourceInventoryEntry> RestoreResources(SaveData saveData)
    {
        List<ResourceInventoryEntry> restoredResources = new();
        if (saveData.resourceEntries == null)
        {
            return restoredResources;
        }

        foreach (SavedResourceEntry savedEntry in saveData.resourceEntries)
        {
            if (savedEntry == null || savedEntry.Amount <= 0)
            {
                continue;
            }

            ResourceData resourceData = dataManager.FindResourceData(
                savedEntry.ResourceId,
                savedEntry.ResourceName);
            if (resourceData == null)
            {
                Debug.LogWarning(
                    $"[GameManager] Saved resource '{savedEntry.ResourceName}' could not be found in the resource catalog or a Resources folder and will be skipped.",
                    this);
                continue;
            }

            restoredResources.Add(new ResourceInventoryEntry(resourceData, savedEntry.Amount));
        }

        return restoredResources;
    }

    private static List<ResourceInventoryEntry> CopyResources(List<ResourceInventoryEntry> source)
    {
        List<ResourceInventoryEntry> copiedResources = new(source != null ? source.Count : 0);
        if (source == null)
        {
            return copiedResources;
        }

        foreach (ResourceInventoryEntry entry in source)
        {
            if (entry != null && entry.Data != null && entry.Amount > 0)
            {
                copiedResources.Add(new ResourceInventoryEntry(entry.Data, entry.Amount));
            }
        }

        return copiedResources;
    }

    private static List<PayloadEntry> CopyPayload(List<PayloadEntry> source)
    {
        List<PayloadEntry> copiedPayload = new(source != null ? source.Count : 0);
        if (source == null)
        {
            return copiedPayload;
        }

        foreach (PayloadEntry entry in source)
        {
            if (entry != null && entry.ProjectileData != null)
            {
                copiedPayload.Add(new PayloadEntry(entry.ProjectileData, entry.Amount));
            }
        }

        return copiedPayload;
    }

    #endregion

    #region Persistence

    public bool SaveProgress(bool writeToDisk = true)
    {
        if (dataManager == null)
        {
            Debug.LogError("[GameManager] Cannot save progress because no DataManager is available.", this);
            return false;
        }

        SaveData saveData = dataManager.GetSaveData() ?? new SaveData();
        saveData.PlayerCredits = credits;

        if (payloadInitialized)
        {
            saveData.HasPayloadData = true;
            saveData.payloadEntries.Clear();
            foreach (PayloadEntry entry in PlayerPayload)
            {
                if (entry != null && entry.ProjectileData != null)
                {
                    saveData.payloadEntries.Add(new SavedPayloadEntry
                    {
                        ProjectileId = entry.ProjectileData.ProjectileId,
                        ProjectileName = entry.ProjectileData.name,
                        Amount = entry.Amount
                    });
                }
            }
        }

        if (resourcesInitialized)
        {
            saveData.HasResourceData = true;
            saveData.resourceEntries.Clear();
            foreach (ResourceInventoryEntry entry in PlayerResources)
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

        if (payloadProfilesInitialized)
        {
            saveData.HasMaxPayloadSize = true;
            saveData.MaxPayloadSize = MaxPayloadSize;
            saveData.HasPayloadProfileSettings = true;
            saveData.UsePayloadProfiles = usePayloadProfiles;
            saveData.payloadProfiles = CopyProfiles(payloadProfiles);
        }

        if (unlockedProjectilesInitialized)
        {
            saveData.HasUnlockedProjectileData = true;
            saveData.unlockedProjectileEntries = new List<SavedProjectileEntry>();
            foreach (ProjectileData projectile in unlockedProjectiles)
            {
                if (projectile == null)
                    continue;

                saveData.unlockedProjectileEntries.Add(new SavedProjectileEntry
                {
                    ProjectileId = projectile.ProjectileId,
                    ProjectileName = projectile.name
                });
            }
        }

        return dataManager.TrySave(saveData, writeToDisk);
    }

    #endregion

    #region Difficulty and scene navigation

    public void SetDifficulty(Difficulty difficulty)
    {
        currentDifficulty = difficulty;
    }

    public void StartGame()
    {
        LoadMainMenu();
    }

    public bool TryPlayMission(
        MissionParameters parameters,
        IReadOnlyList<PayloadLoadoutEntry> loadout)
    {
        return TryPlayMission(parameters, loadout, null);
    }

    private bool TryPlayMission(
        MissionParameters parameters,
        IReadOnlyList<PayloadLoadoutEntry> loadout,
        PayloadProfile payloadProfile)
    {
        if (parameters == null)
        {
            Debug.LogError(
                "[GameManager] Cannot launch a mission without MissionParameters.",
                this);
            return false;
        }

        MissionManager missionManager = MissionManager.Instance;
        if (missionManager == null)
        {
            Debug.LogError(
                "[GameManager] Cannot start a mission because no MissionManager is available.",
                this);
            return false;
        }

        if (!missionManager.TryPrepareMission(
                parameters,
                loadout,
                payloadProfile,
                out string error))
        {
            Debug.LogWarning(
                "[GameManager] Mission launch cancelled: " + error,
                this);
            return false;
        }

        if (!missionManager.TryLaunchPreparedMission(out error))
        {
            missionManager.CancelMissionPreparation();
            Debug.LogWarning("[GameManager] Mission launch cancelled: " + error, this);
            return false;
        }

        return true;
    }

    public void LoadMainMenu()
    {
        MissionManager.Instance?.ClearMission(false);
        SceneManager.LoadScene(MAIN_MENU_SCENE_STRING);
    }

    public void Quit()
    {
        SaveProgress();
        Debug.LogWarning("[GameManager.Quit] Application saved, now quitting...");
        Application.Quit();
    }

    #endregion
}
