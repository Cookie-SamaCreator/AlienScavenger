using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Scene-local references consumed by the persistent UIManager.</summary>
public sealed class UIGameSceneReferences : MonoBehaviour
{
    [SerializeField] private TMP_Text creditsText;
    [SerializeField] private Button quitButton;

    [Header("Cannon UI")]
    [SerializeField] private Sprite moveButtonSprite;
    [SerializeField] private Sprite rotateButtonSprite;
    [SerializeField] private Image moveRotateButtonImage;
    [SerializeField] private Button moveRotateButton;
    [SerializeField] private Button shootButton;
    [SerializeField] private TMP_Text powerText;
    [SerializeField] private Slider chargeBarFillSlider;
    [SerializeField] private PayloadUI payloadUI;

    [Header("Resource Display UI")]
    [SerializeField] private Transform resourceSlotsContainer;
    [SerializeField] private ResourceSlotUI resourceSlotPrefab;

    public TMP_Text CreditsText => creditsText;
    public Button QuitButton => quitButton;
    public Sprite MoveButtonSprite => moveButtonSprite;
    public Sprite RotateButtonSprite => rotateButtonSprite;
    public Image MoveRotateButtonImage => moveRotateButtonImage;
    public Button MoveRotateButton => moveRotateButton;
    public Button ShootButton => shootButton;
    public TMP_Text PowerText => powerText;
    public Slider ChargeBarFillSlider => chargeBarFillSlider;
    public PayloadUI PayloadUI => payloadUI;
    public Transform ResourceSlotsContainer => resourceSlotsContainer;
    public ResourceSlotUI ResourceSlotPrefab => resourceSlotPrefab;
}
