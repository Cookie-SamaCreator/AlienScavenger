using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MissionDetailsUI : MonoBehaviour
{
    [Header("Mission details")]
    [SerializeField] private TMP_Text missionNameText;
    [SerializeField] private TMP_Text missionDescriptionText;
    [SerializeField] private TMP_Text missionEnergyCostText;
    [SerializeField] private TMP_Text missionDifficultyText;
    [SerializeField] private Image missionIcon;
    [SerializeField] private Button launchButton;
    [SerializeField] private Button closeMissionDetailsButton;

    [Header("Payload Profiles")]
    [SerializeField] private Toggle usePlayerProfilesToggle;
    [SerializeField] private Transform profilesContainer;
    [SerializeField] private LoadoutProfileUI loadoutProfilePrefab;
    [SerializeField] private TemporaryPayloadProfileEditor temporaryPayloadProfileEditor;
    [SerializeField] private GameObject noPlayerProfilesMessage;

    private MissionParameters currentMission;
    private Action onClosed;
    private bool hasRequiredReferences;
    private Graphic payloadToggleBackground;

    private void Awake()
    {
        hasRequiredReferences =
            missionNameText != null
            && missionDescriptionText != null
            && missionEnergyCostText != null
            && missionDifficultyText != null
            && missionIcon != null
            && launchButton != null
            && closeMissionDetailsButton != null
            && usePlayerProfilesToggle != null
            && usePlayerProfilesToggle.targetGraphic != null
            && profilesContainer != null
            && loadoutProfilePrefab != null;

        if (!hasRequiredReferences)
        {
            Debug.LogError(
                "[MissionDetailsUI] Required UI references are not assigned.",
                this);
            return;
        }

        payloadToggleBackground = usePlayerProfilesToggle.targetGraphic;
        usePlayerProfilesToggle.transition = Selectable.Transition.None;
        if (noPlayerProfilesMessage != null)
            noPlayerProfilesMessage.SetActive(false);
    }

    private void OnEnable()
    {
        if (!hasRequiredReferences)
            return;

        launchButton.onClick.AddListener(LaunchCurrentMission);
        closeMissionDetailsButton.onClick.AddListener(CloseDetails);
        usePlayerProfilesToggle.onValueChanged.AddListener(
            OnPayloadProfilesToggleChanged);
    }

    private void OnDisable()
    {
        if (!hasRequiredReferences)
            return;

        launchButton.onClick.RemoveListener(LaunchCurrentMission);
        closeMissionDetailsButton.onClick.RemoveListener(CloseDetails);
        usePlayerProfilesToggle.onValueChanged.RemoveListener(
            OnPayloadProfilesToggleChanged);
    }

    public void Show(
        MissionParameters parameters,
        Action closedCallback = null)
    {
        if (!hasRequiredReferences)
            return;

        if (parameters == null)
        {
            Debug.LogError(
                "[MissionDetailsUI] Mission parameters are required.",
                this);
            return;
        }

        currentMission = parameters;
        onClosed = closedCallback;
        missionNameText.text = parameters.DisplayName;
        missionDescriptionText.text = parameters.Description;
        missionIcon.sprite = parameters.MissionIcon != null
            ? parameters.MissionIcon
            : DataManager.Instance.DefaultMissionIcon;
        missionEnergyCostText.SetText("{0}", parameters.EnergyCost);
        string difficulty = parameters.RandomizeDifficulty
            ? "Random"
            : parameters.Difficulty.ToString();
        missionDifficultyText.text = "Difficulty : " + difficulty;

        GameManager gameManager = GameManager.Instance;
        MissionManager missionManager = MissionManager.Instance;
        if (gameManager == null || missionManager == null)
        {
            Debug.LogError(
                "[MissionDetailsUI] GameManager and MissionManager are required to configure payload profiles.",
                this);
            return;
        }

        usePlayerProfilesToggle.SetIsOnWithoutNotify(
            gameManager.UsePayloadProfiles);
        UpdatePayloadToggleColor();
        RefreshLoadoutProfiles(true);

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
    }

    private void OnPayloadProfilesToggleChanged(bool enabled)
    {
        if (currentMission == null)
        {
            RefreshLoadoutProfiles(false);
            return;
        }

        GameManager gameManager = GameManager.Instance;
        MissionManager missionManager = MissionManager.Instance;
        if (gameManager == null || missionManager == null)
        {
            Debug.LogError(
                "[MissionDetailsUI] GameManager and MissionManager are required to change payload profile mode.",
                this);
            usePlayerProfilesToggle.SetIsOnWithoutNotify(
                gameManager != null && gameManager.UsePayloadProfiles);
            UpdatePayloadToggleColor();
            RefreshLoadoutProfiles(false);
            return;
        }

        bool previousMode = gameManager.UsePayloadProfiles;
        if (!gameManager.TrySetUsePayloadProfiles(enabled))
        {
            usePlayerProfilesToggle.SetIsOnWithoutNotify(previousMode);
            UpdatePayloadToggleColor();
            RefreshLoadoutProfiles(false);
            return;
        }

        if (!missionManager.SelectMission(currentMission, out string error))
        {
            if (!gameManager.TrySetUsePayloadProfiles(previousMode))
            {
                Debug.LogError(
                    "[MissionDetailsUI] Failed to roll back payload profile mode after mission selection failed.",
                    this);
            }

            usePlayerProfilesToggle.SetIsOnWithoutNotify(
                gameManager.UsePayloadProfiles);
            UpdatePayloadToggleColor();
            RefreshLoadoutProfiles(false);
            Debug.LogError(
                "[MissionDetailsUI] Could not update the mission payload: " + error,
                this);
            return;
        }

        UpdatePayloadToggleColor();
        RefreshLoadoutProfiles(enabled);
    }

    private void RefreshLoadoutProfiles(bool selectFirstProfile)
    {
        ClearLoadoutProfiles();
        bool usePlayerProfiles = usePlayerProfilesToggle.isOn;
        profilesContainer.gameObject.SetActive(usePlayerProfiles);
        if (noPlayerProfilesMessage != null)
            noPlayerProfilesMessage.SetActive(false);
        UpdatePayloadToggleColor();
        if (currentMission == null)
        {
            if (temporaryPayloadProfileEditor != null)
                temporaryPayloadProfileEditor.Hide();
            return;
        }

        MissionManager missionManager = MissionManager.Instance;
        if (missionManager == null)
        {
            Debug.LogError(
                "[MissionDetailsUI] MissionManager is unavailable while displaying payload profiles.",
                this);
            return;
        }

        if (!usePlayerProfiles)
        {
            if (temporaryPayloadProfileEditor == null)
            {
                Debug.LogWarning(
                    "[MissionDetailsUI] Temporary payload editing is unavailable because its editor is not assigned.",
                    this);
                return;
            }

            temporaryPayloadProfileEditor.Show(
                currentMission,
                missionManager.SelectedPayloadProfile);
            return;
        }

        if (temporaryPayloadProfileEditor != null)
            temporaryPayloadProfileEditor.Hide();

        PayloadProfile[] profiles =
            missionManager.GetProfilesForMission(currentMission);
        if (profiles.Length == 0)
        {
            if (noPlayerProfilesMessage != null)
                noPlayerProfilesMessage.SetActive(true);
            Debug.LogWarning(
                "[MissionDetailsUI] Payload profile mode is enabled, but no profiles are available.",
                this);
            return;
        }

        string selectedProfileId =
            missionManager.SelectedPayloadProfile?.ProfileId;
        if ((selectFirstProfile
                && !StringComparer.Ordinal.Equals(
                    profiles[0].ProfileId,
                    selectedProfileId))
            || !ContainsProfile(profiles, selectedProfileId))
        {
            if (!missionManager.SelectPayloadProfile(
                    profiles[0].ProfileId,
                    out string error))
            {
                Debug.LogError(
                    "[MissionDetailsUI] Could not select the first payload profile: " +
                    error,
                    this);
                return;
            }
        }

        selectedProfileId = missionManager.SelectedPayloadProfile?.ProfileId;
        foreach (PayloadProfile profile in profiles)
        {
            LoadoutProfileUI profileUI = Instantiate(
                loadoutProfilePrefab,
                profilesContainer,
                false);
            bool isSelected = StringComparer.Ordinal.Equals(
                profile.ProfileId,
                selectedProfileId);
            profileUI.Initialize(
                profile,
                isSelected,
                SelectLoadoutProfile);
        }
    }

    private void SelectLoadoutProfile(string profileId)
    {
        MissionManager missionManager = MissionManager.Instance;
        if (missionManager == null)
        {
            Debug.LogError(
                "[MissionDetailsUI] MissionManager is unavailable while selecting a payload profile.",
                this);
            return;
        }

        if (!missionManager.SelectPayloadProfile(profileId, out string error))
        {
            Debug.LogError(
                "[MissionDetailsUI] Could not select payload profile: " + error,
                this);
            return;
        }

        RefreshLoadoutProfiles(false);
    }

    private static bool ContainsProfile(
        PayloadProfile[] profiles,
        string profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
            return false;

        foreach (PayloadProfile profile in profiles)
        {
            if (profile != null
                && StringComparer.Ordinal.Equals(
                    profile.ProfileId,
                    profileId))
            {
                return true;
            }
        }

        return false;
    }

    private void ClearLoadoutProfiles()
    {
        for (int i = profilesContainer.childCount - 1; i >= 0; i--)
        {
            GameObject child = profilesContainer.GetChild(i).gameObject;
            if (child == noPlayerProfilesMessage)
            {
                child.SetActive(false);
                continue;
            }

            child.SetActive(false);
            Destroy(child);
        }
    }

    private void UpdatePayloadToggleColor()
    {
        payloadToggleBackground.color = usePlayerProfilesToggle.isOn
            ? Color.green
            : Color.red;
    }

    private void LaunchCurrentMission()
    {
        if (!hasRequiredReferences)
            return;

        if (currentMission == null)
        {
            Debug.LogError("[MissionDetailsUI] No mission selected.");
            return;
        }

        EnergyManager energyManager = EnergyManager.Instance;
        MissionManager missionManager = MissionManager.Instance;
        GameManager gameManager = GameManager.Instance;
        if (energyManager == null || missionManager == null || gameManager == null)
        {
            Debug.LogError(
                "[MissionDetailsUI] Required gameplay managers are unavailable.",
                this);
            return;
        }

        if (!energyManager.CanAfford(currentMission.EnergyCost))
        {
            Debug.LogWarning(
                "[MissionDetailsUI] Not enough energy to launch this mission.",
                this);
            return;
        }

        if (missionManager.SelectedMissionParameters != currentMission)
        {
            Debug.LogError("[MissionDetailsUI] The selected mission is no longer available.");
            return;
        }

        if (!missionManager.TryValidateSelectedPayload(out string error))
        {
            Debug.LogError(error);
            return;
        }

        PayloadProfile selectedProfile =
            missionManager.SelectedPayloadProfile;
        if (!gameManager.TryPlayMission(currentMission, selectedProfile))
        {
            Debug.LogError("[MissionDetailsUI] Mission launch failed. Check the mission requirements.");
        }
    }

    private void CloseDetails()
    {
        currentMission = null;
        temporaryPayloadProfileEditor?.Hide();
        gameObject.SetActive(false);
        Action closedCallback = onClosed;
        onClosed = null;
        closedCallback?.Invoke();
    }
}
