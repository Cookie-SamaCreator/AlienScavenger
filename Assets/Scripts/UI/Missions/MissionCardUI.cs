using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MissionCardUI : MonoBehaviour
{
    [SerializeField] private TMP_Text missionNameText;
    [SerializeField] private TMP_Text energyCostText;
    [SerializeField] private Image missionIconImage;
    [SerializeField] private Button selectButton;

    [SerializeField] private CanvasGroup canvasGroup;

    private MissionParameters missionParameters;
    private Action<MissionParameters> onSelected;

    public void Initialize(
        MissionParameters parameters,
        int availableEnergy,
        Action<MissionParameters> selectedCallback)
    {
        if (parameters == null || selectedCallback == null)
        {
            Debug.LogError(
                "[MissionCardUI] Mission parameters and a selection callback are required.",
                this);
            return;
        }

        if (selectButton == null)
        {
            Debug.LogError("[MissionCardUI] Select button is not assigned.", this);
            return;
        }

        missionParameters = parameters;
        onSelected = selectedCallback;
        if (missionNameText != null)
            missionNameText.text = parameters.DisplayName;
        if (energyCostText != null)
            energyCostText.SetText("{0}", parameters.EnergyCost);

        selectButton.onClick.RemoveListener(SelectMission);
        selectButton.onClick.AddListener(SelectMission);
        if (missionIconImage != null)
        {
            Sprite icon = parameters.MissionIcon;
            if (icon == null && DataManager.Instance != null)
                icon = DataManager.Instance.DefaultMissionIcon;

            missionIconImage.sprite = icon;
            missionIconImage.enabled = icon != null;
        }

        RefreshAvailability(availableEnergy);
    }

    public void RefreshAvailability(int availableEnergy)
    {
        if (missionParameters == null || selectButton == null)
            return;

        bool canAfford = missionParameters.EnergyCost <= availableEnergy;
        selectButton.interactable = canAfford;
        if (energyCostText != null)
            energyCostText.color = canAfford ? Color.green : Color.red;
        if (canvasGroup != null)
            canvasGroup.alpha = canAfford ? 1f : 0.45f;
    }

    private void SelectMission()
    {
        if (missionParameters != null)
            onSelected?.Invoke(missionParameters);
    }

    private void OnDestroy()
    {
        if (selectButton != null)
            selectButton.onClick.RemoveListener(SelectMission);
    }
}
