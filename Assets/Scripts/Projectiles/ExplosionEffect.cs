using System.Collections.Generic;
using UnityEngine;

/// <summary>Projectile effect asset for configuring an explosion at an impact point.</summary>
[CreateAssetMenu(fileName = "ExplosionEffect", menuName = "SpaceScavenger/Projectiles/Effects/Explosion")]
public class ExplosionEffect : ProjectileEffect
{
    [SerializeField] private LayerMask affectedLayers = ~0;
    [SerializeField] private GameObject explosionPrefab;

    /// <summary>Executes this effect for the supplied projectile event.</summary>
    public override void Execute(ProjectileContext context)
    {
        if (context.Projectile == null || context.Projectile.Data == null)
        {
            Debug.LogWarning("Cannot apply an explosion without projectile data.");
            return;
        }

        if (explosionPrefab != null)
        {
            Vector3 impactPosition = context.HasImpact
                ? (Vector3)context.ImpactPoint
                : context.Projectile.transform.position;
            Instantiate(explosionPrefab, impactPosition, Quaternion.identity);
        }

        Apply(context, context.Projectile.Data.Explosion, affectedLayers);
    }

    private static void Apply(
        ProjectileContext context,
        ProjectileData.ExplosionData explosion,
        LayerMask affectedLayers)
    {
        float radius = Mathf.Max(0f, explosion.ExplosionRadius);
        float damage = Mathf.Max(0f, explosion.ExplosionDamage);
        float force = Mathf.Max(0f, explosion.ExplosionForce);
        if (radius <= 0f || (damage <= 0f && force <= 0f))
        {
            return;
        }

        Vector2 origin = context.HasImpact
            ? context.ImpactPoint
            : (Vector2)context.Projectile.transform.position;
        Collider2D[] nearbyColliders = Physics2D.OverlapCircleAll(
            origin,
            radius,
            affectedLayers
        );

        var damageExposure = new Dictionary<Destructible, float>();
        var forceExposure = new Dictionary<Rigidbody2D, BodyExposure>();

        foreach (Collider2D nearbyCollider in nearbyColliders)
        {
            if (nearbyCollider == null || nearbyCollider.isTrigger ||
                IsPartOfProjectile(nearbyCollider, context.Projectile))
            {
                continue;
            }

            Vector2 closestPoint = nearbyCollider.ClosestPoint(origin);
            Vector2 toTarget = closestPoint - origin;
            float distance = toTarget.magnitude;
            if (distance > radius)
            {
                continue;
            }

            Destructible destructible =
                nearbyCollider.GetComponentInParent<Destructible>();
            Rigidbody2D body = nearbyCollider.attachedRigidbody;
            int blockers = CountBlockers(
                origin,
                toTarget,
                distance,
                nearbyCollider,
                destructible,
                body,
                context.Projectile,
                affectedLayers
            );

            // Each extra blocker after the first transmits one fifth of the remaining blast.
            float occlusionMultiplier = blockers == 0
                ? 1f
                : 0.5f * Mathf.Pow(0.2f, blockers - 1);
            float distanceMultiplier = Mathf.Clamp01(1f - distance / radius);
            float exposure = distanceMultiplier * occlusionMultiplier;

            if (damage > 0f && destructible != null &&
                (!damageExposure.TryGetValue(destructible, out float previousDamageExposure) ||
                 exposure > previousDamageExposure))
            {
                damageExposure[destructible] = exposure;
            }

            if (force > 0f && body != null)
            {
                Vector2 forceDirection = body.worldCenterOfMass - origin;
                if (forceDirection.sqrMagnitude <= Mathf.Epsilon)
                {
                    forceDirection = toTarget;
                }

                if (forceDirection.sqrMagnitude > Mathf.Epsilon &&
                    (!forceExposure.TryGetValue(body, out BodyExposure previousForceExposure) ||
                     exposure > previousForceExposure.Multiplier))
                {
                    forceExposure[body] = new BodyExposure(
                        exposure,
                        forceDirection.normalized
                    );
                }
            }
        }

        foreach (KeyValuePair<Rigidbody2D, BodyExposure> entry in forceExposure)
        {
            if (entry.Key != null)
            {
                entry.Key.AddForce(
                    entry.Value.Multiplier * force * entry.Value.Direction,
                    ForceMode2D.Impulse
                );
            }
        }

        // TakeDamage applies blast resistance after distance and cover attenuation.
        foreach (KeyValuePair<Destructible, float> entry in damageExposure)
        {
            if (entry.Key != null)
            {
                Vector2 impactMomentum = ((Vector2)entry.Key.transform.position - origin).normalized
                    * force
                    * entry.Value;
                entry.Key.TakeDamage(
                    damage * entry.Value,
                    fromExplosion: true,
                    impactMomentum: impactMomentum);
            }
        }
    }

    private static int CountBlockers(
        Vector2 origin,
        Vector2 toTarget,
        float distance,
        Collider2D targetCollider,
        Destructible targetDestructible,
        Rigidbody2D targetBody,
        ProjectileBehaviour projectile,
        LayerMask affectedLayers)
    {
        if (distance <= Mathf.Epsilon)
        {
            return 0;
        }

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            origin,
            toTarget / distance,
            distance,
            affectedLayers
        );
        var blockerIds = new HashSet<int>();

        foreach (RaycastHit2D hit in hits)
        {
            Collider2D hitCollider = hit.collider;
            if (hitCollider == null || hitCollider.isTrigger ||
                hitCollider == targetCollider ||
                IsPartOfProjectile(hitCollider, projectile))
            {
                continue;
            }

            Rigidbody2D hitBody = hitCollider.attachedRigidbody;
            if ((targetBody != null && hitBody == targetBody) ||
                (targetDestructible != null &&
                 hitCollider.GetComponentInParent<Destructible>() == targetDestructible))
            {
                continue;
            }

            int blockerId = hitBody != null
                ? hitBody.GetInstanceID()
                : hitCollider.gameObject.GetInstanceID();
            blockerIds.Add(blockerId);
        }

        return blockerIds.Count;
    }

    private static bool IsPartOfProjectile(
        Collider2D collider,
        ProjectileBehaviour projectile)
    {
        Transform colliderTransform = collider.transform;
        Transform projectileTransform = projectile.transform;
        return colliderTransform == projectileTransform ||
               colliderTransform.IsChildOf(projectileTransform);
    }

    private readonly struct BodyExposure
    {
        public readonly float Multiplier;
        public readonly Vector2 Direction;

        public BodyExposure(float multiplier, Vector2 direction)
        {
            Multiplier = multiplier;
            Direction = direction;
        }
    }
}
