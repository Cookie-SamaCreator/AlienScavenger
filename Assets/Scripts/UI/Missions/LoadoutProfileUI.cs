using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LoadoutProfileUI : MonoBehaviour
{
    [SerializeField] private TMP_Text profileNameText;
    [SerializeField] private GameObject favoriteIcon;
    [SerializeField] private Transform payloadEntryContainer;
    [SerializeField] private PayloadProfileEntryUI payloadProfileEntryUIPrefab;
    [SerializeField] private TMP_Text isSelectedText;
    [SerializeField] private Button selectProfileButton;

    private PayloadProfile currentProfile;
    private Action<string> selectProfileCallback;

    public void Initialize(
        PayloadProfile profile,
        bool isSelected,
        Action<string> onSelectProfile)
    {
        if (profile == null
            || string.IsNullOrWhiteSpace(profile.ProfileId)
            || onSelectProfile == null
            || profileNameText == null
            || favoriteIcon == null
            || payloadEntryContainer == null
            || payloadProfileEntryUIPrefab == null
            || isSelectedText == null
            || selectProfileButton == null)
        {
            Debug.LogError(
                "[LoadoutProfileUI] The profile, callback, and UI references are required.",
                this);
            return;
        }

        currentProfile = profile.Copy();
        selectProfileCallback = onSelectProfile;
        profileNameText.text = currentProfile.ProfileName;
        favoriteIcon.SetActive(currentProfile.IsFavorite);
        isSelectedText.text = isSelected ? "Selected" : string.Empty;
        selectProfileButton.interactable = !isSelected;

        ClearPayloadEntries();
        if (currentProfile.Entries != null)
        {
            foreach (PayloadProfileEntry entry in currentProfile.Entries)
            {
                if (entry == null
                    || entry.ProjectileData == null
                    || entry.Amount <= 0)
                {
                    Debug.LogWarning(
                        $"[LoadoutProfileUI] Profile '{currentProfile.ProfileName}' contains an invalid payload entry.",
                        this);
                    continue;
                }

                PayloadProfileEntryUI entryUI = Instantiate(
                    payloadProfileEntryUIPrefab,
                    payloadEntryContainer,
                    false);
                entryUI.Initialize(
                    entry.ProjectileData,
                    entry.Amount,
                    null,
                    true);
            }
        }

        selectProfileButton.onClick.RemoveListener(SelectProfile);
        selectProfileButton.onClick.AddListener(SelectProfile);
    }

    private void SelectProfile()
    {
        if (currentProfile != null)
            selectProfileCallback?.Invoke(currentProfile.ProfileId);
    }

    private void ClearPayloadEntries()
    {
        for (int i = payloadEntryContainer.childCount - 1; i >= 0; i--)
        {
            GameObject child = payloadEntryContainer.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    private void OnDestroy()
    {
        if (selectProfileButton != null)
            selectProfileButton.onClick.RemoveListener(SelectProfile);
    }
}
