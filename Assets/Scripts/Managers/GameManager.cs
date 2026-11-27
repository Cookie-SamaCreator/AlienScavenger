using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Cannon;

public class GameManager : Singleton<GameManager>
{
    #region Constants and state

    private const string GAME_SCENE_STRING = "Game_Scene";
    private const string MAIN_MENU_SCENE_STRING = "MainMenu_Scene";
    private int credits;
    private DataManager dataManager;

    // Keep unsaved inventory fields out of credit-only saves until initialization completes.
    private bool payloadInitialized;
    private bool resourcesInitialized;
    private bool gameInitialized;
    private Difficulty currentDifficulty = Difficulty.Normal;

    #endregion

    #region Public state

    public List<PayloadEntry> PlayerPayload { get; private set; } = new();
    public List<ResourceInventoryEntry> PlayerResources { get; private set; } = new();

    public int Credits => credits;
    public Difficulty CurrentDifficulty => currentDifficulty;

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

    public void InitializeGame()
    {
        if (gameInitialized)
        {
            return;
        }

        if (dataManager == null)
        {
            dataManager = DataManager.Instance;
        }

        if (dataManager == null)
        {
            Debug.LogError("[GameManager] Cannot initialize because no DataManager is available.", this);
            return;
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
        payloadInitialized = true;
        resourcesInitialized = true;
        gameInitialized = true;

        if (saveData != null && (!saveData.HasPayloadData || !saveData.HasResourceData))
        {
            SaveProgress();
        }

        RefreshCreditsDisplay();
    }

    private bool EnsureGameInitialized()
    {
        if (!gameInitialized)
        {
            InitializeGame();
        }

        return gameInitialized;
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
        RefreshPayloadDisplay();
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

    private void RefreshPayloadDisplay()
    {
        Cannon cannon = Cannon.Instance;
        if (cannon != null)
        {
            cannon.RefreshPayload();
        }
    }

    #endregion

    #region Save reset and inventory restoration

    public void ResetAfterSaveErased()
    {
        SaveData saveData = dataManager.GetSaveData();
        credits = saveData != null ? Mathf.Max(0, saveData.PlayerCredits) : 0;
        PlayerPayload.Clear();
        if (saveData != null && saveData.HasPayloadData)
        {
            PlayerPayload.AddRange(RestorePayload(saveData));
        }
        PlayerResources = saveData != null && saveData.HasResourceData
            ? RestoreResources(saveData)
            : CopyResources(dataManager.StartingResources);

        payloadInitialized = true;
        resourcesInitialized = true;
        gameInitialized = true;

        RefreshCreditsDisplay();
        RefreshPayloadDisplay();
    }

    private List<PayloadEntry> RestorePayload(SaveData saveData)
    {
        if (saveData.payloadEntries == null || dataManager.StartingPayload == null)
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

            PayloadEntry startingEntry = dataManager.StartingPayload.Find(
                entry => entry != null
                    && entry.ProjectileData != null
                    && entry.ProjectileData.name == savedEntry.ProjectileId);

            if (startingEntry == null)
            {
                Debug.LogWarning(
                    $"[GameManager] Saved projectile '{savedEntry.ProjectileId}' is not configured in the starting payload and will be skipped.",
                    this);
                continue;
            }

            restoredPayload.Add(
                new PayloadEntry(startingEntry.ProjectileData, Mathf.Max(0, savedEntry.Amount)));
        }

        return restoredPayload;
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

    public void SaveProgress(bool writeToDisk = true)
    {
        if (dataManager == null)
        {
            Debug.LogError("[GameManager] Cannot save progress because no DataManager is available.", this);
            return;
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
                        ProjectileId = entry.ProjectileData.name,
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

        dataManager.Save(saveData, writeToDisk);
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

    public void PlayGame()
    {
        LoadGame();
    }

    public void LoadGame()
    {
        SceneManager.LoadScene(GAME_SCENE_STRING); 
    }

    public void LoadMainMenu()
    {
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
