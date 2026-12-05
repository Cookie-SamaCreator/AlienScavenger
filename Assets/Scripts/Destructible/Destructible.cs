using UnityEngine;

public sealed class WreckLootDrop : MonoBehaviour
{
    private ResourceData resource;
    private int amount;
    private bool collected;

    public static WreckLootDrop Create(
        Vector3 position,
        ResourceData resource,
        int amount)
    {
        if (resource == null || amount <= 0)
            return null;

        GameObject root = new GameObject("Loot_" + resource.name);
        root.transform.position = position;

        SpriteRenderer spriteRenderer = root.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = resource.resourceIcon;
        spriteRenderer.sortingOrder = 5;

        CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.35f;

        Rigidbody2D rigidbody = root.AddComponent<Rigidbody2D>();
        rigidbody.gravityScale = 0f;
        rigidbody.linearDamping = 1f;

        WreckLootDrop drop = root.AddComponent<WreckLootDrop>();
        drop.resource = resource;
        drop.amount = amount;
        return drop;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected)
            return;

        RewardCollector collector = RewardCollector.Instance;
        if (collector != null &&
            collector.CollectResource(resource, amount))
        {
            collected = true;
            Destroy(gameObject);
        }
    }
}

[RequireComponent(typeof(Rigidbody2D))]
public class Destructible : MonoBehaviour
{
    [SerializeField] private float health = 1f;
    [SerializeField] private float gravityScale = 0f;
    [SerializeField] private bool isBlastResistant = false;
    [SerializeField] private bool salvageable;
    [SerializeField] private ResourceTable resourceTable;
    private Rigidbody2D rb;
    private bool destructionProcessed;
    private WreckGameplayWorld gameplayWorld;
    private InstanceId? wreckInstanceId;

    public bool Salvageable => salvageable;

    public void InitializeWreck(
        WreckGameplayWorld world,
        InstanceId instanceId,
        ResourceTable lootTable)
    {
        gameplayWorld = world;
        wreckInstanceId = instanceId;
        resourceTable = lootTable;
    }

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
        if (destructionProcessed)
            return false;
        if (health <= 0f || damage <= 0f || !CanTakeDamage(fromExplosion))
        {
            return false;
        }

        if (fromExplosion && isBlastResistant)
        {
            damage *= 0.25f;
        }

        health -= damage;
        if (wreckInstanceId.HasValue && gameplayWorld != null)
        {
            gameplayWorld.TakeDamage(wreckInstanceId.Value, damage);
        }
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
        if (destructionProcessed)
            return;
        destructionProcessed = true;
        GenerateAndAddLoot(1f);
        if (wreckInstanceId.HasValue && gameplayWorld != null &&
            gameplayWorld.TryGetEntity(wreckInstanceId.Value, out WreckGameplayEntity entity))
        {
            entity.Destroy();
        }
        Destroy(gameObject);
    }

    /// <summary>Awards salvage loot and destroys the object without invoking health-depletion hooks.</summary>
    public bool Salvage(float amountMultiplier)
    {
        if (destructionProcessed)
            return false;
        if (!salvageable)
        {
            return false;
        }

        if (amountMultiplier <= 0f || float.IsNaN(amountMultiplier) || float.IsInfinity(amountMultiplier))
        {
            Debug.LogWarning("[Destructible] Cannot salvage with a non-positive amount multiplier.", this);
            return false;
        }

        destructionProcessed = true;
        GenerateAndAddLoot(amountMultiplier);
        if (wreckInstanceId.HasValue && gameplayWorld != null &&
            gameplayWorld.TryGetEntity(wreckInstanceId.Value, out WreckGameplayEntity entity))
        {
            entity.Destroy();
        }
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
                    WreckLootDrop.Create(
                        transform.position,
                        entry.Data,
                        entry.Amount);
                }
            }
        }
    }
}
