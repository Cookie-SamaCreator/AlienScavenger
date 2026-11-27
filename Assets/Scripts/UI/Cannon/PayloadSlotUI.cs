using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Cannon;

/// <summary>Displays one projectile type's ammunition and handles its selection button.</summary>
public class PayloadSlotUI : MonoBehaviour
{
    [SerializeField] private Image projectileImage;
    [SerializeField] private TMP_Text projectileCountText;
    [SerializeField] private Button selectButton;

    private PayloadEntry currentPayload;
    private Color buttonGraphicColor;
    private Color selectedButtonColor;

    public PayloadEntry Payload => currentPayload;

    private void OnEnable()
    {
        if (selectButton != null)
        {
            selectButton.onClick.AddListener(OnSelectButtonClicked);
        }
    }

    private void OnDisable()
    {
        if (selectButton != null)
        {
            selectButton.onClick.RemoveListener(OnSelectButtonClicked);
        }
    }

    /// <summary>Assigns the payload represented by this slot.</summary>
    public void Initialize(PayloadEntry payload)
    {
        currentPayload = payload;

        if (selectButton != null)
        {
            Graphic targetGraphic = selectButton.targetGraphic;
            if (targetGraphic != null)
            {
                buttonGraphicColor = targetGraphic.color;
                selectedButtonColor = Color.Lerp(buttonGraphicColor, Color.cyan, 0.2f);
            }
        }

        UpdateUI(false);
    }

    /// <summary>Refreshes the slot's count, availability, and selected appearance.</summary>
    public void Refresh(bool isSelected)
    {
        UpdateUI(isSelected);
    }

    private void UpdateUI(bool isSelected)
    {
        ProjectileData projectileData = currentPayload?.ProjectileData;
        bool hasAmmo = currentPayload != null
            && currentPayload.Amount > 0
            && projectileData != null;

        if (projectileImage != null)
        {
            projectileImage.sprite = projectileData != null ? projectileData.ProjectileIcon : null;
            projectileImage.color = hasAmmo ? Color.white : Color.gray;
        }

        if (projectileCountText != null)
        {
            projectileCountText.SetText("{0}", currentPayload != null ? currentPayload.Amount : 0);
        }

        if (selectButton != null)
        {
            selectButton.interactable = hasAmmo;
            if (selectButton.targetGraphic != null)
            {
                selectButton.targetGraphic.color = hasAmmo
                    ? isSelected ? selectedButtonColor : buttonGraphicColor
                    : Color.gray;
            }
        }
    }

    private void OnSelectButtonClicked()
    {
        if (currentPayload != null && currentPayload.Amount > 0)
        {
            Cannon cannon = Cannon.Instance;
            if (cannon != null)
            {
                cannon.SelectPayload(currentPayload);
            }
        }
    }
    
}