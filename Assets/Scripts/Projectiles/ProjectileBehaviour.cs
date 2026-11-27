using UnityEngine;

/// <summary>Applies projectile data, launches the projectile, and predicts its ballistic motion.</summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class ProjectileBehaviour : MonoBehaviour
{
    [SerializeField] private ProjectileData projectileData;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    public ProjectileData Data => projectileData;
    public bool IsSalvager => HasEffect<SalvagerEffect>();
    public bool HasExplosionEffect => HasEffect<ExplosionEffect>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    /// <summary>Applies the selected projectile's physical and visual settings.</summary>
    public void Initialize(ProjectileData data)
    {
        if (data == null)
        {
            Debug.LogError("[ProjectileBehaviour] Cannot initialize without projectile data.", this);
            return;
        }

        projectileData = data;
        rb.gravityScale = projectileData.GravityScale;
        rb.mass = Mathf.Max(projectileData.Mass, Mathf.Epsilon);
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = projectileData.ProjectileIcon;
        }
    }

    private bool HasEffect<T>() where T : ProjectileEffect
    {
        if (projectileData == null)
        {
            return false;
        }

        foreach (ProjectileEffect effect in projectileData.Effects)
        {
            if (effect is T)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Launches the projectile using the requested direction and force.</summary>
    public void LaunchProjectile(Vector2 direction, float force)
    {
        if (projectileData == null)
        {
            Debug.LogError("[ProjectileBehaviour] Initialize the projectile before launching it.", this);
            return;
        }

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.AddForce(force * projectileData.InitialSpeed * direction.normalized, ForceMode2D.Impulse);
        Destroy(gameObject, Mathf.Max(0f, projectileData.Lifetime));
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (projectileData == null)
        {
            return;
        }

        ContactPoint2D contact = collision.contactCount > 0
            ? collision.GetContact(0)
            : default;
        Vector2 impactPoint = collision.contactCount > 0
            ? contact.point
            : transform.position;
        ProjectileContext context = new(
            this,
            collision.collider,
            impactPoint,
            contact.normal
        );

        foreach (ProjectileEffect effect in projectileData.Effects)
        {
            if (effect != null)
            {
                effect.Execute(context);
            }
        }

        if (projectileData.IsExplosive || projectileData.DestroyOnImpact)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>Returns the displacement from launch origin after the given time.</summary>
    public virtual Vector2 GetPredictedPosition(Vector2 direction, float force, float elapsedTime)
    {
        if (projectileData == null)
        {
            Debug.LogError("[ProjectileBehaviour] Initialize the projectile before predicting its position.", this);
            return Vector2.zero;
        }

        Vector2 acceleration = Physics2D.gravity * projectileData.GravityScale;

        return GetPredictedVelocity(direction, force, 0f) * elapsedTime
            + 0.5f * elapsedTime * elapsedTime * acceleration;
    }

    /// <summary>Returns the projectile's predicted velocity after the given time.</summary>
    public virtual Vector2 GetPredictedVelocity(Vector2 direction, float force, float elapsedTime)
    {
        if (projectileData == null)
        {
            Debug.LogError("[ProjectileBehaviour] Initialize the projectile before predicting its velocity.", this);
            return Vector2.zero;
        }

        Rigidbody2D body = rb != null ? rb : GetComponent<Rigidbody2D>();
        float mass = Mathf.Max(body.mass, Mathf.Epsilon);

        return direction.normalized * (force * projectileData.InitialSpeed / mass)
            + elapsedTime * projectileData.GravityScale * Physics2D.gravity;
    }
}