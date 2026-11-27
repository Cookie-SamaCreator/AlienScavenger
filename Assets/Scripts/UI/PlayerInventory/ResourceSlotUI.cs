
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ResourceSlotUI : MonoBehaviour
{
    [SerializeField] private Image resourceIcon;
    [SerializeField] private TMP_Text amountText;

    public void Initialize(Sprite icon, int amount, bool isReward = false)
    {
        if (resourceIcon == null || amountText == null)
        {
            Debug.LogError(
                "ResourceSlotUI: References not assigned.",
                this
            );
            return;
        }

        resourceIcon.sprite = icon;
        resourceIcon.enabled = icon != null;

        if(isReward)
        {
            SetRewardAmount(amount);
        }
        else
        {
            SetAmount(amount);
        }
    }

    public void SetAmount(int amount)
    {
        if (amountText == null)
        {
            return;
        }

        amountText.text = amount.ToString("N0");
    }

    public void SetRewardAmount(int amount)
    {
        if(amountText == null)
        {
            return;
        }
        amountText.text = "+"+amount.ToString("N0");
    }
}
