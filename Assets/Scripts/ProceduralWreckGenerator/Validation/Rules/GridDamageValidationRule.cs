
using System;
using System.Collections.Generic;

/// <summary>
/// Validates the consistency of damage data stored in a wreck grid.
/// </summary>
public sealed class GridDamageValidationRule
    : IWreckGridValidationRule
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

        if (grid == null || !grid.Size.IsValid || grid.CellCount <= 0)
            return;

        int occupiedCells = 0;
        int destroyedCells = 0;

        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                WreckCell cell = grid.GetCell(
                    new GridCoordinates(x, y));

                if (!cell.IsOccupied)
                    continue;

                occupiedCells++;

                if (cell.IsDestroyed)
                    destroyedCells++;
            }
        }

        ValidateDamageConfiguration(context.Config, issues);

        if (destroyedCells > occupiedCells)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Error,
                "DAMAGE_001",
                "The number of destroyed cells exceeds the number of occupied cells.");

            return;
        }

        ValidateDamageStatistics(
            context.Config,
            occupiedCells,
            destroyedCells,
            issues);
    }

    private static void ValidateDamageConfiguration(
        WreckGenerationConfig config,
        ICollection<WreckValidationIssue> issues)
    {
        if (config == null)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Error,
                "DAMAGE_002",
                "The generation configuration is missing.");

            return;
        }
    }

    private static void ValidateDamageStatistics(
        WreckGenerationConfig config,
        int occupiedCells,
        int destroyedCells,
        ICollection<WreckValidationIssue> issues)
    {
        if (config == null)
            return;

        if (!config.GenerateDamage && destroyedCells > 0)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Warning,
                "DAMAGE_003",
                "The grid contains destroyed cells although damage generation is disabled.");

            return;
        }

        if (config.GenerateDamage &&
            config.DamageIntensity <= 0f &&
            destroyedCells > 0)
        {
            AddIssue(
                issues,
                WreckValidationSeverity.Warning,
                "DAMAGE_004",
                "The grid contains destroyed cells despite zero damage intensity.");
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
