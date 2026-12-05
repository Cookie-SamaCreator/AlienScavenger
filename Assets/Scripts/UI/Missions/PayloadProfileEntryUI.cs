using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PayloadProfileEntryUI : MonoBehaviour
{
    [Header("Minimal Display")]
    //Minimal Display is used in the Profile Panel
    [SerializeField] private Image projectileIcon;
    [SerializeField] private TMP_Text amountText;

    [Header("Full Display")]
    //Full Display is used when inside the Profile Editor only
    [SerializeField] private TMP_Text projectileNameText;
    [SerializeField] private Button decreaseButton;
    [SerializeField] private Button increaseButton;

    private int amount;
    private int maximumAmount;
    private Action<int> amountChanged;
    private bool readOnly;

    public ProjectileData ProjectileData { get; private set; }
    public int Amount => amount;

    public void Initialize(
        ProjectileData projectileData,
        int initialAmount,
        Action<int> onAmountChanged,
        bool readOnly = false)
    {
        if (projectileData == null || (!readOnly && onAmountChanged == null))
        {
            Debug.LogError(
                "[PayloadProfileEntryUI] Projectile data and an amount callback are required.",
                this);
            return;
        }

        ProjectileData = projectileData;
        maximumAmount = Mathf.Max(0, projectileData.MaxCapacity);
        amount = Mathf.Clamp(initialAmount, 0, maximumAmount);
        amountChanged = onAmountChanged;
        this.readOnly = readOnly;

        if (projectileIcon != null)
        {
            projectileIcon.sprite = projectileData.ProjectileIcon;
            projectileIcon.enabled = projectileData.ProjectileIcon != null;
        }
        if (projectileNameText != null)
            projectileNameText.text = projectileData.DisplayName;
        if (amountText != null)
            amountText.SetText("{0}/{1}", amount, maximumAmount);

        BindButton(decreaseButton, DecreaseAmount);
        BindButton(increaseButton, IncreaseAmount);
        Refresh(0, 0);
    }

    public void Refresh(int totalShots, int maximumPayloadSize)
    {
        if (amountText != null)
            amountText.SetText("{0}/{1}", amount, maximumAmount);
        if (decreaseButton != null)
            decreaseButton.interactable = !readOnly && amount > 0;
        if (increaseButton != null)
        {
            increaseButton.interactable = !readOnly
                && amount < maximumAmount
                && totalShots < maximumPayloadSize;
        }
    }

    public void SetAmount(int value)
    {
        amount = Mathf.Clamp(value, 0, maximumAmount);
        if (amountText != null)
            amountText.SetText("{0}/{1}", amount, maximumAmount);
    }

    private void DecreaseAmount()
    {
        if (amount > 0)
            amountChanged?.Invoke(-1);
    }

    private void IncreaseAmount()
    {
        if (amount < maximumAmount)
            amountChanged?.Invoke(1);
    }

    private static void BindButton(Button button, UnityEngine.Events.UnityAction callback)
    {
        if (button == null)
            return;

        button.onClick.RemoveListener(callback);
        button.onClick.AddListener(callback);
    }

    private void OnDestroy()
    {
        if (decreaseButton != null)
            decreaseButton.onClick.RemoveListener(DecreaseAmount);
        if (increaseButton != null)
            increaseButton.onClick.RemoveListener(IncreaseAmount);
    }
}
