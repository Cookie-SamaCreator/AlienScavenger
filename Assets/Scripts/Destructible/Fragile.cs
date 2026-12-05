using UnityEngine;

public abstract class Fragile : Destructible
{
    protected override void OnHealthDepleted(Vector2 impactMomentum)
    {
        base.OnHealthDepleted(impactMomentum);
    }
}
