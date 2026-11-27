using UnityEngine;

public abstract class ProjectileEffect : ScriptableObject
{
    /// <summary>
    /// Exécute l'effet pour un événement donné.
    /// </summary>
    public abstract void Execute(ProjectileContext context);
}

public readonly struct ProjectileContext
{
    public ProjectileBehaviour Projectile {get;}
    public Collider2D HitCollider {get;}

    public Vector2 ImpactPoint {get;}
    public Vector2 ImpactNormal {get;}

    public bool HasImpact => HitCollider != null;

    public ProjectileContext(ProjectileBehaviour projectile, Collider2D hitCollider = null, Vector2 impactPoint = default, Vector2 impactNormal = default)
    {
        Projectile = projectile;

        HitCollider = hitCollider;
        ImpactPoint = impactPoint;
        ImpactNormal = impactNormal;
    }
}