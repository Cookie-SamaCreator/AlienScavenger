using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopItemCardUI : MonoBehaviour
{
    #region UI references and state

    [SerializeField] private Image cardIcon;
    [SerializeField] private TMP_Text cardName;
    [SerializeField] private TMP_Text cardDescription;
    [SerializeField] private TMP_Text cardPrice;
    [SerializeField] private Button buyButton;

    private ShopOffer currentShopOffer;
    private ShopUIController controller;

    #endregion

    #region Initialization

    public void Initialize(ShopOffer offer, ShopUIController controller)
    {
        if (offer == null || controller == null)
        {
            Debug.LogError("[ShopItemCardUI] An offer and shop controller are required.", this);
            return;
        }

        if (cardIcon == null || cardName == null || cardDescription == null || cardPrice == null || buyButton == null)
        {
            Debug.LogError("[ShopItemCardUI] Required UI references are not assigned.", this);
            return;
        }

        currentShopOffer = offer;
        this.controller = controller;

        Sprite icon = offer.Icon;
        cardIcon.sprite = icon;
        cardIcon.enabled = icon != null;
        cardName.text = offer.DisplayName;
        cardDescription.text = offer.Description;
        cardPrice.text = $"{offer.Price:N0} SC";

        buyButton.onClick.RemoveListener(BuyOffer);
        buyButton.onClick.AddListener(BuyOffer);
        Refresh();
    }

    #endregion

    #region Offer display and purchase

    public void Refresh()
    {
        if (currentShopOffer == null)
        {
            return;
        }

        SetBuyButtonState();
    }

    private void SetBuyButtonState()
    {
        GameManager gameManager = GameManager.Instance;
        bool canBuy = gameManager != null && gameManager.CanPurchaseOffer(currentShopOffer);
        buyButton.interactable = canBuy;
        cardPrice.color = canBuy ? Color.green : Color.red;
    }

    private void BuyOffer()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("[ShopItemCardUI] Cannot buy because no GameManager is available.", this);
            return;
        }

        if (!gameManager.TryPurchaseOffer(currentShopOffer))
        {
            Refresh();
            return;
        }

        controller.RefreshOffers();
    }

    #endregion

    #region Lifecycle

    private void OnDestroy()
    {
        if (buyButton != null)
        {
            buyButton.onClick.RemoveListener(BuyOffer);
        }
    }

    #endregion
}
