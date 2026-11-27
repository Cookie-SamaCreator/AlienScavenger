using UnityEngine;

public abstract class Splitting : Destructible
{
    [SerializeField] private GameObject smallerPiecePrefab;
    [SerializeField, Min(2)] private int piecesPerSplit = 2;
    [SerializeField, Min(0)] private int maxDivisions = 1;
    [SerializeField, Min(0f)] private float spawnInvincibilityDuration = 0.2f;
    [SerializeField, Min(0f)] private float splitMomentumMultiplier = 0.5f;
    [SerializeField, Min(0f)] private float splitSpawnOffset = 0.1f;

    private int division;
    private float invincibleUntil;

    protected override bool CanTakeDamage(bool fromExplosion)
    {
        return Time.time >= invincibleUntil && base.CanTakeDamage(fromExplosion);
    }

    protected override void OnHealthDepleted(Vector2 impactMomentum)
    {
        if (division >= maxDivisions)
        {
            base.OnHealthDepleted(impactMomentum);
            return;
        }

        if (smallerPiecePrefab == null)
        {
            Debug.LogWarning(
                "[Splitting] Smaller piece prefab is not assigned; using normal destruction.",
                this);
            base.OnHealthDepleted(impactMomentum);
            return;
        }

        Split(impactMomentum);
    }

    private void Split(Vector2 impactMomentum)
    {
        int pieceCount = Mathf.Max(2, piecesPerSplit);
        Vector2 splitDirection = impactMomentum.sqrMagnitude > Mathf.Epsilon
            ? Vector2.Perpendicular(impactMomentum.normalized)
            : Vector2.right;
        float impulse = impactMomentum.magnitude * Mathf.Max(0f, splitMomentumMultiplier);
        float spawnOffset = Mathf.Max(0f, splitSpawnOffset);

        for (int i = 0; i < pieceCount; i++)
        {
            float angle = 360f * i / pieceCount;
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * splitDirection;
            GameObject piece = Instantiate(
                smallerPiecePrefab,
                (Vector2)transform.position + direction * spawnOffset,
                Quaternion.identity);

            Splitting child = piece.GetComponent<Splitting>();
            if (child != null)
            {
                child.InitializeSplitChild(
                    division + 1,
                    smallerPiecePrefab,
                    piecesPerSplit,
                    maxDivisions,
                    spawnInvincibilityDuration,
                    splitMomentumMultiplier,
                    splitSpawnOffset);
            }

            Rigidbody2D pieceRigidbody = piece.GetComponent<Rigidbody2D>();
            if (pieceRigidbody != null)
            {
                pieceRigidbody.AddForce(direction * impulse, ForceMode2D.Impulse);
            }
        }

        Destroy(gameObject);
    }

    private void InitializeSplitChild(
        int childDivision,
        GameObject childPiecePrefab,
        int childPiecesPerSplit,
        int childMaxDivisions,
        float childInvincibilityDuration,
        float childMomentumMultiplier,
        float childSpawnOffset)
    {
        division = childDivision;
        smallerPiecePrefab = childPiecePrefab;
        piecesPerSplit = childPiecesPerSplit;
        maxDivisions = childMaxDivisions;
        spawnInvincibilityDuration = childInvincibilityDuration;
        splitMomentumMultiplier = childMomentumMultiplier;
        splitSpawnOffset = childSpawnOffset;
        invincibleUntil = Time.time + Mathf.Max(0f, childInvincibilityDuration);
    }
}
