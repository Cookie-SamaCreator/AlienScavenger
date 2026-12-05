using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays one active mission projectile and requests its selection from MissionManager.</summary>
public class PayloadSlotUI : MonoBehaviour
{
    [SerializeField] private Image projectileImage;
    [SerializeField] private TMP_Text projectileCountText;
    [SerializeField] private Button selectButton;

    private ProjectileData currentProjectile;
    private Color buttonGraphicColor;
    private Color selectedButtonColor;

    private void OnEnable()
    {
        if (selectButton != null)
            selectButton.onClick.AddListener(OnSelectButtonClicked);
    }

    private void OnDisable()
    {
        if (selectButton != null)
            selectButton.onClick.RemoveListener(OnSelectButtonClicked);
    }

    public void Initialize(MissionPayloadItem payload)
    {
        currentProjectile = payload.ProjectileData;

        if (selectButton != null)
        {
            Graphic targetGraphic = selectButton.targetGraphic;
            if (targetGraphic != null)
            {
                buttonGraphicColor = targetGraphic.color;
                selectedButtonColor = Color.Lerp(buttonGraphicColor, Color.cyan, 0.2f);
            }
        }

        UpdateUI(payload);
    }

    public void Refresh(MissionPayloadItem payload)
    {
        currentProjectile = payload.ProjectileData;
        UpdateUI(payload);
    }

    private void UpdateUI(MissionPayloadItem payload)
    {
        bool hasAmmo = payload.Amount > 0 && currentProjectile != null;

        if (projectileImage != null)
        {
            projectileImage.sprite = currentProjectile != null
                ? currentProjectile.ProjectileIcon
                : null;
            projectileImage.color = hasAmmo ? Color.white : Color.gray;
        }

        if (projectileCountText != null)
            projectileCountText.SetText("{0}", payload.Amount);

        if (selectButton != null)
        {
            selectButton.interactable = hasAmmo;
            if (selectButton.targetGraphic != null)
            {
                selectButton.targetGraphic.color = hasAmmo
                    ? payload.IsSelected ? selectedButtonColor : buttonGraphicColor
                    : Color.gray;
            }
        }
    }

    private void OnSelectButtonClicked()
    {
        if (currentProjectile == null)
            return;

        MissionManager missionManager = MissionManager.Instance;
        if (missionManager == null)
        {
            Debug.LogError("[PayloadSlotUI] Cannot select ammunition without a MissionManager.", this);
            return;
        }

        if (!missionManager.SelectPayload(currentProjectile))
            Debug.LogWarning(
                $"[PayloadSlotUI] '{currentProjectile.name}' is not available in the active mission payload.",
                this);
    }
}
