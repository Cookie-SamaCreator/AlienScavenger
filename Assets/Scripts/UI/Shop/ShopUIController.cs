using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopUIController : MonoBehaviour
{
    #region Configuration and state

    private static readonly ShopCategory[] ShopCategories =
        (ShopCategory[])Enum.GetValues(typeof(ShopCategory));

    [SerializeField] private Transform shopCategoryButtonContainer;
    [SerializeField] private Transform shopItemContainer;
    [SerializeField] private ShopItemCardUI shopItemPrefab;
    [SerializeField] private Button shopCategoryButtonPrefab;
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private Button closeShopButton;

    private ShopCategory currentShopCategory = ShopCategory.Ammo;
    private List<ShopItemCardUI> currentOffers = new();

    #endregion

    #region Lifecycle

    private void OnEnable()
    {
        if (closeShopButton != null)
        {
            closeShopButton.onClick.AddListener(CloseShopPanel);
        }
        else
        {
            Debug.LogError("[ShopUIController] Close shop button is not assigned.", this);
        }
    }

    private void Start()
    {
        BindCategoryButtons();
        RefreshShop();
    }

    private void OnDisable()
    {
        if (closeShopButton != null)
        {
            closeShopButton.onClick.RemoveListener(CloseShopPanel);
        }
    }

    #endregion

    private void CloseShopPanel()
    {
        if (shopPanel == null)
        {
            Debug.LogError("[ShopUIController] Shop panel is not assigned.", this);
            return;
        }

        shopPanel.SetActive(false);
    }

    #region Category navigation

    public void SetShopCategory(ShopCategory category)
    {
        currentShopCategory = category;
        RefreshShop();
    }

    private void BindCategoryButtons()
    {
        if (shopCategoryButtonContainer == null || shopCategoryButtonPrefab == null)
        {
            Debug.LogError("[ShopUIController] Category button container or prefab is not assigned.", this);
            return;
        }

        // Category buttons are generated at runtime; the scene container starts empty.
        foreach (ShopCategory category in ShopCategories)
        {
            Button button = Instantiate(shopCategoryButtonPrefab, shopCategoryButtonContainer, false);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
            {
                Debug.LogError($"[ShopUIController] Category button '{button.name}' has no TMP label.", button);
                return;
            }

            label.text = category.ToString();
            button.onClick.AddListener(() => SetShopCategory(category));
        }
    }

    #endregion

    #region Offer cards

    private void RefreshShop()
    {
        if (shopItemContainer == null || shopItemPrefab == null)
        {
            Debug.LogError("[ShopUIController] Shop item container or prefab is not assigned.", this);
            return;
        }

        ClearContainer();
        DataManager dataManager = DataManager.Instance;
        if (dataManager == null)
        {
            Debug.LogError("[ShopUIController] Cannot load offers because no DataManager is available.", this);
            return;
        }

        foreach (ShopOffer offer in dataManager.GetShopOffersByCategory(currentShopCategory))
        {
            ShopItemCardUI card = Instantiate(shopItemPrefab, shopItemContainer, false);
            card.Initialize(offer, this);
            currentOffers.Add(card);
        }
    }

    public void RefreshOffers()
    {
        foreach (ShopItemCardUI offerCard in currentOffers)
        {
            offerCard.Refresh();
        }
    }

    private void ClearContainer()
    {
        currentOffers.Clear();
        for (int i = shopItemContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(shopItemContainer.GetChild(i).gameObject);
        }
    }

    #endregion
}
