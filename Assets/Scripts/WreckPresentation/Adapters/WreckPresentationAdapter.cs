using System;
using System.Collections.Generic;

public sealed class WreckPresentationAdapter
{
    private readonly WreckVisualLibrary _library;
    private readonly float _cellSize;

    public WreckPresentationAdapter(WreckVisualLibrary library, float cellSize = 1f)
    {
        _library = library ?? throw new ArgumentNullException(nameof(library));
        if (float.IsNaN(cellSize) || float.IsInfinity(cellSize) || cellSize <= 0f)
            throw new ArgumentOutOfRangeException(nameof(cellSize));
        _cellSize = cellSize;
    }

    public WreckPresentationSnapshot Prepare(WreckGenerationResult snapshot)
    {
        if (snapshot == null)
            throw new ArgumentNullException(nameof(snapshot));

        List<WreckPresentationCell> cells =
            new List<WreckPresentationCell>();

        for (int y = 0; y < snapshot.Grid.Height; y++)
        {
            for (int x = 0; x < snapshot.Grid.Width; x++)
            {
                GridCoordinates position = new GridCoordinates(x, y);
                WreckCell cell = snapshot.Grid.GetCell(position);
                if (!cell.IsOccupied)
                    continue;

                WreckVisualDefinition visual =
                    _library.ResolveRequired(
                        string.IsNullOrWhiteSpace(cell.StructuralElementId)
                            ? "cell:" + cell.Type
                            : "structural:" + cell.StructuralElementId);
                cells.Add(new WreckPresentationCell(
                    position,
                    new WreckPresentationPoint(
                        (x + 0.5f) * _cellSize,
                        (y + 0.5f) * _cellSize),
                    visual,
                    cell));
            }
        }

        List<WreckPresentationObject> objects =
            PrepareObjects(snapshot.GeneratedObjects, false);
        List<WreckPresentationObject> environmentObjects =
            PrepareObjects(snapshot.EnvironmentObjects, true);

        return new WreckPresentationSnapshot(
            cells,
            objects,
            environmentObjects);
    }

    private List<WreckPresentationObject> PrepareObjects(
        IEnumerable<GeneratedObject> placements,
        bool environment)
    {
        List<WreckPresentationObject> result =
            new List<WreckPresentationObject>();

        foreach (GeneratedObject placement in placements)
        {
            WreckVisualDefinition visual =
                _library.ResolveRequired(placement.DefinitionId);

            WreckPresentationPoint point;
            if (placement.LocalPosition.HasValue)
            {
                point = new WreckPresentationPoint(
                    placement.LocalPosition.Value.X,
                    placement.LocalPosition.Value.Y);
            }
            else
            {
                point = new WreckPresentationPoint(
                    (placement.Position.X + 0.5f) * _cellSize,
                    (placement.Position.Y + 0.5f) * _cellSize);
            }

            result.Add(new WreckPresentationObject(
                placement.InstanceId,
                placement.DefinitionId,
                visual,
                point,
                placement.Rotation,
                placement.OccupiesGrid));
        }

        return result;
    }
}
