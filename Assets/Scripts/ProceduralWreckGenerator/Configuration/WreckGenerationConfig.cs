using System;

public sealed class WreckGenerationConfig
{
    public int Seed { get; }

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
    {
        ValidateGridSize(gridSize);
        ValidateEnum(structureType, nameof(structureType));
        ValidateEnum(civilization, nameof(civilization));
        ValidateEnum(environment, nameof(environment));
        ValidateDamageIntensity(damageIntensity);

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
}

public enum StructureType
{
    Ship,
    Installation
}

public enum CivilizationType
{
    Human,
    Alien,
    Hybrid
}

public enum EnvironmentType
{
    DeepSpace,
    AsteroidField,
    AsteroidSurface,
    MoonSurface
}

/*
//TODO : Try those parameters

WreckGenerationConfig config = new WreckGenerationConfig(
    seed: 123456,
    gridSize: new GridSize(64, 32),
    structureType: WreckStructureType.Ship,
    civilization: WreckCivilization.Human,
    environment: WreckEnvironment.DeepSpace,
    generateDamage: true,
    damageIntensity: 0.35f);


*/