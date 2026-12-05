using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class PayloadProfileUIController : MonoBehaviour
{
    [Header("Profile panel")]
    [SerializeField] private GameObject payloadProfilePanel;
    [SerializeField] private Button openPanelButton;
    [SerializeField] private Button closePanelButton;
    [SerializeField] private Button createProfileButton;
    [SerializeField] private Transform profileContainer;
    [SerializeField] private PayloadProfileCardUI profileCardPrefab;
    [SerializeField] private PayloadProfileEditorUI profileEditor;

    private GameManager gameManager;

    private void OnEnable()
    {
        BindButton(openPanelButton, OpenPanel);
        BindButton(closePanelButton, ClosePanel);
        BindButton(createProfileButton, CreateProfile);
    }

    private void OnDisable()
    {
        UnbindButton(openPanelButton, OpenPanel);
        UnbindButton(closePanelButton, ClosePanel);
        UnbindButton(createProfileButton, CreateProfile);
    }

    private void Start()
    {
        gameManager = GameManager.Instance;
    }

    public void OpenPanel()
    {
        if (payloadProfilePanel != null)
            payloadProfilePanel.SetActive(true);

        RefreshProfiles();
    }

    public void ClosePanel()
    {
        if (payloadProfilePanel != null)
            payloadProfilePanel.SetActive(false);
    }

    public void CreateProfile()
    {
        if (profileEditor == null)
        {
            Debug.LogError("[PayloadProfileUIController] Profile editor is not assigned.", this);
            return;
        }
        ProjectileData[] unlockedProjectiles = gameManager.GetUnlockedProjectiles();
        ProjectileData starterProjectile = unlockedProjectiles.FirstOrDefault(
            projectile => projectile != null && projectile.MaxCapacity > 0);
        if (starterProjectile == null)
        {
            Debug.LogError(
                "[PayloadProfileUIController] Cannot create a profile because no valid projectile is unlocked.",
                this);
            return;
        }

        PayloadProfile profile = new()
        {
            ProfileName = GetNextProfileName(),
            Entries = new System.Collections.Generic.List<PayloadProfileEntry>
            {
                new(starterProjectile, 1)
            }
        };

        if (!profileEditor.Open(profile, OnProfileSaved))
        {
            Debug.LogError("[PayloadProfileUIController] The profile editor could not be opened.", this);
        }
    }

    public void RefreshProfiles()
    {
        if (profileContainer == null || profileCardPrefab == null)
        {
            Debug.LogError(
                "[PayloadProfileUIController] Profile list container and card prefab must be assigned.",
                this);
            return;
        }

        ClearChildren(profileContainer);
        PayloadProfile[] profiles = gameManager.GetPayloadProfiles()
            .Where(profile => profile != null)
            .OrderByDescending(profile => profile.IsFavorite)
            .ThenBy(profile => profile.ProfileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (PayloadProfile profile in profiles)
        {
            PayloadProfileCardUI card =
                Instantiate(profileCardPrefab, profileContainer, false);
            card.Initialize(
                profile,
                SetFavorite,
                EditProfile,
                DeleteProfile);
        }
    }

    private void SetFavorite(string profileId)
    {
        PayloadProfile profile = FindProfile(profileId);
        if (profile == null)
        {
            Debug.LogWarning("[PayloadProfileUIController] The profile to favorite could not be found.", this);
            return;
        }

        profile.IsFavorite = true;
        if (!gameManager.TrySavePayloadProfile(profile))
        {
            Debug.LogError("[PayloadProfileUIController] The profile could not be saved as favorite.", this);
            return;
        }

        MissionManager missionManager = MissionManager.Instance;
        if (gameManager.UsePayloadProfiles
            && missionManager != null
            && missionManager.SelectedMissionParameters != null
            && !missionManager.SelectPayloadProfile(profile.ProfileId, out string error))
        {
            Debug.LogWarning(
                "[PayloadProfileUIController] The favorite was saved but could not be selected for the current mission: " +
                error,
                this);
        }

        RefreshProfiles();
    }

    private void EditProfile(string profileId)
    {
        PayloadProfile profile = FindProfile(profileId);
        if (profile == null)
        {
            Debug.LogWarning("[PayloadProfileUIController] The profile to edit could not be found.", this);
            return;
        }

        if (profileEditor == null || !profileEditor.Open(profile, OnProfileSaved))
            Debug.LogError("[PayloadProfileUIController] The profile editor could not be opened.", this);
    }

    private void DeleteProfile(string profileId)
    {
        if (!gameManager.TryDeletePayloadProfile(profileId))
        {
            Debug.LogWarning("[PayloadProfileUIController] The profile could not be deleted.", this);
            return;
        }

        RefreshProfiles();
    }

    private void OnProfileSaved(PayloadProfile profile)
    {
        RefreshProfiles();
    }

    private PayloadProfile FindProfile(string profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
            return null;

        return gameManager.GetPayloadProfiles().FirstOrDefault(
            profile => StringComparer.Ordinal.Equals(profile.ProfileId, profileId));
    }

    private string GetNextProfileName()
    {
        const string prefix = "Profile ";
        int nextNumber = 1;
        foreach (PayloadProfile profile in gameManager.GetPayloadProfiles())
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.ProfileName))
                continue;

            string name = profile.ProfileName.Trim();
            if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(name.Substring(prefix.Length), out int number))
            {
                nextNumber = Math.Max(nextNumber, number + 1);
            }
        }

        return prefix + nextNumber;
    }

    private static void ClearChildren(Transform container)
    {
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
