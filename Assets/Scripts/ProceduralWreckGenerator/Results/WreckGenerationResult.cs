using System;
using System.Collections.Generic;

/// <summary>Immutable generation metadata and a snapshot of the generated wreck.</summary>
public sealed class WreckGenerationResult
{
    #region Fields

    private readonly IReadOnlyList<GeneratedObject> _generatedObjects;
    private readonly IReadOnlyList<GeneratedObject> _environmentObjects;
    private readonly WreckGrid _gridSnapshot;
    private readonly IReadOnlyWreckGrid _readOnlyGrid;

    #endregion

    #region Properties

    public WreckGenerationConfig Config { get; }

    /// <summary>Read-only view of the snapshot-owned grid.</summary>
    public IReadOnlyWreckGrid Grid => _readOnlyGrid;

    public int Seed => Config.Seed;

    /// <summary>A read-only snapshot of the generated object placements.</summary>
    public IReadOnlyList<GeneratedObject> GeneratedObjects => _generatedObjects;

    /// <summary>A read-only snapshot of environmental object placements.</summary>
    public IReadOnlyList<GeneratedObject> EnvironmentObjects => _environmentObjects;

    public WreckGenerationStatistics Statistics { get; }

    #endregion

    #region Construction

    internal WreckGenerationResult(
        WreckGenerationConfig config,
        WreckGrid grid,
        IEnumerable<GeneratedObject> generatedObjects)
        : this(config, grid, generatedObjects, null)
    {
    }

    internal WreckGenerationResult(
        WreckGenerationConfig config,
        WreckGrid grid,
        IEnumerable<GeneratedObject> generatedObjects,
        IEnumerable<GeneratedObject> environmentObjects)
    {
        if (config == null)
            throw new ArgumentNullException(nameof(config));

        if (grid == null)
            throw new ArgumentNullException(nameof(grid));

        if (generatedObjects == null)
            throw new ArgumentNullException(nameof(generatedObjects));

        ValidateGrid(config, grid);

        List<GeneratedObject> objectSnapshot = new(generatedObjects);
        List<GeneratedObject> environmentSnapshot =
            environmentObjects == null
                ? new List<GeneratedObject>()
                : new List<GeneratedObject>(environmentObjects);

        Config = config;
        _gridSnapshot = grid.Clone();
        _readOnlyGrid = new WreckGridReadOnlyView(_gridSnapshot);
        ValidateGeneratedObjects(_gridSnapshot, objectSnapshot);
        ValidateEnvironmentObjects(environmentSnapshot);
        ValidateUniqueInstanceIds(objectSnapshot, environmentSnapshot);
        _generatedObjects = objectSnapshot.AsReadOnly();
        _environmentObjects = environmentSnapshot.AsReadOnly();
        Statistics = CalculateStatistics(_gridSnapshot, objectSnapshot.Count);
    }

    #endregion

    #region Validation

    private static void ValidateGrid(
        WreckGenerationConfig config,
        WreckGrid grid)
    {
        if (!config.GridSize.IsValid)
        {
            throw new ArgumentException(
                "Generation configuration must have a valid grid size.",
                nameof(config));
        }

        if (!grid.Size.IsValid || grid.CellCount != grid.Size.CellCount)
        {
            throw new ArgumentException(
                "Grid dimensions and cell storage are incoherent.",
                nameof(grid));
        }

        if (grid.Size != config.GridSize)
        {
            throw new ArgumentException(
                "Grid dimensions do not match generation configuration.",
                nameof(grid));
        }

        if (grid.GetOccupiedCellCount() == 0)
        {
            throw new ArgumentException(
                "A generation result must contain at least one occupied structural cell.",
                nameof(grid));
        }
    }

