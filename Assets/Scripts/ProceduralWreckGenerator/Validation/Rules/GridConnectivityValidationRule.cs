
using System;
using System.Collections.Generic;

/// <summary>
/// Validates the spatial connectivity of occupied cells
/// in a wreck grid.
/// </summary>
public sealed class GridConnectivityValidationRule
    : IWreckGridValidationRule
{
    private static readonly GridCoordinates[] Neighbors =
    {
        new(0, 1),
        new(0, -1),
        new(1, 0),
        new(-1, 0)
    };

    public void Validate(
        WreckGenerationContext context,
        ICollection<WreckValidationIssue> issues)
    {
        if (context == null)
            throw new ArgumentNullException(nameof(context));

        if (issues == null)
            throw new ArgumentNullException(nameof(issues));

        WreckGrid grid = context.Grid;

        if (grid == null || !grid.Size.IsValid || grid.CellCount <= 0)
            return;

        if (context.DamageApplied)
        {
            if (grid.GetOccupiedCellCount() == 0)
                AddNoOccupiedCellsIssue(issues);
            return;
        }

        int componentCount = CountConnectedComponents(grid, out int isolatedCells);

        if (componentCount == 0)
        {
            AddNoOccupiedCellsIssue(issues);
            return;
        }

        if (componentCount > 1)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Warning,
                "STRUCT_002",
                $"The wreck contains {componentCount} disconnected components.");
        }

        if (isolatedCells > 0)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Warning,
                "STRUCT_003",
                $"The wreck contains {isolatedCells} isolated cells.");
        }
    }

    private static void AddNoOccupiedCellsIssue(
        ICollection<WreckValidationIssue> issues)
    {
        AddIssue(
            issues,
            WreckValidationSeverity.Error,
            "STRUCT_001",
            "The wreck grid contains no occupied cells.");
    }

    private static int CountConnectedComponents(
        WreckGrid grid,
        out int isolatedCells)
    {
        isolatedCells = 0;

        int width = grid.Width;
        int height = grid.Height;

        bool[] visited = new bool[grid.CellCount];
        Queue<int> queue = new();

        int componentCount = 0;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int startIndex = y * width + x;

                if (visited[startIndex])
                    continue;

                GridCoordinates startPosition =
                    new(x, y);

                if (!grid.GetCell(startPosition).IsOccupied)
                {
                    visited[startIndex] = true;
                    continue;
                }

                componentCount++;

                int componentSize = FloodFill(
                    grid,
                    startIndex,
                    visited,
                    queue);

                if (componentSize == 1)
                    isolatedCells++;
            }
        }

        return componentCount;
    }

    private static int FloodFill(
        WreckGrid grid,
        int startIndex,
        bool[] visited,
        Queue<int> queue)
    {
        int width = grid.Width;

        queue.Clear();
        queue.Enqueue(startIndex);
        visited[startIndex] = true;

        int componentSize = 0;

        while (queue.Count > 0)
        {
            int currentIndex = queue.Dequeue();
            componentSize++;

            int x = currentIndex % width;
            int y = currentIndex / width;

            for (int i = 0; i < Neighbors.Length; i++)
            {
                int neighborX = x + Neighbors[i].X;
                int neighborY = y + Neighbors[i].Y;

                if (neighborX < 0 || neighborY < 0 ||
                    neighborX >= grid.Width || neighborY >= grid.Height)
                {
                    continue;
                }

                int neighborIndex = neighborY * width + neighborX;

                if (visited[neighborIndex])
                    continue;

                GridCoordinates neighborPosition =
                    new(neighborX, neighborY);

                if (!grid.GetCell(neighborPosition).IsOccupied)
                    continue;

                visited[neighborIndex] = true;
                queue.Enqueue(neighborIndex);
            }
        }

        return componentSize;
    }

    private static void AddIssue(
        ICollection<WreckValidationIssue> issues,
        WreckValidationSeverity severity,
        string code,
        string message)
    {
        issues.Add(new WreckValidationIssue(
            severity,
            code,
            message));
    }
}
