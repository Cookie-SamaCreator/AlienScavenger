using System;
using System.Text;

public sealed class WreckGenerationConfig
{
    public const string DefaultConfigId = "wreck-config";
    public const string DefaultGeneratorAlgorithmVersion = "1";
    public const string DefaultContentVersion = "1";

    public int Seed { get; }

    public string ConfigId { get; }
    public string GeneratorAlgorithmVersion { get; }
    public string ContentVersion { get; }

    public GridSize GridSize { get; }

    public StructureType StructureType { get; }

    public CivilizationType Civilization { get; }

    public EnvironmentType Environment { get; }

    public bool GenerateDamage { get; }

    public float DamageIntensity { get; }

    public WreckGenerationConfig(
        int seed,
        GridSize gridSize,
        StructureType structureType,
        CivilizationType civilization,
        EnvironmentType environment,
        bool generateDamage = true,
        float damageIntensity = 0.25f)
        : this(
            seed,
            gridSize,
            structureType,
            civilization,
            environment,
            generateDamage,
            damageIntensity,
            DefaultConfigId,
            DefaultGeneratorAlgorithmVersion,
            DefaultContentVersion)
    {
    }

    public WreckGenerationConfig(
        int seed,
        GridSize gridSize,
        StructureType structureType,
        CivilizationType civilization,
        EnvironmentType environment,
        bool generateDamage,
        float damageIntensity,
        string configId,
        string generatorAlgorithmVersion,
        string contentVersion)
    {
        ValidateGridSize(gridSize);
        ValidateEnum(structureType, nameof(structureType));
        ValidateEnum(civilization, nameof(civilization));
        ValidateEnum(environment, nameof(environment));
        ValidateDamageIntensity(damageIntensity);
        ConfigId = NormalizeIdentityVersion(configId, nameof(configId));
        GeneratorAlgorithmVersion = NormalizeIdentityVersion(
            generatorAlgorithmVersion,
            nameof(generatorAlgorithmVersion));
        ContentVersion = NormalizeIdentityVersion(
            contentVersion,
            nameof(contentVersion));

        Seed = seed;
        GridSize = gridSize;
        StructureType = structureType;
        Civilization = civilization;
        Environment = environment;
        GenerateDamage = generateDamage;
        DamageIntensity = damageIntensity;
    }

    private static void ValidateGridSize(GridSize size)
    {
        if (!size.IsValid)
        {
            throw new ArgumentException(
                "Grid size must be valid.",
                nameof(size));
        }
    }

    private static void ValidateEnum<T>(
        T value,
        string parameterName)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(typeof(T), value))
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                "Invalid enum value.");
        }
    }

    private static void ValidateDamageIntensity(float intensity)
    {
        if (float.IsNaN(intensity) ||
            float.IsInfinity(intensity) ||
            intensity < 0f ||
            intensity > 1f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(intensity),
                "Damage intensity must be between 0 and 1.");
        }
    }

    private static string NormalizeIdentityVersion(
        string value,
        string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                "Identity version is required.",
                parameterName);
        return value.Trim().Normalize(NormalizationForm.FormC);
    }
}
