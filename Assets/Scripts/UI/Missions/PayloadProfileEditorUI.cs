using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PayloadProfileEditorUI : MonoBehaviour
{
    [Header("Editor panel")]
    [SerializeField] private GameObject editorPanel;
    [SerializeField] private TMP_InputField profileNameInput;
    [SerializeField] private Button setFavoriteButton;
    [SerializeField] private TMP_Text payloadCapacityText;
    [SerializeField] private Button saveButton;
    [SerializeField] private Transform payloadEntryContainer;
    [SerializeField] private PayloadProfileEntryUI payloadEntryPrefab;
    [SerializeField] private Button closePanelButton;

    [Header("Editor panel - Filters")]
    [SerializeField] private Image structureFilterIcon;
    [SerializeField] private Image civilizationFilterIcon;
    [SerializeField] private Image environmentFilterIcon;
    [SerializeField] private TMP_Text difficultyFilterText;
 
    [Header("Entry Type Management")]
    [SerializeField] private Button addEntryButton;
    [SerializeField] private GameObject entryTypePanel;
    [SerializeField] private Transform entryTypeContainer;
    [SerializeField] private PayloadEntryType entryTypePrefab;
    [SerializeField] private Button closeEntryTypePanelButton;

    [Header("Filters panel")]
    [SerializeField] private GameObject filtersPanel;
    [SerializeField] private Button openFiltersPanelButton;
    [SerializeField] private Button closeFiltersPanelButton;
    [SerializeField] private TMP_Dropdown structureFilterDropdown;
    [SerializeField] private TMP_Dropdown civilizationFilterDropdown;
    [SerializeField] private TMP_Dropdown environmentFilterDropdown;
    [SerializeField] private TMP_Dropdown difficultyFilterDropdown;

    private readonly List<PayloadProfileEntryUI> entries = new();
    private GameManager gameManager;
    private PayloadProfile profileBeingEdited;
    private Action<PayloadProfile> savedCallback;
    private int maximumPayloadSize;

    private void OnEnable()
    {
        BindButton(saveButton, SaveProfile);
        BindButton(setFavoriteButton, SetFavorite);
        BindButton(closePanelButton, CloseEditor);
        BindButton(addEntryButton, OpenEntryTypes);
        BindButton(closeEntryTypePanelButton, CloseEntryTypes);
        BindButton(openFiltersPanelButton, OpenFiltersPanel);
        BindButton(closeFiltersPanelButton, CloseFiltersPanel);
    }

    private void OnDisable()
    {
        UnbindButton(saveButton, SaveProfile);
        UnbindButton(setFavoriteButton, SetFavorite);
        UnbindButton(closePanelButton, CloseEditor);
        UnbindButton(addEntryButton, OpenEntryTypes);
        UnbindButton(closeEntryTypePanelButton, CloseEntryTypes);
        UnbindButton(openFiltersPanelButton, OpenFiltersPanel);
        UnbindButton(closeFiltersPanelButton, CloseFiltersPanel);
    }

    public bool Open(PayloadProfile profile, Action<PayloadProfile> onSaved)
    {
        gameManager = GameManager.Instance;
        if (gameManager == null || !gameManager.InitializeGame())
        {
            Debug.LogError("[PayloadProfileEditorUI] GameManager is unavailable.", this);
            return false;
        }

        if (editorPanel == null)
        {
            Debug.LogError("[PayloadProfileEditorUI] Editor panel is not assigned.", this);
            return false;
        }

        if (!HasRequiredReferences())
        {
            Debug.LogError(
                "[PayloadProfileEditorUI] Required profile editor UI references are missing.",
                this);
            return false;
        }

        profileBeingEdited = profile != null ? profile.Copy() : new PayloadProfile();
        profileBeingEdited.Entries ??= new List<PayloadProfileEntry>();
        savedCallback = onSaved;
        maximumPayloadSize = gameManager.MaxPayloadSize;

        ConfigureFilterDropdowns(profileBeingEdited);
        RefreshFilters();
        profileNameInput.text = profileBeingEdited.ProfileName ?? string.Empty;
        setFavoriteButton.interactable = !profileBeingEdited.IsFavorite;
        CloseEntryTypes();
        CloseFiltersPanel();

        if (!BuildPayloadEntries(profileBeingEdited))
            return false;

        RefreshEntries();
        if (!editorPanel.activeSelf)
            editorPanel.SetActive(true);
        return true;
    }

    private void RefreshFilters()
    {
        if (profileBeingEdited == null)
            return;

        DataManager dataManager = DataManager.Instance;
        if (dataManager == null)
        {
            Debug.LogError(
                "[PayloadProfileEditorUI] DataManager is unavailable while refreshing filter icons.",
                this);
            return;
        }

        PayloadProfileStructureFilter structType = profileBeingEdited.StructureFilter;
        if (structureFilterIcon != null)
            structureFilterIcon.sprite = dataManager.GetStructureIcon(structType);

        PayloadProfileCivilizationFilter civType = profileBeingEdited.CivilizationFilter;
        if (civilizationFilterIcon != null)
            civilizationFilterIcon.sprite = dataManager.GetCivilizationIcon(civType);

        PayloadProfileEnvironmentFilter envType = profileBeingEdited.EnvironmentFilter;
        if (environmentFilterIcon != null)
            environmentFilterIcon.sprite = dataManager.GetEnvironmentIcon(envType);

        PayloadProfileDifficultyFilter difficulty = profileBeingEdited.DifficultyFilter;
        if (difficultyFilterText != null)
        {
            difficultyFilterText.text = dataManager.GetDifficultyLetter(difficulty);
            difficultyFilterText.color = dataManager.GetDifficultyColor(difficulty);
        }
    }

    private bool HasRequiredReferences()
    {
        return editorPanel != null
            && profileNameInput != null
            && setFavoriteButton != null
            && saveButton != null
            && closePanelButton != null
            && payloadEntryContainer != null
            && payloadEntryPrefab != null
            && addEntryButton != null
            && entryTypePanel != null
            && entryTypeContainer != null
            && entryTypePrefab != null
            && closeEntryTypePanelButton != null;
    }

    private bool BuildPayloadEntries(PayloadProfile profile)
    {
        ClearChildren(payloadEntryContainer);
        entries.Clear();

        if (profile.Entries == null)
            return true;

        foreach (PayloadProfileEntry profileEntry in profile.Entries)
        {
            if (profileEntry == null || profileEntry.Amount <= 0)
                continue;
            if (profileEntry.ProjectileData == null)
            {
                Debug.LogError(
                    $"[PayloadProfileEditorUI] Profile '{profile.ProfileName}' contains an unresolved projectile.",
                    this);
                return false;
            }

            int entryMaximum = Mathf.Min(
                profileEntry.ProjectileData.MaxCapacity,
                maximumPayloadSize);
            if (entryMaximum <= 0)
            {
                Debug.LogError(
                    $"[PayloadProfileEditorUI] Projectile '{profileEntry.ProjectileData.name}' has no usable capacity.",
                    this);
                return false;
            }

            int amount = Mathf.Clamp(profileEntry.Amount, 1, entryMaximum);
            PayloadProfileEntryUI entryUI =
                Instantiate(payloadEntryPrefab, payloadEntryContainer, false);
            entryUI.Initialize(
                profileEntry.ProjectileData,
                amount,
                delta => ChangeAmount(profileEntry.ProjectileData, delta));
            profileEntry.Amount = amount;
            entries.Add(entryUI);
        }

        profile.Entries.RemoveAll(entry => entry == null || entry.Amount <= 0);
        return true;
    }

    private void ConfigureFilterDropdowns(PayloadProfile profile)
    {
        ConfigureEnumDropdown(
            structureFilterDropdown,
            profile.StructureFilter,
            PayloadProfileStructureFilter.Any);
        ConfigureEnumDropdown(
            civilizationFilterDropdown,
            profile.CivilizationFilter,
            PayloadProfileCivilizationFilter.Any);
        ConfigureEnumDropdown(
            environmentFilterDropdown,
            profile.EnvironmentFilter,
            PayloadProfileEnvironmentFilter.Any);
        ConfigureEnumDropdown(
            difficultyFilterDropdown,
            profile.DifficultyFilter,
            PayloadProfileDifficultyFilter.Any);
    }

    private static void ConfigureEnumDropdown<TEnum>(
        TMP_Dropdown dropdown,
        TEnum selectedValue,
        TEnum defaultValue)
        where TEnum : struct, Enum
    {
        if (dropdown == null)
            return;

        Array values = Enum.GetValues(typeof(TEnum));
        List<string> options = new(Enum.GetNames(typeof(TEnum)));
        dropdown.ClearOptions();
        dropdown.AddOptions(options);

        int selectedIndex = Array.IndexOf(values, selectedValue);
        if (selectedIndex < 0)
            selectedIndex = Array.IndexOf(values, defaultValue);
        dropdown.SetValueWithoutNotify(Mathf.Max(0, selectedIndex));
        dropdown.RefreshShownValue();
    }

    private void ChangeAmount(ProjectileData projectileData, int delta)
    {
        if (profileBeingEdited == null || projectileData == null || delta == 0)
            return;

        PayloadProfileEntry profileEntry = FindEntry(projectileData);
        PayloadProfileEntryUI entryUI = FindEntryUI(projectileData);
        if (profileEntry == null || entryUI == null)
            return;

        int updatedAmount = profileEntry.Amount + delta;
        if (updatedAmount <= 0)
        {
            profileBeingEdited.Entries.Remove(profileEntry);
            entries.Remove(entryUI);
            Destroy(entryUI.gameObject);
        }
        else
        {
            profileEntry.Amount = updatedAmount;
            entryUI.SetAmount(updatedAmount);
        }

        RefreshEntries();
    }

    private PayloadProfileEntry FindEntry(ProjectileData projectileData)
    {
        foreach (PayloadProfileEntry entry in profileBeingEdited.Entries)
        {
            if (entry != null && entry.ProjectileData == projectileData)
                return entry;
        }

        return null;
    }

    private PayloadProfileEntryUI FindEntryUI(ProjectileData projectileData)
    {
        foreach (PayloadProfileEntryUI entry in entries)
        {
            if (entry != null && entry.ProjectileData == projectileData)
                return entry;
        }

        return null;
    }

    private void RefreshEntries()
    {
        int total = GetTotalShots();
        if (payloadCapacityText != null)
            payloadCapacityText.SetText("Payload capacity : {0}/{1}", total, maximumPayloadSize);

        foreach (PayloadProfileEntryUI entry in entries)
        {
            if (entry != null)
                entry.Refresh(total, maximumPayloadSize);
        }

        if (addEntryButton != null)
            addEntryButton.interactable = total < maximumPayloadSize && HasAvailableProjectile();
    }

    private int GetTotalShots()
    {
        long total = 0;
        if (profileBeingEdited != null && profileBeingEdited.Entries != null)
        {
            foreach (PayloadProfileEntry entry in profileBeingEdited.Entries)
            {
                if (entry != null)
                    total += Mathf.Max(0, entry.Amount);
            }
        }

        return (int)Math.Min(int.MaxValue, total);
    }

    private bool HasAvailableProjectile()
    {
        foreach (ProjectileData projectile in gameManager.GetUnlockedProjectiles())
        {
            if (projectile != null
                && projectile.MaxCapacity > 0
                && FindEntry(projectile) == null)
                return true;
        }

        return false;
    }

    private void OpenEntryTypes()
    {
        if (GetTotalShots() >= maximumPayloadSize)
            return;

        if (PopulateEntryTypes() == 0)
        {
            Debug.LogWarning(
                "[PayloadProfileEditorUI] No other unlocked projectile can be added to this profile.",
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
                continue;

            PayloadEntryType entryType =
                Instantiate(entryTypePrefab, entryTypeContainer, false);
            entryType.Initialize(projectile, AddProjectile);
            createdCount++;
        }

        return createdCount;
    }

    private void AddProjectile(ProjectileData projectileData)
    {
        if (profileBeingEdited == null
            || projectileData == null
            || !gameManager.IsProjectileUnlocked(projectileData)
            || FindEntry(projectileData) != null
            || GetTotalShots() >= maximumPayloadSize)
        {
            Debug.LogWarning(
                "[PayloadProfileEditorUI] The selected projectile cannot be added to this profile.",
                this);
            return;
        }

        profileBeingEdited.Entries.Add(new PayloadProfileEntry(projectileData, 1));
        PayloadProfileEntryUI entryUI =
            Instantiate(payloadEntryPrefab, payloadEntryContainer, false);
        entryUI.Initialize(
            projectileData,
            1,
            delta => ChangeAmount(projectileData, delta));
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

    private void SetFavorite()
    {
        if (profileBeingEdited == null || profileBeingEdited.IsFavorite)
            return;

        profileBeingEdited.IsFavorite = true;
        setFavoriteButton.interactable = false;
    }

    private void SaveProfile()
    {
        if (!TryBuildProfile(out PayloadProfile profile))
            return;

        if (!gameManager.TrySavePayloadProfile(profile))
        {
            Debug.LogError("[PayloadProfileEditorUI] The profile could not be saved.", this);
            return;
        }

        profileBeingEdited = profile.Copy();
        setFavoriteButton.interactable = !profileBeingEdited.IsFavorite;
        savedCallback?.Invoke(profileBeingEdited.Copy());
    }

    private bool TryBuildProfile(out PayloadProfile profile)
    {
        profile = profileBeingEdited != null
            ? profileBeingEdited.Copy()
            : new PayloadProfile();

        string profileName = profileNameInput.text;
        if (string.IsNullOrWhiteSpace(profileName))
        {
            Debug.LogWarning("[PayloadProfileEditorUI] A profile name is required.", this);
            return false;
        }

        int totalShots = GetTotalShots();
        if (totalShots <= 0 || totalShots > maximumPayloadSize)
        {
            Debug.LogWarning(
                "[PayloadProfileEditorUI] The profile must contain at least one shot and fit within its capacity.",
                this);
            return false;
        }

        profile.ProfileName = profileName.Trim();
        if (string.IsNullOrWhiteSpace(profile.ProfileId))
            profile.ProfileId = Guid.NewGuid().ToString("N");
        profile.StructureFilter = ReadEnumDropdown(
            structureFilterDropdown,
            profile.StructureFilter);
        profile.CivilizationFilter = ReadEnumDropdown(
            civilizationFilterDropdown,
            profile.CivilizationFilter);
        profile.EnvironmentFilter = ReadEnumDropdown(
            environmentFilterDropdown,
            profile.EnvironmentFilter);
        profile.DifficultyFilter = ReadEnumDropdown(
            difficultyFilterDropdown,
            profile.DifficultyFilter);
        profile.Entries = new List<PayloadProfileEntry>();
        foreach (PayloadProfileEntryUI entryUI in entries)
        {
            if (entryUI != null && entryUI.ProjectileData != null && entryUI.Amount > 0)
                profile.Entries.Add(new PayloadProfileEntry(entryUI.ProjectileData, entryUI.Amount));
        }

        return true;
    }

    private static TEnum ReadEnumDropdown<TEnum>(
        TMP_Dropdown dropdown,
        TEnum currentValue)
        where TEnum : struct, Enum
    {
        if (dropdown == null)
            return currentValue;

        Array values = Enum.GetValues(typeof(TEnum));
        if (values.Length == 0)
            return currentValue;

        int selectedIndex = Mathf.Clamp(dropdown.value, 0, values.Length - 1);
        return (TEnum)values.GetValue(selectedIndex);
    }

    private void OpenFiltersPanel()
    {
        if (profileBeingEdited != null)
            ConfigureFilterDropdowns(profileBeingEdited);

        if (filtersPanel != null)
            filtersPanel.SetActive(true);
    }

    private void CloseFiltersPanel()
    {
        SaveFilterSelectionsToDraft();
        RefreshFilters();

        if (filtersPanel != null)
            filtersPanel.SetActive(false);
    }

    private void SaveFilterSelectionsToDraft()
    {
        if (profileBeingEdited == null)
            return;

        profileBeingEdited.StructureFilter = ReadEnumDropdown(
            structureFilterDropdown,
            profileBeingEdited.StructureFilter);
        profileBeingEdited.CivilizationFilter = ReadEnumDropdown(
            civilizationFilterDropdown,
            profileBeingEdited.CivilizationFilter);
        profileBeingEdited.EnvironmentFilter = ReadEnumDropdown(
            environmentFilterDropdown,
            profileBeingEdited.EnvironmentFilter);
        profileBeingEdited.DifficultyFilter = ReadEnumDropdown(
            difficultyFilterDropdown,
            profileBeingEdited.DifficultyFilter);
    }

    private void CloseEntryTypes()
    {
        if (entryTypePanel != null)
            entryTypePanel.SetActive(false);
    }

    private void CloseEditor()
    {
        CloseEntryTypes();
        CloseFiltersPanel();
        savedCallback = null;
        if (editorPanel != null && editorPanel.activeSelf)
            editorPanel.SetActive(false);
    }

    private static void ClearChildren(Transform container)
    {
        if (container == null)
            return;

        for (int i = container.childCount - 1; i >= 0; i--)
        {
            Transform child = container.GetChild(i);
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    private static void BindButton(Button button, UnityEngine.Events.UnityAction callback)
    {
        if (button != null)
            button.onClick.AddListener(callback);
    }

    private static void UnbindButton(Button button, UnityEngine.Events.UnityAction callback)
    {
        if (button != null)
            button.onClick.RemoveListener(callback);
    }
}
