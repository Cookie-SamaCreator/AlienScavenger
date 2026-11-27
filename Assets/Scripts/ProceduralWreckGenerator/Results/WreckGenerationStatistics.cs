using System;

[Serializable]
public sealed class WreckGenerationStatistics
{
    public int TotalCells { get; }

    public int OccupiedCells { get; }

    public int EmptyCells => TotalCells - OccupiedCells;

    public int DestroyedCells { get; }

    public int GeneratedObjects { get; }

    public float OccupancyRatio =>
        TotalCells > 0
            ? (float)OccupiedCells / TotalCells
            : 0f;

    public float DestructionRatio =>
        OccupiedCells > 0
            ? (float)DestroyedCells / OccupiedCells
            : 0f;

    public WreckGenerationStatistics(
        int totalCells,
        int occupiedCells,
        int destroyedCells,
        int generatedObjects)
    {
        if (totalCells < 0 ||
            occupiedCells < 0 ||
            destroyedCells < 0 ||
            generatedObjects < 0)
        {
            throw new ArgumentOutOfRangeException(
                "Statistics cannot contain negative values.");
        }

        if (occupiedCells > totalCells)
        {
            throw new ArgumentOutOfRangeException(
                nameof(occupiedCells));
        }

        if (destroyedCells > occupiedCells)
        {
            throw new ArgumentOutOfRangeException(
                nameof(destroyedCells));
        }

        TotalCells = totalCells;
        OccupiedCells = occupiedCells;
        DestroyedCells = destroyedCells;
        GeneratedObjects = generatedObjects;
    }
}