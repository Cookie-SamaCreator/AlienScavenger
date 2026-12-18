using System;

/// <summary>Physical categories for reusable wreck materials.</summary>
public enum MaterialCategory
{
    Metal,
    Rock,
    Organic,
    Crystal,
    Energy,
    Composite
}

/// <summary>Categories for structural elements that occupy wreck-grid cells.</summary>
public enum StructuralElementCategory
{
    Beam,
    Hull,
    Armor,
    Wall,
    Reinforcement,
    OrganicStructure
}

/// <summary>Categories for generated wreck modules.</summary>
public enum ModuleCategory
{
    Engine,
    Reactor,
    Storage,
    Laboratory,
    Command,
    LifeSupport,
    Weapon,
    Utility
}

/// <summary>Categories for environment-only construction elements.</summary>
public enum EnvironmentElementCategory
{
    Asteroid,
    RockFragment,
    GeologicalFormation,
    Crater,
    EnvironmentalDebris,
    Other
}

/// <summary>Allowed pattern orientations. Values are flags so assets can combine orientations.</summary>
[Flags]
public enum ElementRotation
{
    None = 0,
    Rotate0 = 1,
    Rotate90 = 2,
    Rotate180 = 4,
    Rotate270 = 8,
    All = Rotate0 | Rotate90 | Rotate180 | Rotate270
}

public static class ElementRotationUtility
{
    public static ElementRotation Normalize(ElementRotation rotations)
    {
        return (int)rotations == -1
            ? ElementRotation.All
            : rotations;
    }
}

/// <summary>Broad pattern categories intended for V1 structure and compartment patterns.</summary>
public enum PatternCategory
{
    Structure,
    Compartment,
    Corridor,
    Junction,
    Exterior
}
