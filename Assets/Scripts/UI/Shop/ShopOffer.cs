using UnityEngine;

public enum ShopCategory
{
    Cannon,
    Ammo,
    Collector,
    Resources
}

[CreateAssetMenu(fileName = "ShopOffer", menuName = "SpaceScavenger/Shop/Shop Offer")]
public sealed class ShopOffer : ScriptableObject
{
    [SerializeField] private ShopCategory shopCategory;
    [SerializeField, Min(0)] private int price;
    [SerializeField, Min(1)] private int amount = 1;
    [SerializeField] private string offerName;
    [SerializeField, TextArea] private string offerDescription;
    [SerializeField] private Sprite offerIcon;
    [SerializeField] private ProjectileData projectileData;
    [SerializeField] private ResourceData resourceData;

    public ShopCategory Category => shopCategory;
    public int Price => price;
    public int Amount => amount;
    public ProjectileData ProjectileData => projectileData;
    public ResourceData ResourceData => resourceData;

    public string DisplayName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(offerName))
            {
                return offerName;
            }

            if (projectileData != null && !string.IsNullOrWhiteSpace(projectileData.DisplayName))
            {
                return projectileData.DisplayName;
            }

            if (resourceData != null && !string.IsNullOrWhiteSpace(resourceData.resourceName))
            {
                return resourceData.resourceName;
            }

            return name;
        }
    }

    public string Description
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(offerDescription))
            {
                return offerDescription;
            }

            return projectileData != null ? projectileData.Description : string.Empty;
        }
    }

    public Sprite Icon
    {
        get
        {
            if (offerIcon != null)
            {
                return offerIcon;
            }

            if (projectileData != null)
            {
                return projectileData.ProjectileIcon;
            }

            return resourceData != null ? resourceData.resourceIcon : null;
        }
    }
}
