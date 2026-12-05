using UnityEngine;

[CreateAssetMenu(fileName = "SalvagerEffect", menuName = "SpaceScavenger/Projectiles/Effects/Salvager")]
public class SalvagerEffect : ProjectileEffect
{
    [SerializeField, Min(0.01f)] private float salvageMultiplier = 1.5f;

    public override void Execute(ProjectileContext context)
    {
        if (context.Projectile == null)
        {
            Debug.LogWarning("[SalvagerEffect] Cannot execute without a projectile.", this);
            return;
        }

        if (context.HitCollider != null)
        {
            Destructible destructible = context.HitCollider.GetComponentInParent<Destructible>();
            if (destructible != null)
            {
                destructible.Salvage(Mathf.Max(0.01f, salvageMultiplier));
            }
        }

        Destroy(context.Projectile.gameObject);
    }
}
