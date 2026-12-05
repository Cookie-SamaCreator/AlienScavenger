using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PayloadProfileCardUI : MonoBehaviour
{
    [SerializeField] private TMP_Text profileNameText;
    [SerializeField] private Button editButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Button favoriteButton;
    [SerializeField] private Transform profileEntryContainer;
    [SerializeField] private PayloadProfileEntryUI profileEntryPrefab;

    private string profileId;
    private Action<string> favoriteCallback;
    private Action<string> editCallback;
    private Action<string> deleteCallback;

    public void Initialize(
        PayloadProfile profile,
        Action<string> onFavorite,
        Action<string> onEdit,
        Action<string> onDelete)
    {
        if (profile == null || onFavorite == null || onEdit == null || onDelete == null)
        {
            Debug.LogError(
                "[PayloadProfileCardUI] A profile and all action callbacks are required.",
                this);
            return;
        }

        if (editButton == null || deleteButton == null || favoriteButton == null)
        {
            Debug.LogError(
                "[PayloadProfileCardUI] Favorite, edit, and delete buttons must be assigned.",
                this);
            return;
        }

        profileId = profile.ProfileId;
        favoriteCallback = onFavorite;
        editCallback = onEdit;
        deleteCallback = onDelete;

        if (profileNameText != null)
        {
            profileNameText.text = profile.IsFavorite
                ? $"{profile.ProfileName} (Favorite)"
                : profile.ProfileName;
        }

        favoriteButton.interactable = !profile.IsFavorite;
        BindButton(favoriteButton, SetFavorite);
        BindButton(editButton, EditProfile);
        BindButton(deleteButton, DeleteProfile);
        PopulateEntries(profile);
    }

    private void PopulateEntries(PayloadProfile profile)
    {
        if (profileEntryContainer == null || profileEntryPrefab == null)
        {
            Debug.LogError(
                "[PayloadProfileCardUI] Profile entry container and prefab must be assigned.",
                this);
            return;
        }

        ClearChildren(profileEntryContainer);
        if (profile.Entries == null)
            return;

        foreach (PayloadProfileEntry entry in profile.Entries)
        {
            if (entry == null || entry.ProjectileData == null || entry.Amount <= 0)
                continue;

            PayloadProfileEntryUI entryUI =
                Instantiate(profileEntryPrefab, profileEntryContainer, false);
            entryUI.Initialize(entry.ProjectileData, entry.Amount, _ => { }, true);
        }
    }

    private void SetFavorite()
    {
        if (!string.IsNullOrWhiteSpace(profileId))
            favoriteCallback?.Invoke(profileId);
    }

    private void EditProfile()
    {
        if (!string.IsNullOrWhiteSpace(profileId))
            editCallback?.Invoke(profileId);
    }

    private void DeleteProfile()
    {
        if (!string.IsNullOrWhiteSpace(profileId))
            deleteCallback?.Invoke(profileId);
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
        button.onClick.RemoveListener(callback);
        button.onClick.AddListener(callback);
    }

    private void OnDestroy()
    {
        if (favoriteButton != null)
            favoriteButton.onClick.RemoveListener(SetFavorite);
        if (editButton != null)
            editButton.onClick.RemoveListener(EditProfile);
        if (deleteButton != null)
            deleteButton.onClick.RemoveListener(DeleteProfile);
    }
}
