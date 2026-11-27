using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Destructible : MonoBehaviour
{
    [SerializeField] private float health = 1f;
    [SerializeField] private float gravityScale = 0f;
    [SerializeField] private bool isBlastResistant = false;
    [SerializeField] private bool salvageable;
    [SerializeField] private ResourceTable resourceTable;
    private Rigidbody2D rb;

    public bool Salvageable => salvageable;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    protected virtual void Start()
    {
        rb.gravityScale = gravityScale;
    }

    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
        ProjectileBehaviour projectile =
            collision.gameObject.GetComponentInParent<ProjectileBehaviour>();
        if (projectile == null || projectile.IsSalvager || projectile.HasExplosionEffect)
        {
            return;
        }

        Rigidbody2D projectileRigidbody = projectile.GetComponent<Rigidbody2D>();
        Vector2 impactMomentum = projectileRigidbody != null
            ? projectileRigidbody.linearVelocity * projectileRigidbody.mass
            : Vector2.zero;
        TakeDamage(1f, impactMomentum: impactMomentum);
    }

    /// <summary>Applies damage and returns true when this hit depletes the object's health.</summary>
    public bool TakeDamage(
        float damage,
        bool fromExplosion = false,
        Vector2 impactMomentum = default)
    {
        if (health <= 0f || damage <= 0f || !CanTakeDamage(fromExplosion))
        {
            return false;
        }

        if (fromExplosion && isBlastResistant)
        {
            damage *= 0.25f;
        }

        health -= damage;
        if (health > 0f)
        {
            return false;
        }

        OnHealthDepleted(impactMomentum);
        return true;
    }

    protected virtual bool CanTakeDamage(bool fromExplosion)
    {
        return true;
    }

    /// <summary>Destroys this object when health reaches zero; subclasses can provide a death effect.</summary>
    protected virtual void OnHealthDepleted(Vector2 impactMomentum)
    {
        GenerateAndAddLoot(1f);
        Destroy(gameObject);
    }

    /// <summary>Awards salvage loot and destroys the object without invoking health-depletion hooks.</summary>
    public bool Salvage(float amountMultiplier)
    {
        if (!salvageable)
        {
            return false;
        }

        if (amountMultiplier <= 0f || float.IsNaN(amountMultiplier) || float.IsInfinity(amountMultiplier))
        {
            Debug.LogWarning("[Destructible] Cannot salvage with a non-positive amount multiplier.", this);
            return false;
        }

        GenerateAndAddLoot(amountMultiplier);
        Destroy(gameObject);
        return true;
    }

    private void GenerateAndAddLoot(float amountMultiplier)
    {
        if (resourceTable == null || resourceTable.resources == null || resourceTable.resources.Length == 0)
        {
            Debug.LogWarning("[Destructible] Resource table is null or empty. No loot generated.", this);
            return;
        }

        LootGenerator lootGenerator = LootGenerator.Instance;
        if (lootGenerator == null)
        {
            Debug.LogError("[Destructible] Cannot generate loot because no LootGenerator is available.", this);
            return;
        }

        ResourceInventoryEntry[] loot = lootGenerator.GenerateLoot(resourceTable, amountMultiplier);
        if (loot != null && loot.Length > 0)
        {
            RewardCollector rewardCollector = RewardCollector.Instance;
            if (rewardCollector == null)
            {
                Debug.LogError("[Destructible] Cannot collect loot because no RewardCollector is available.", this);
                return;
            }

            foreach (ResourceInventoryEntry entry in loot)
            {
                if (entry != null && entry.Data != null && entry.Amount > 0)
                {
                    rewardCollector.CollectResource(entry.Data, entry.Amount);
                }
            }
        }
    }
}
