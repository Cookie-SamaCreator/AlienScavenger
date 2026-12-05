using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public sealed class MissionSelectionUIController : MonoBehaviour
{
    [Header("Mission selection")]
    [SerializeField] private GameObject missionPanel;
    [SerializeField] private GameObject missionSelectionContentPanel;
    [SerializeField] private Transform difficultyCategoryButtonContainer;
    [SerializeField] private Button difficultyCategoryButtonPrefab;
    [SerializeField] private Transform missionCardContainer;
    [SerializeField] private MissionCardUI missionCardPrefab;
    [SerializeField] private Button openMissionPanelButton;
    [SerializeField] private Button closeMissionPanelButton;

    [Header("Mission details")]
    [SerializeField] private GameObject missionDetailsPanel;
    [SerializeField] private MissionDetailsUI missionDetailsUI;

    private enum DifficultyFilterKind
    {
        All,
        Specific,
        Random
    }

    private sealed class DifficultyCategoryButton
    {
        public DifficultyFilterKind FilterKind;
        public Difficulty Difficulty;
        public Button Button;
    }

    private readonly List<MissionCardUI> missionCards = new();
    private readonly List<DifficultyCategoryButton> difficultyCategoryButtons = new();
    private DataManager dataManager;
    private EnergyManager energyManager;
    private MissionManager missionManager;
    private MissionParameters selectedMission;
    private DifficultyFilterKind difficultyFilterKind =
        DifficultyFilterKind.All;
    private Difficulty selectedDifficulty;
    private int lastAvailableEnergy = int.MinValue;
    private bool isInitialized;
    private bool difficultyCategoryButtonsBuilt;

    private void OnEnable()
    {
        if (openMissionPanelButton != null)
            openMissionPanelButton.onClick.AddListener(OpenMissionSelection);
        if (closeMissionPanelButton != null)
            closeMissionPanelButton.onClick.AddListener(CloseMissionSelection);
    }

    private void Start()
    {
        if (!InitializeDependencies())
            return;
    }

    private void OnDisable()
    {
        if (openMissionPanelButton != null)
            openMissionPanelButton.onClick.RemoveListener(OpenMissionSelection);
        if (closeMissionPanelButton != null)
            closeMissionPanelButton.onClick.RemoveListener(CloseMissionSelection);
    }

    private void Update()
    {
        if (!isInitialized
            || (missionPanel != null && !missionPanel.activeInHierarchy)
            || (missionSelectionContentPanel != null
                && !missionSelectionContentPanel.activeInHierarchy))
        {
            return;
        }

        RefreshMissionAvailability();
    }

    public void OpenMissionSelection()
    {
        if (!isInitialized && !InitializeDependencies())
            return;

        BuildDifficultyCategoryButtons();
        if (missionPanel != null)
            missionPanel.SetActive(true);
        if (missionSelectionContentPanel != null)
            missionSelectionContentPanel.SetActive(true);
        if (missionDetailsPanel != null)
            missionDetailsPanel.SetActive(false);

        RefreshMissionCards();
        RefreshMissionAvailability(true);
    }

    public void CloseMissionSelection()
    {
        selectedMission = null;
        missionManager?.ClearMissionSelection();
        if (missionDetailsPanel != null)
            missionDetailsPanel.SetActive(false);
        if (missionSelectionContentPanel != null)
            missionSelectionContentPanel.SetActive(false);
        if (missionPanel != null)
            missionPanel.SetActive(false);
    }

    public void SelectMission(MissionParameters parameters)
    {
        if (!isInitialized && !InitializeDependencies())
            return;

        if (parameters == null)
        {
            Debug.LogError(
                "[MissionSelectionUIController] Cannot select a null mission.",
                this);
            return;
        }

        if (!energyManager.CanAfford(parameters.EnergyCost))
        {
            Debug.LogWarning(
                "[MissionSelectionUIController] The selected mission cannot be afforded.",
                this);
            return;
        }

        if (!missionManager.SelectMission(parameters, out string error))
        {
            Debug.LogError(
                "[MissionSelectionUIController] Mission selection failed: " +
                error,
                this);
            return;
        }

        selectedMission = parameters;
        if (missionSelectionContentPanel != null)
            missionSelectionContentPanel.SetActive(false);
        if (missionDetailsPanel != null)
            missionDetailsPanel.SetActive(true);

        if (missionDetailsUI == null)
        {
            Debug.LogError(
                "[MissionSelectionUIController] MissionDetailsUI is not assigned.",
                this);
            return;
        }

        missionDetailsUI.Show(parameters, OnMissionDetailsClosed);
    }

    private bool InitializeDependencies()
    {
        dataManager = DataManager.Instance;
        energyManager = EnergyManager.Instance;
        missionManager = MissionManager.Instance;

        if (dataManager == null
            || GameManager.Instance == null
            || energyManager == null
            || missionManager == null)
        {
            Debug.LogError(
                "[MissionSelectionUIController] DataManager, GameManager, EnergyManager, and MissionManager are required.",
                this);
            return false;
        }

        if (!GameManager.Instance.InitializeGame())
            return false;

        dataManager.LoadMissionParameters();
        isInitialized = true;
        return true;
    }

    private void RefreshMissionCards()
    {
        if (missionCardContainer == null || missionCardPrefab == null)
        {
            Debug.LogError(
                "[MissionSelectionUIController] Mission card container and prefab must be assigned.",
                this);
            return;
        }

        ClearChildren(missionCardContainer);
        missionCards.Clear();
        int availableEnergy = energyManager.GetAvailableEnergy();
        MissionParameters[] missions = dataManager.LoadMissionParameters();
        if (difficultyFilterKind == DifficultyFilterKind.All)
            Array.Sort(missions, CompareMissionDifficulty);

        foreach (MissionParameters parameters in missions)
        {
            if (parameters == null || !MatchesDifficultyFilter(parameters))
                continue;

            MissionCardUI card =
                Instantiate(missionCardPrefab, missionCardContainer, false);
            card.Initialize(parameters, availableEnergy, SelectMission);
            missionCards.Add(card);
        }

        lastAvailableEnergy = availableEnergy;
    }

    private void BuildDifficultyCategoryButtons()
    {
        if (difficultyCategoryButtonsBuilt)
            return;

        if (difficultyCategoryButtonContainer == null
            || difficultyCategoryButtonPrefab == null)
        {
            Debug.LogError(
                "[MissionSelectionUIController] Difficulty category button container and prefab must be assigned.",
                this);
            return;
        }

        ClearChildren(difficultyCategoryButtonContainer);
        difficultyCategoryButtons.Clear();
        AddDifficultyCategoryButton(
            "All",
            DifficultyFilterKind.All,
            default,
            SelectAllDifficulties);
        foreach (Difficulty difficulty
                 in Enum.GetValues(typeof(Difficulty)))
        {
            Difficulty capturedDifficulty = difficulty;
            AddDifficultyCategoryButton(
                difficulty.ToString(),
                DifficultyFilterKind.Specific,
                capturedDifficulty,
                () => SelectDifficulty(capturedDifficulty));
        }

        AddDifficultyCategoryButton(
            "Random",
            DifficultyFilterKind.Random,
            default,
            SelectRandomDifficulty);
        difficultyCategoryButtonsBuilt = true;
        RefreshDifficultyCategoryButtons();
    }

    private void AddDifficultyCategoryButton(
        string label,
        DifficultyFilterKind filterKind,
        Difficulty difficulty,
        Action onSelected)
    {
        Button button = Instantiate(
            difficultyCategoryButtonPrefab,
            difficultyCategoryButtonContainer,
            false);
        TMP_Text buttonLabel = button.GetComponentInChildren<TMP_Text>(true);
        if (buttonLabel == null)
        {
            Debug.LogError(
                $"[MissionSelectionUIController] Difficulty category button '{button.name}' has no TMP label.",
                button);
            Destroy(button.gameObject);
            return;
        }

        buttonLabel.text = label;
        button.onClick.AddListener(() => onSelected());
        difficultyCategoryButtons.Add(new DifficultyCategoryButton
        {
            FilterKind = filterKind,
            Difficulty = difficulty,
            Button = button
        });
    }

    private void SelectAllDifficulties()
    {
        SetDifficultyFilter(DifficultyFilterKind.All, default);
    }

    private void SelectRandomDifficulty()
    {
        SetDifficultyFilter(DifficultyFilterKind.Random, default);
    }

    private void SelectDifficulty(Difficulty difficulty)
    {
        SetDifficultyFilter(DifficultyFilterKind.Specific, difficulty);
    }

    private void SetDifficultyFilter(
        DifficultyFilterKind filterKind,
        Difficulty difficulty)
    {
        difficultyFilterKind = filterKind;
        selectedDifficulty = difficulty;
        RefreshDifficultyCategoryButtons();

        if (selectedMission != null
            && !MatchesDifficultyFilter(selectedMission))
        {
            selectedMission = null;
            missionManager.ClearMissionSelection();
            if (missionDetailsPanel != null)
                missionDetailsPanel.SetActive(false);
            if (missionSelectionContentPanel != null)
                missionSelectionContentPanel.SetActive(true);
        }

        RefreshMissionCards();
    }

    private bool MatchesDifficultyFilter(MissionParameters parameters)
    {
        if (difficultyFilterKind == DifficultyFilterKind.All)
            return true;
        if (difficultyFilterKind == DifficultyFilterKind.Random)
            return parameters.RandomizeDifficulty;

        return !parameters.RandomizeDifficulty
            && parameters.Difficulty == selectedDifficulty;
    }

    private static int CompareMissionDifficulty(
        MissionParameters left,
        MissionParameters right)
    {
        int leftDifficulty = left.RandomizeDifficulty
            ? int.MaxValue
            : (int)left.Difficulty;
        int rightDifficulty = right.RandomizeDifficulty
            ? int.MaxValue
            : (int)right.Difficulty;
        int difficultyComparison = leftDifficulty.CompareTo(rightDifficulty);
        if (difficultyComparison != 0)
            return difficultyComparison;

        return StringComparer.OrdinalIgnoreCase.Compare(
            left.DisplayName,
            right.DisplayName);
    }

    private void RefreshMissionAvailability(bool force = false)
    {
        if (energyManager == null)
            return;

        int availableEnergy = energyManager.GetAvailableEnergy();
        if (!force && availableEnergy == lastAvailableEnergy)
            return;

        lastAvailableEnergy = availableEnergy;
        foreach (MissionCardUI card in missionCards)
            card.RefreshAvailability(availableEnergy);
    }

    private void OnMissionDetailsClosed()
    {
        selectedMission = null;
        missionManager?.ClearMissionSelection();
        if (missionDetailsPanel != null)
            missionDetailsPanel.SetActive(false);
        if (missionSelectionContentPanel != null)
            missionSelectionContentPanel.SetActive(true);

        RefreshMissionCards();
        RefreshMissionAvailability(true);
    }

    private void RefreshDifficultyCategoryButtons()
    {
        foreach (DifficultyCategoryButton category in difficultyCategoryButtons)
        {
            if (category.Button == null)
                continue;

            bool isSelected = category.FilterKind == difficultyFilterKind
                && (category.FilterKind != DifficultyFilterKind.Specific
                    || category.Difficulty == selectedDifficulty);
            category.Button.interactable = !isSelected;
        }
    }

    private static void ClearChildren(Transform container)
    {
        for (int i = container.childCount - 1; i >= 0; i--)
        {
            container.GetChild(i).gameObject.SetActive(false);
            Destroy(container.GetChild(i).gameObject);
        }
    }
}
