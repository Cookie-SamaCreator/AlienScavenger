using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public readonly struct WreckPresentationPoint : IEquatable<WreckPresentationPoint>
{
    public float X { get; }
    public float Y { get; }

    public WreckPresentationPoint(float x, float y)
    {
        if (float.IsNaN(x) || float.IsInfinity(x) ||
            float.IsNaN(y) || float.IsInfinity(y))
        {
            throw new ArgumentOutOfRangeException(
                "Presentation position components must be finite.");
        }

        X = x;
        Y = y;
    }

    public bool Equals(WreckPresentationPoint other)
    {
        return X.Equals(other.X) && Y.Equals(other.Y);
    }

    public override bool Equals(object obj)
    {
        return obj is WreckPresentationPoint other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(X, Y);
    }
}

public enum WreckVisualRepresentation
{
    Tilemap,
    Prefab,
    SpriteRenderer,
    Effect
}

public sealed class WreckVisualDefinition
{
    public string VisualId { get; }
    public WreckVisualRepresentation Representation { get; }
    public string ResourceKey { get; }

    public WreckVisualDefinition(
        string visualId,
        WreckVisualRepresentation representation,
        string resourceKey)
    {
        if (string.IsNullOrWhiteSpace(visualId))
            throw new ArgumentException("Visual ID is required.", nameof(visualId));
        if (string.IsNullOrWhiteSpace(resourceKey))
            throw new ArgumentException("Resource key is required.", nameof(resourceKey));
        if (!Enum.IsDefined(typeof(WreckVisualRepresentation), representation))
            throw new ArgumentOutOfRangeException(nameof(representation));

        VisualId = visualId.Trim();
        Representation = representation;
        ResourceKey = resourceKey.Trim();
    }
}

public sealed class WreckPresentationObject
{
    public InstanceId InstanceId { get; }
    public string DefinitionId { get; }
    public string VisualId { get; }
    public WreckPresentationPoint LocalPosition { get; }
    public float Rotation { get; }
    public WreckVisualRepresentation Representation { get; }
    public string ResourceKey { get; }
    public bool OccupiesGrid { get; }

    public WreckPresentationObject(
        InstanceId instanceId,
        string definitionId,
        WreckVisualDefinition visual,
        WreckPresentationPoint localPosition,
        float rotation,
        bool occupiesGrid)
    {
        if (!instanceId.IsValid)
            throw new ArgumentException(
                "InstanceId must be valid.",
                nameof(instanceId));
        if (string.IsNullOrWhiteSpace(definitionId))
            throw new ArgumentException("Definition ID is required.", nameof(definitionId));
        VisualDefinitionValid(visual);

        InstanceId = instanceId;
        DefinitionId = definitionId.Trim();
        VisualId = visual.VisualId;
        Representation = visual.Representation;
        ResourceKey = visual.ResourceKey;
        LocalPosition = localPosition;
        Rotation = rotation;
        OccupiesGrid = occupiesGrid;
    }

    private static void VisualDefinitionValid(WreckVisualDefinition visual)
    {
        if (visual == null)
            throw new ArgumentNullException(nameof(visual));
    }
}

public sealed class WreckPresentationSnapshot
{
    private readonly ReadOnlyCollection<WreckPresentationObject> _objects;
    private readonly ReadOnlyCollection<WreckPresentationObject> _environmentObjects;
    private readonly ReadOnlyCollection<WreckPresentationCell> _cells;
    private readonly ReadOnlyCollection<WreckDecorativePresentationData> _decorations;

    public IReadOnlyList<WreckPresentationCell> Cells => _cells;
    public IReadOnlyList<WreckPresentationObject> Objects => _objects;
    public IReadOnlyList<WreckPresentationObject> EnvironmentObjects => _environmentObjects;
    public IReadOnlyList<WreckDecorativePresentationData> Decorations => _decorations;

    public WreckPresentationSnapshot(
        IEnumerable<WreckPresentationCell> cells,
        IEnumerable<WreckPresentationObject> objects,
        IEnumerable<WreckPresentationObject> environmentObjects)
        : this(cells, objects, environmentObjects, Array.Empty<WreckDecorativePresentationData>())
    {
    }

    public WreckPresentationSnapshot(
        IEnumerable<WreckPresentationCell> cells,
        IEnumerable<WreckPresentationObject> objects,
        IEnumerable<WreckPresentationObject> environmentObjects,
        IEnumerable<WreckDecorativePresentationData> decorations)
    {
        if (cells == null)
            throw new ArgumentNullException(nameof(cells));
        if (objects == null)
            throw new ArgumentNullException(nameof(objects));
        if (environmentObjects == null)
            throw new ArgumentNullException(nameof(environmentObjects));
        if (decorations == null)
            throw new ArgumentNullException(nameof(decorations));

        _cells = new List<WreckPresentationCell>(cells).AsReadOnly();
        _objects = new List<WreckPresentationObject>(objects).AsReadOnly();
        _environmentObjects = new List<WreckPresentationObject>(environmentObjects).AsReadOnly();
        _decorations =
            new List<WreckDecorativePresentationData>(decorations).AsReadOnly();
    }
}

public sealed class WreckDecorativePresentationData
{
    public InstanceId InstanceId { get; }
    public WreckPresentationPoint LocalPosition { get; }
    public string VisualId { get; }
    public string ResourceKey { get; }
    public WreckVisualRepresentation Representation { get; }

    public WreckDecorativePresentationData(
        InstanceId instanceId,
        WreckPresentationPoint localPosition,
        WreckVisualDefinition visual)
    {
        if (!instanceId.IsValid)
            throw new ArgumentException(
                "InstanceId must be valid.",
                nameof(instanceId));
        if (visual == null)
            throw new ArgumentNullException(nameof(visual));

        InstanceId = instanceId;
        LocalPosition = localPosition;
        VisualId = visual.VisualId;
        ResourceKey = visual.ResourceKey;
        Representation = visual.Representation;
    }
}

public sealed class WreckVisualIntegrityThreshold
{
    public float MaximumIntegrity { get; }
    public string VisualId { get; }

    public WreckVisualIntegrityThreshold(
        float maximumIntegrity,
        string visualId)
    {
        if (float.IsNaN(maximumIntegrity) ||
            float.IsInfinity(maximumIntegrity) ||
            maximumIntegrity < 0f ||
            maximumIntegrity > 1f)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumIntegrity));
        }
        if (string.IsNullOrWhiteSpace(visualId))
            throw new ArgumentException("Visual ID is required.", nameof(visualId));

        MaximumIntegrity = maximumIntegrity;
        VisualId = visualId.Trim();
    }
}

public sealed class WreckPresentationCell
{
    public GridCoordinates Position { get; }
    public WreckPresentationPoint LocalPosition { get; }
    public string VisualId { get; }
    public string ResourceKey { get; }
    public WreckVisualRepresentation Representation { get; }
    public WreckCell Cell { get; }

    public WreckPresentationCell(
        GridCoordinates position,
        WreckPresentationPoint localPosition,
        WreckVisualDefinition visual,
        WreckCell cell)
    {
        if (visual == null)
            throw new ArgumentNullException(nameof(visual));

        Position = position;
        LocalPosition = localPosition;
        VisualId = visual.VisualId;
        ResourceKey = visual.ResourceKey;
        Representation = visual.Representation;
        Cell = cell;
    }
}
