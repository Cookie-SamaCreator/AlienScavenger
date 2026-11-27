using System;
using System.Collections.Generic;

/// <summary>Immutable generation metadata and a snapshot of the generated wreck.</summary>
public sealed class WreckGenerationResult
{
    #region Fields

    private readonly IReadOnlyList<GeneratedObject> _generatedObjects;

    #endregion

    #region Properties

    public WreckGenerationConfig Config { get; }

    /// <summary>A copy of the grid supplied when this result was created.</summary>
    public WreckGrid Grid { get; }

    public int Seed => Config.Seed;

    /// <summary>A read-only snapshot of the generated object placements.</summary>
    public IReadOnlyList<GeneratedObject> GeneratedObjects => _generatedObjects;

    public WreckGenerationStatistics Statistics { get; }

    /// <summary>True when this result was constructed from validated data.</summary>
    public bool IsValid { get; }

    #endregion

    #region Construction

    public WreckGenerationResult(
        WreckGenerationConfig config,
        WreckGrid grid,
        IEnumerable<GeneratedObject> generatedObjects)
    {
        if (config == null)
            throw new ArgumentNullException(nameof(config));

        if (grid == null)
            throw new ArgumentNullException(nameof(grid));

        if (generatedObjects == null)
            throw new ArgumentNullException(nameof(generatedObjects));

        ValidateGrid(config, grid);

        List<GeneratedObject> objectSnapshot = new(generatedObjects);

        Config = config;
        Grid = grid.Clone();
        ValidateGeneratedObjects(Grid, objectSnapshot);
        _generatedObjects = objectSnapshot.AsReadOnly();
        Statistics = CalculateStatistics(Grid, objectSnapshot.Count);
        IsValid = true;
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

            if (!instanceIds.Add(generatedObject.InstanceId))
            {
                throw new ArgumentException(
                    $"Duplicate generated object instance ID '{generatedObject.InstanceId}'.",
                    nameof(generatedObjects));
            }

            if (!grid.ContainsArea(
                    generatedObject.Position,
                    generatedObject.RotatedFootprint))
            {
                throw new ArgumentException(
                    $"Generated object '{generatedObject.InstanceId}' is outside the grid.",
                    nameof(generatedObjects));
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
