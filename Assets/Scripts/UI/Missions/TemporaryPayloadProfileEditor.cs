using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TemporaryPayloadProfileEditor : MonoBehaviour
{
    [Header("Temporary payload panel")]
    [SerializeField] private GameObject temporaryPayloadPanel;
    [SerializeField] private Transform payloadEntryContainer;
    [SerializeField] private PayloadProfileEntryUI payloadEntryPrefab;
    [SerializeField] private TMP_Text payloadCapacityText;
    [SerializeField] private Button addEntryButton;
    [SerializeField] private Button saveAsPlayerProfileButton;

    [Header("Projectile selection panel")]
    [SerializeField] private GameObject entryTypePanel;
    [SerializeField] private Transform entryTypeContainer;
    [SerializeField] private PayloadEntryType entryTypePrefab;
    [SerializeField] private Button closeEntryTypePanelButton;

    private readonly List<PayloadProfileEntryUI> entries = new();
    private GameManager gameManager;
    private MissionManager missionManager;
    private MissionParameters currentMission;
    private PayloadProfile workingProfile;
    private int maximumPayloadSize;
    private string savedProfileId;
    private string savedProfileName;

    private void OnEnable()
    {
        BindButton(addEntryButton, OpenEntryTypes);
        BindButton(closeEntryTypePanelButton, CloseEntryTypes);
        BindButton(saveAsPlayerProfileButton, SaveAsPlayerProfile);
    }

    private void OnDisable()
    {
        UnbindButton(addEntryButton, OpenEntryTypes);
        UnbindButton(closeEntryTypePanelButton, CloseEntryTypes);
        UnbindButton(saveAsPlayerProfileButton, SaveAsPlayerProfile);
    }

    public bool Show(
        MissionParameters mission,
        PayloadProfile initialProfile)
    {
        gameManager = GameManager.Instance;
        missionManager = MissionManager.Instance;
        if (gameManager == null
            || missionManager == null
            || !gameManager.InitializeGame())
        {
            Debug.LogError(
                "[TemporaryPayloadProfileEditor] Required managers are unavailable.",
                this);
            return false;
        }

        if (mission == null || gameManager.UsePayloadProfiles)
        {
            Debug.LogWarning(
                "[TemporaryPayloadProfileEditor] The temporary payload is only available for a selected mission while saved profiles are disabled.",
                this);
            Hide();
            return false;
        }

        if (!HasRequiredReferences())
        {
            Debug.LogError(
                "[TemporaryPayloadProfileEditor] Required temporary payload UI references are missing.",
                this);
            return false;
        }

        currentMission = mission;
        maximumPayloadSize =
            missionManager.GetEffectivePayloadCapacity(mission);
        workingProfile = initialProfile != null
            ? initialProfile.Copy()
            : new PayloadProfile();
        workingProfile.ProfileId = string.Empty;
        workingProfile.ProfileName = "Temporary Profile";
        workingProfile.IsFavorite = false;
        workingProfile.StructureFilter = PayloadProfileStructureFilter.Any;
        workingProfile.CivilizationFilter = PayloadProfileCivilizationFilter.Any;
        workingProfile.EnvironmentFilter = PayloadProfileEnvironmentFilter.Any;
        workingProfile.DifficultyFilter = PayloadProfileDifficultyFilter.Any;
        workingProfile.Entries ??= new List<PayloadProfileEntry>();
        savedProfileId = null;
        savedProfileName = null;

        CloseEntryTypes();
        ClearChildren(entryTypeContainer);
        BuildPayloadEntries();
        RefreshEntries();
        temporaryPayloadPanel.SetActive(true);
        return true;
    }

    public void Hide()
    {
        currentMission = null;
        workingProfile = null;
        savedProfileId = null;
        savedProfileName = null;
        entries.Clear();

        ClearChildren(payloadEntryContainer);
        ClearChildren(entryTypeContainer);
        if (entryTypePanel != null)
            entryTypePanel.SetActive(false);
        if (temporaryPayloadPanel != null)
            temporaryPayloadPanel.SetActive(false);
    }

    private bool HasRequiredReferences()
    {
        return temporaryPayloadPanel != null
            && payloadEntryContainer != null
            && payloadEntryPrefab != null
            && addEntryButton != null
            && entryTypePanel != null
            && entryTypeContainer != null
            && entryTypePrefab != null
            && closeEntryTypePanelButton != null;
    }

    private void BuildPayloadEntries()
    {
        ClearChildren(payloadEntryContainer);
        entries.Clear();

        for (int i = workingProfile.Entries.Count - 1; i >= 0; i--)
        {
            PayloadProfileEntry profileEntry = workingProfile.Entries[i];
            if (profileEntry == null
                || profileEntry.ProjectileData == null
                || profileEntry.Amount <= 0
                || profileEntry.ProjectileData.MaxCapacity <= 0)
            {
                workingProfile.Entries.RemoveAt(i);
                continue;
            }

            int amount = Mathf.Min(
                profileEntry.Amount,
                profileEntry.ProjectileData.MaxCapacity);
            if (amount <= 0)
            {
                workingProfile.Entries.RemoveAt(i);
                continue;
            }

            profileEntry.Amount = amount;
        }

        foreach (PayloadProfileEntry profileEntry in workingProfile.Entries)
        {
            PayloadProfileEntryUI entryUI =
                Instantiate(payloadEntryPrefab, payloadEntryContainer, false);
            entryUI.Initialize(
                profileEntry.ProjectileData,
                profileEntry.Amount,
                delta => ChangeAmount(profileEntry.ProjectileData, delta));
            entries.Add(entryUI);
        }
    }

    private void OpenEntryTypes()
    {
        if (workingProfile == null
            || GetTotalShots() >= maximumPayloadSize)
        {
            return;
        }

        if (PopulateEntryTypes() == 0)
        {
            Debug.LogWarning(
                "[TemporaryPayloadProfileEditor] No other unlocked projectile can be added to the temporary payload.",
                this);
            return;
        }

        entryTypePanel.SetActive(true);
    }

    private int PopulateEntryTypes()
    {
        ClearChildren(entryTypeContainer);
        int createdCount = 0;
        foreach (ProjectileData projectile in gameManager.GetUnlockedProjectiles())
        {
            if (projectile == null
                || projectile.MaxCapacity <= 0
                || FindEntry(projectile) != null)
            {
                continue;
            }

            PayloadEntryType entryType =
                Instantiate(entryTypePrefab, entryTypeContainer, false);
            entryType.Initialize(projectile, AddProjectile);
            createdCount++;
        }

        return createdCount;
    }

    private void AddProjectile(ProjectileData projectile)
    {
        if (workingProfile == null
            || projectile == null
            || !gameManager.IsProjectileUnlocked(projectile)
            || projectile.MaxCapacity <= 0
            || FindEntry(projectile) != null
            || GetTotalShots() >= maximumPayloadSize)
        {
            Debug.LogWarning(
                "[TemporaryPayloadProfileEditor] The selected projectile cannot be added to the temporary payload.",
                this);
            return;
        }

        PayloadProfileEntry newEntry = new(projectile, 1);
        workingProfile.Entries.Add(newEntry);
        if (!ApplyPayloadSelection())
        {
            workingProfile.Entries.Remove(newEntry);
            return;
        }

        PayloadProfileEntryUI entryUI =
            Instantiate(payloadEntryPrefab, payloadEntryContainer, false);
        entryUI.Initialize(projectile, 1, delta => ChangeAmount(projectile, delta));
        entries.Add(entryUI);
        RefreshEntries();

        if (GetTotalShots() >= maximumPayloadSize)
        {
            CloseEntryTypes();
            ClearChildren(entryTypeContainer);
        }
        else
        {
            PopulateEntryTypes();
        }
    }

    private void ChangeAmount(ProjectileData projectile, int delta)
    {
        if (workingProfile == null || projectile == null || delta == 0)
            return;

        PayloadProfileEntry profileEntry = FindEntry(projectile);
        PayloadProfileEntryUI entryUI = FindEntryUI(projectile);
        if (profileEntry == null || entryUI == null)
            return;

        int previousAmount = profileEntry.Amount;
        int updatedAmount = previousAmount + delta;
        if (updatedAmount > projectile.MaxCapacity
            || (delta > 0 && GetTotalShots() >= maximumPayloadSize))
        {
            return;
        }

        if (updatedAmount <= 0)
            workingProfile.Entries.Remove(profileEntry);
        else
            profileEntry.Amount = updatedAmount;

        if (!ApplyPayloadSelection())
        {
            if (updatedAmount <= 0)
                workingProfile.Entries.Add(profileEntry);
            profileEntry.Amount = previousAmount;
            RefreshEntries();
            return;
        }

        if (updatedAmount <= 0)
        {
            entries.Remove(entryUI);
            Destroy(entryUI.gameObject);
        }
        else
        {
            entryUI.SetAmount(updatedAmount);
        }

        RefreshEntries();
        if (entryTypePanel.activeSelf)
            PopulateEntryTypes();
    }

    private void SaveAsPlayerProfile()
    {
        if (workingProfile == null || GetTotalShots() <= 0)
        {
            Debug.LogWarning(
                "[TemporaryPayloadProfileEditor] Add at least one projectile before saving this payload as a player profile.",
                this);
            return;
        }

        PayloadProfile profileToSave = workingProfile.Copy();
        profileToSave.ProfileId = savedProfileId ?? Guid.NewGuid().ToString("N");
        profileToSave.ProfileName = savedProfileName ?? GetNextSavedProfileName();
        profileToSave.IsFavorite = false;
        profileToSave.StructureFilter = PayloadProfileStructureFilter.Any;
        profileToSave.CivilizationFilter = PayloadProfileCivilizationFilter.Any;
        profileToSave.EnvironmentFilter = PayloadProfileEnvironmentFilter.Any;
        profileToSave.DifficultyFilter = PayloadProfileDifficultyFilter.Any;

        if (!gameManager.TrySavePayloadProfile(profileToSave))
        {
            Debug.LogError(
                "[TemporaryPayloadProfileEditor] The temporary payload could not be saved as a player profile.",
                this);
            return;
        }

        savedProfileId = profileToSave.ProfileId;
        savedProfileName = profileToSave.ProfileName;
    }

    private bool ApplyPayloadSelection()
    {
        if (!missionManager.SelectTemporaryPayloadProfile(
                workingProfile,
                out string error))
        {
            Debug.LogWarning(
                "[TemporaryPayloadProfileEditor] The temporary payload change was rejected: " + error,
                this);
            return false;
        }

        return true;
    }

    private PayloadProfileEntry FindEntry(ProjectileData projectile)
    {
        foreach (PayloadProfileEntry entry in workingProfile.Entries)
        {
            if (entry != null && entry.ProjectileData == projectile)
                return entry;
        }

        return null;
    }

    private PayloadProfileEntryUI FindEntryUI(ProjectileData projectile)
    {
        foreach (PayloadProfileEntryUI entry in entries)
        {
            if (entry != null && entry.ProjectileData == projectile)
                return entry;
        }

        return null;
    }

    private int GetTotalShots()
    {
        long total = 0;
        foreach (PayloadProfileEntry entry in workingProfile.Entries)
        {
            if (entry != null)
                total += Mathf.Max(0, entry.Amount);
        }

        return (int)Math.Min(int.MaxValue, total);
    }

    private void RefreshEntries()
    {
        int totalShots = GetTotalShots();
        if (payloadCapacityText != null)
        {
            payloadCapacityText.SetText(
                "Payload capacity : {0}/{1}",
                totalShots,
                maximumPayloadSize);
        }

        foreach (PayloadProfileEntryUI entry in entries)
        {
            if (entry != null)
                entry.Refresh(totalShots, maximumPayloadSize);
        }

        addEntryButton.interactable = totalShots < maximumPayloadSize
            && HasAvailableProjectile();
        if (saveAsPlayerProfileButton != null)
            saveAsPlayerProfileButton.interactable = totalShots > 0;
    }

    private bool HasAvailableProjectile()
    {
        foreach (ProjectileData projectile in gameManager.GetUnlockedProjectiles())
        {
            if (projectile != null
                && projectile.MaxCapacity > 0
                && FindEntry(projectile) == null)
            {
                return true;
            }
        }

        return false;
    }

    private string GetNextSavedProfileName()
    {
        const string prefix = "Temporary Profile";
        HashSet<string> existingNames = new(StringComparer.OrdinalIgnoreCase);
        foreach (PayloadProfile profile in gameManager.GetPayloadProfiles())
        {
            if (profile != null && !string.IsNullOrWhiteSpace(profile.ProfileName))
                existingNames.Add(profile.ProfileName.Trim());
        }

        if (!existingNames.Contains(prefix))
            return prefix;

        for (int number = 2; ; number++)
        {
            string candidate = prefix + " " + number;
            if (!existingNames.Contains(candidate))
                return candidate;
        }
    }

    private void CloseEntryTypes()
    {
        if (entryTypePanel != null)
            entryTypePanel.SetActive(false);
    }

    private static void ClearChildren(Transform container)
    {
        if (container == null)
            return;

        for (int i = container.childCount - 1; i >= 0; i--)
        {
            GameObject child = container.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    private static void BindButton(
        Button button,
        UnityEngine.Events.UnityAction callback)
    {
        if (button == null)
            return;

        button.onClick.RemoveListener(callback);
        button.onClick.AddListener(callback);
    }

    private static void UnbindButton(
        Button button,
        UnityEngine.Events.UnityAction callback)
    {
        if (button != null)
            button.onClick.RemoveListener(callback);
    }
}
