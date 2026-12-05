using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PayloadProfileSlotUI : MonoBehaviour
{
    [SerializeField] private Button selectButton;
    [SerializeField] private TMP_Text profileNameText;
    [SerializeField] private TMP_Text profileDetailsText;
    [SerializeField] private TMP_Text matchingScoreText;
    [SerializeField] private GameObject selectedIndicator;

    private string profileId;
    private Action<string> onSelected;

    public void Initialize(
        PayloadProfile profile,
        int matchingFilterCount,
        bool isSelected,
        Action<string> selectedCallback)
    {
        if (profile == null || selectedCallback == null)
        {
            Debug.LogError(
                "[PayloadProfileSlotUI] A profile and selection callback are required.",
                this);
            return;
        }

        if (selectButton == null)
        {
            Debug.LogError(
                "[PayloadProfileSlotUI] Select button is not assigned.",
                this);
            return;
        }

        profileId = profile.ProfileId;
        onSelected = selectedCallback;
        if (profileNameText != null)
        {
            profileNameText.text = profile.IsFavorite
                ? $"{profile.ProfileName} (Favorite)"
                : profile.ProfileName;
        }

        if (profileDetailsText != null)
        {
            profileDetailsText.text =
                $"Structure: {profile.StructureFilter} | " +
                $"Civilization: {profile.CivilizationFilter} | " +
                $"Environment: {profile.EnvironmentFilter} | " +
                $"Difficulty: {profile.DifficultyFilter}";
        }

        if (matchingScoreText != null)
            matchingScoreText.SetText("{0}/4", matchingFilterCount);
        if (selectedIndicator != null)
            selectedIndicator.SetActive(isSelected);

        selectButton.onClick.RemoveListener(SelectProfile);
        selectButton.onClick.AddListener(SelectProfile);
        selectButton.interactable = !isSelected;
    }

    private void SelectProfile()
    {
        if (!string.IsNullOrWhiteSpace(profileId))
            onSelected?.Invoke(profileId);
    }

    private void OnDestroy()
    {
        if (selectButton != null)
            selectButton.onClick.RemoveListener(SelectProfile);
    }
}