    private static void ValidateGeneratedObjects(
        WreckGrid grid,
        IReadOnlyList<GeneratedObject> generatedObjects)
    {
        HashSet<string> instanceIds = new(StringComparer.Ordinal);

        for (int i = 0; i < generatedObjects.Count; i++)
        {
            GeneratedObject generatedObject = generatedObjects[i];

            if (generatedObject == null)
            {
                throw new ArgumentException(
                    "Generated objects cannot contain null entries.",
                    nameof(generatedObjects));
            }

            if (string.IsNullOrWhiteSpace(generatedObject.InstanceId))
            {
                throw new ArgumentException(
                    "Generated objects must have a non-empty instance ID.",
                    nameof(generatedObjects));
            }

            if (string.IsNullOrWhiteSpace(generatedObject.DefinitionId))
            {
                throw new ArgumentException(
                    "Generated objects must have a non-empty definition ID.",
                    nameof(generatedObjects));
            }

            if (!instanceIds.Add(generatedObject.InstanceId))
            {
                throw new ArgumentException(
                    $"Duplicate generated object instance ID '{generatedObject.InstanceId}'.",
                    nameof(generatedObjects));
            }

            if (generatedObject.OccupiesGrid &&
                !grid.ContainsArea(
                    generatedObject.Position,
                    generatedObject.RotatedFootprint.Value))
            {
                throw new ArgumentException(
                    $"Generated object '{generatedObject.InstanceId}' is outside the grid.",
                    nameof(generatedObjects));
            }
        }
    }

    private static void ValidateEnvironmentObjects(
        IReadOnlyList<GeneratedObject> environmentObjects)
    {
        for (int i = 0; i < environmentObjects.Count; i++)
        {
            GeneratedObject environmentObject = environmentObjects[i];

            if (environmentObject == null)
            {
                throw new ArgumentException(
                    "Environment objects cannot contain null entries.",
                    nameof(environmentObjects));
            }

            if (string.IsNullOrWhiteSpace(environmentObject.InstanceId))
            {
                throw new ArgumentException(
                    "Environment objects must have a non-empty instance ID.",
                    nameof(environmentObjects));
            }

            if (string.IsNullOrWhiteSpace(environmentObject.DefinitionId))
            {
                throw new ArgumentException(
                    "Environment objects must have a non-empty definition ID.",
                    nameof(environmentObjects));
            }

            if (environmentObject.OccupiesGrid)
            {
                throw new ArgumentException(
                    "Environmental placements must not occupy the structural wreck grid.",
                    nameof(environmentObjects));
            }
        }
    }

    private static void ValidateUniqueInstanceIds(
        IReadOnlyList<GeneratedObject> generatedObjects,
        IReadOnlyList<GeneratedObject> environmentObjects)
    {
        HashSet<string> instanceIds = new(StringComparer.Ordinal);

        for (int i = 0; i < generatedObjects.Count; i++)
        {
            if (!instanceIds.Add(generatedObjects[i].InstanceId))
            {
                throw new ArgumentException(
                    $"Duplicate instance ID '{generatedObjects[i].InstanceId}'.");
            }
        }

        for (int i = 0; i < environmentObjects.Count; i++)
        {
            if (!instanceIds.Add(environmentObjects[i].InstanceId))
            {
                throw new ArgumentException(
                    $"Duplicate instance ID '{environmentObjects[i].InstanceId}'.");
            }
        }
    }

    #endregion

    #region Statistics

    private static WreckGenerationStatistics CalculateStatistics(
        WreckGrid grid,
        int generatedObjectCount)
    {
        int occupiedCells = 0;
        int destroyedCells = 0;

        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                WreckCell cell = grid.GetCell(new GridCoordinates(x, y));
                if (!cell.IsOccupied)
                    continue;

                occupiedCells++;
                if (cell.IsDestroyed)
                    destroyedCells++;
            }
        }

        return new WreckGenerationStatistics(
            grid.CellCount,
            occupiedCells,
            destroyedCells,
            generatedObjectCount);
    }

    #endregion
}
