using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

/// <summary>Immutable predefined pattern and its occupied construction cells.</summary>
public sealed class PatternDefinition
{
    private readonly ReadOnlyCollection<PatternCellDefinition> _cells;

    public string Id { get; }
    public string DisplayName { get; }
    public PatternCategory Category { get; }
    public int Width { get; }
    public int Height { get; }
    public IReadOnlyList<PatternCellDefinition> Cells => _cells;
    public ElementRotation AllowedRotations { get; }
    public float SelectionWeight { get; }
    public TagCollection Tags { get; }

    public PatternDefinition(
        string id,
        string displayName,
        PatternCategory category,
        int width,
        int height,
        IEnumerable<PatternCellDefinition> cells,
        ElementRotation allowedRotations,
        float selectionWeight,
        IEnumerable<string> tags)
    {
        Id = MaterialDefinition.ValidateId(id);
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Display name is required.", nameof(displayName));
        if (!Enum.IsDefined(typeof(PatternCategory), category))
            throw new ArgumentOutOfRangeException(nameof(category));
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException("width and height must be positive.");
        if (float.IsNaN(selectionWeight) || float.IsInfinity(selectionWeight) || selectionWeight <= 0f)
            throw new ArgumentOutOfRangeException(nameof(selectionWeight));
        StructuralElementDefinition.ValidateRotations(allowedRotations);

        var copy = new List<PatternCellDefinition>();
        var occupied = new HashSet<long>();
        if (cells != null)
        {
            foreach (PatternCellDefinition cell in cells)
            {
                if (cell == null)
                    throw new ArgumentException("Pattern cells cannot be null.", nameof(cells));
                if (cell.X < 0 || cell.X >= width || cell.Y < 0 || cell.Y >= height)
                    throw new WreckContentDefinitionException(
                        "CONTENT_006",
                        "Pattern cell is outside pattern bounds.",
                        id);

                long coordinate = ((long)cell.Y << 32) | (uint)cell.X;
                if (!occupied.Add(coordinate))
                    throw new WreckContentDefinitionException(
                        "CONTENT_012",
                        "Pattern contains duplicate coordinates.",
                        id);
                copy.Add(cell);
            }
        }

        DisplayName = displayName.Trim();
        Category = category;
        Width = width;
        Height = height;
        _cells = copy.AsReadOnly();
        AllowedRotations = allowedRotations;
        SelectionWeight = selectionWeight;
        Tags = new TagCollection(tags ?? Array.Empty<string>());
    }

    /// <summary>Creates a transformed copy. The source pattern is never mutated.</summary>
    public PatternDefinition Transform(ElementRotation rotation)
    {
        if (rotation != ElementRotation.Rotate0 &&
            rotation != ElementRotation.Rotate90 &&
            rotation != ElementRotation.Rotate180 &&
            rotation != ElementRotation.Rotate270)
        {
            throw new ArgumentOutOfRangeException(nameof(rotation));
        }
        if ((AllowedRotations & rotation) == ElementRotation.None)
            throw new ArgumentException(
                "Rotation is not allowed by this pattern.",
                nameof(rotation));

        int sourceWidth = Width;
        int sourceHeight = Height;
        var transformed = new List<PatternCellDefinition>();

        foreach (PatternCellDefinition cell in _cells)
        {
            int x = cell.X;
            int y = cell.Y;

            if (rotation == ElementRotation.Rotate0)
            {
                // Keep the original coordinates.
            }
            else if (rotation == ElementRotation.Rotate90)
            {
                x = sourceHeight - 1 - cell.Y;
                y = cell.X;
            }
            else if (rotation == ElementRotation.Rotate180)
            {
                x = sourceWidth - 1 - cell.X;
                y = sourceHeight - 1 - cell.Y;
            }
            else if (rotation == ElementRotation.Rotate270)
            {
                x = cell.Y;
                y = sourceWidth - 1 - cell.X;
            }

            transformed.Add(new PatternCellDefinition(
                x, y, cell.Type, cell.StructuralElementId, cell.MaterialId,
                cell.IsRequired, cell.CanBeModified));
        }

        int outputWidth;
        int outputHeight;
        if (rotation == ElementRotation.Rotate0)
        {
            outputWidth = sourceWidth;
            outputHeight = sourceHeight;
        }
        else if (rotation == ElementRotation.Rotate90)
        {
            outputWidth = sourceHeight;
            outputHeight = sourceWidth;
        }
        else if (rotation == ElementRotation.Rotate180)
        {
            outputWidth = sourceWidth;
            outputHeight = sourceHeight;
        }
        else if (rotation == ElementRotation.Rotate270)
        {
            outputWidth = sourceHeight;
            outputHeight = sourceWidth;
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(rotation));
        }

        return new PatternDefinition(
            Id, DisplayName, Category, outputWidth, outputHeight, transformed,
            AllowedRotations, SelectionWeight,
            Tags);
    }
}
