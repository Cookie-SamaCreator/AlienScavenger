
using System;
using System.Collections.Generic;

/// <summary>
/// Validates the integrity of the data stored in a wreck grid.
/// </summary>
public sealed class GridDataValidationRule : IWreckGridValidationRule
{
    public void Validate(
        WreckGenerationContext context,
        ICollection<WreckValidationIssue> issues)
    {
        if (context == null)
            throw new ArgumentNullException(nameof(context));

        if (issues == null)
            throw new ArgumentNullException(nameof(issues));

        WreckGrid grid = context.Grid;

        if (grid == null)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Error,
                "GRID_001",
                "The generation context does not contain a grid.");

            return;
        }

        if (!grid.Size.IsValid || grid.CellCount <= 0)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Error,
                "GRID_002",
                "The grid dimensions are invalid.");

            return;
        }

        if (grid.Width != grid.Size.Width ||
            grid.Height != grid.Size.Height)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Error,
                "GRID_002",
                "The grid dimensions are inconsistent.");

            return;
        }

        ValidateCells(grid, issues);
    }

    private static void ValidateCells(
        WreckGrid grid,
        ICollection<WreckValidationIssue> issues)
    {
        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                GridCoordinates position =
                    new(x, y);

                WreckCell cell = grid.GetCell(position);

                if (!Enum.IsDefined(typeof(CellType), cell.Type))
                {
                    AddIssue(
                        issues,
                        WreckValidationSeverity.Error,
                        "GRID_003",
                        $"Invalid cell type at {position}.");

                    continue;
                }

                ValidateCellMaterial(cell, position, issues);
                ValidateCellIntegrity(cell, position, issues);
            }
        }
    }

    private static void ValidateCellMaterial(
        WreckCell cell,
        GridCoordinates position,
        ICollection<WreckValidationIssue> issues)
    {
        if (cell.Type == CellType.Empty)
        {
            if (!string.IsNullOrEmpty(cell.MaterialId))
            {
                AddIssue(
                    issues,
                    WreckValidationSeverity.Error,
                    "GRID_005",
                    $"Empty cell at {position} contains a material ID.");
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(cell.MaterialId))
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Error,
                "GRID_004",
                $"Occupied cell at {position} has no material ID.");
        }
    }

    private static void ValidateCellIntegrity(
        WreckCell cell,
        GridCoordinates position,
        ICollection<WreckValidationIssue> issues)
    {
        float integrity = cell.Integrity;

        if (float.IsNaN(integrity) ||
            float.IsInfinity(integrity) ||
            integrity < 0f ||
            integrity > 1f)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Error,
                "GRID_006",
                $"Invalid integrity value at {position}.");
        }

        if (cell.Type == CellType.Empty && integrity != 0f)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Error,
                "GRID_005",
                $"Empty cell at {position} has residual integrity.");
        }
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
