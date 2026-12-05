using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "MissionParameters",
    menuName = "SpaceScavenger/Missions/Mission Parameters")]
public class MissionParameters : ScriptableObject
{
    [SerializeField] private string missionId = "";
    [SerializeField] private string displayName;
    [SerializeField, TextArea(3, 8)] private string description;
    [SerializeField] private Sprite missionIcon;

    [Header("Generation")]
    [SerializeField] private int seed = 12345;
    [SerializeField] private bool useRandomSeed;
    [SerializeField] private bool useDifficultySize = true;
    [SerializeField, Min(1)] private int gridWidth = 16;
    [SerializeField, Min(1)] private int gridHeight = 10;
    [SerializeField] private bool randomizeStructureType;
    [SerializeField] private StructureType structureType = StructureType.Ship;
    [SerializeField] private bool randomizeCivilization;
    [SerializeField] private CivilizationType civilization = CivilizationType.Human;
    [SerializeField] private bool randomizeEnvironment;
    [SerializeField] private EnvironmentType environment = EnvironmentType.DeepSpace;

    [Header("Payload")]
    [SerializeField, Min(1)] private int maxPayloadSize = 5;

    [Header("Damage")]
    [SerializeField] private bool generateDamage;
    [SerializeField, Range(0f, 1f)] private float damageIntensity;

    [Header("Difficulty")]
    [SerializeField] private bool randomizeDifficulty;
    [SerializeField] private Difficulty difficulty = Difficulty.Normal;
    [SerializeField, Min(0)] private int energyCost = 1;

    public string MissionId =>
        NormalizeRequired(missionId, nameof(missionId));
    public string DisplayName =>
        string.IsNullOrWhiteSpace(displayName) ? name : displayName.Trim();
    public string Description => description ?? string.Empty;
    public int Seed => seed;
    public bool UseRandomSeed => useRandomSeed;
    public bool UseDifficultySize => useDifficultySize;
    public GridSize GridSize => new(
        Mathf.Max(1, gridWidth),
        Mathf.Max(1, gridHeight));
    public bool RandomizeStructureType => randomizeStructureType;
    public StructureType StructureType => structureType;
    public bool RandomizeCivilization => randomizeCivilization;
    public CivilizationType Civilization => civilization;
    public bool RandomizeEnvironment => randomizeEnvironment;
    public EnvironmentType Environment => environment;
    public int MaxPayloadSize => Mathf.Max(1, maxPayloadSize);
    public bool GenerateDamage => generateDamage;
    public float DamageIntensity => damageIntensity;
    public bool RandomizeDifficulty => randomizeDifficulty;
    public Difficulty Difficulty => difficulty;
    public int EnergyCost => energyCost;

    public Sprite MissionIcon => missionIcon;

    private void OnValidate()
    {
        gridWidth = Mathf.Max(1, gridWidth);
        gridHeight = Mathf.Max(1, gridHeight);
        maxPayloadSize = Mathf.Max(1, maxPayloadSize);
        damageIntensity = generateDamage
            ? Mathf.Clamp(damageIntensity, 0f, 1f)
            : 0f;
        energyCost = Mathf.Max(0, energyCost);

#if UNITY_EDITOR
        string assetPath = UnityEditor.AssetDatabase.GetAssetPath(this);
        if (!string.IsNullOrEmpty(assetPath))
        {
            string assetGuid =
                UnityEditor.AssetDatabase.AssetPathToGUID(assetPath);
            if (!string.IsNullOrEmpty(assetGuid))
                missionId = assetGuid;
        }
#endif

        if (string.IsNullOrWhiteSpace(missionId))
            missionId = Guid.NewGuid().ToString("N");
    }

    private static string NormalizeRequired(
        string value,
        string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Mission parameter value is required.",
                parameterName);
        }

        return value.Trim();
    }
}
