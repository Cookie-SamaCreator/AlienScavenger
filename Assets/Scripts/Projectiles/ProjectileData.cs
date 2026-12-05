
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

/// <summary>Stores the configurable presentation, physics, collision, and effect data for a projectile.</summary>
[CreateAssetMenu(
    fileName = "NewProjectile",
    menuName = "SpaceScavenger/Projectiles/Projectile Data"
)]
public sealed class ProjectileData : ScriptableObject
{
    // --------------------------------------------------
    // IDENTIFICATION
    // --------------------------------------------------

    [Header("Identification")]

    [SerializeField, HideInInspector]
    private string projectileId = "";

    [SerializeField]
    private string displayName;

    [TextArea(2, 4)]
    [SerializeField]
    private string description;

    [SerializeField]
    private Sprite projectileIcon;


    // --------------------------------------------------
    // ECONOMY
    // --------------------------------------------------

    [Header("Economy")]

    [Min(0)]
    [SerializeField]
    private int price;

    [Min(1)]
    [SerializeField]
    private int maxCapacity = 10;


    // --------------------------------------------------
    // PHYSICAL PROPERTIES
    // --------------------------------------------------

    [Header("Physical Properties")]

    [Min(0.01f)]
    [SerializeField]
    private float mass = 1f;

    [Min(0f)]
    [SerializeField]
    private float initialSpeed = 10f;

    [Min(0.01f)]
    [SerializeField]
    private float lifetime = 10f;

    [Min(0f)]
    [SerializeField]
    private float gravityScale = 0f;


    // --------------------------------------------------
    // COLLISION PROPERTIES
    // --------------------------------------------------

    [Header("Collision Properties")]

    [Min(0)]
    [SerializeField]
    private int pierceCount = 0;

    [SerializeField]
    private bool destroyOnImpact = true;

    [SerializeField]
    private bool isExplosive = false;

    // --------------------------------------------------
    // EFFECTS
    // --------------------------------------------------

    [Header("Effects")]

    [SerializeField]
    private ExplosionData explosionData;

    [SerializeField]
    private List<ProjectileEffect> effects = new();
    private ReadOnlyCollection<ProjectileEffect> readOnlyEffects;

    // --------------------------------------------------
    // PUBLIC ACCESSORS
    // --------------------------------------------------

    public string ProjectileId => projectileId;
    public string DisplayName => displayName;
    public string Description => description;
    public Sprite ProjectileIcon => projectileIcon;

    public int Price => price;
    public int MaxCapacity => maxCapacity;

    public float Mass => mass;
    public float InitialSpeed => initialSpeed;
    public float Lifetime => lifetime;
    public float GravityScale => gravityScale;

    public int PierceCount => pierceCount;
    public bool DestroyOnImpact => destroyOnImpact;
    public bool IsExplosive => isExplosive;

    public ExplosionData Explosion => explosionData;
    /// <summary>Returns a cached read-only view of the configured effects.</summary>
    public IReadOnlyList<ProjectileEffect> Effects
    {
        get
        {
            if (readOnlyEffects == null)
            {
                readOnlyEffects = effects.AsReadOnly();
            }

            return readOnlyEffects;
        }
    }

    private void OnValidate()
    {
#if UNITY_EDITOR
        string assetPath = UnityEditor.AssetDatabase.GetAssetPath(this);
        if (!string.IsNullOrEmpty(assetPath))
        {
            string assetGuid =
                UnityEditor.AssetDatabase.AssetPathToGUID(assetPath);
            if (!string.IsNullOrEmpty(assetGuid))
                projectileId = assetGuid;
        }
#endif

        if (string.IsNullOrWhiteSpace(projectileId))
            projectileId = Guid.NewGuid().ToString("N");
    }

    /// <summary>Stores the radius, force, and damage associated with an explosion.</summary>
    [System.Serializable]
    public struct ExplosionData
    {
        public float ExplosionRadius;
        public float ExplosionForce;
        public float ExplosionDamage;
    }
}
