using System;

/// <summary>
/// Immutable placement data for an object generated in wreck coordinates.
/// </summary>
[Serializable]
public sealed class GeneratedObject
{
    #region Properties

    /// <summary>Unique identifier for this generated instance.</summary>
    public InstanceId InstanceId { get; }

    /// <summary>Identifier of the object definition used to create this instance.</summary>
    public string DefinitionId { get; }

    /// <summary>
    /// Explicit non-negative grid coordinate of the object's placement area, measured before rotation.
    /// </summary>
    public GridCoordinates Position { get; }

    /// <summary>
    /// Optional unrotated rectangular dimensions. Structural grid placements require a footprint.
    /// </summary>
    public GridSize? Footprint { get; }

    /// <summary>True when this object reserves one or more wreck-grid cells.</summary>
    public bool OccupiesGrid { get; }

    /// <summary>Clockwise rotation, normalized to 0, 90, 180, or 270 degrees.</summary>
    public int Rotation { get; }

    /// <summary>
    /// Optional dimensions after applying <see cref="Rotation"/>. Null means the placement has no rectangular footprint.
    /// </summary>
    public GridSize? RotatedFootprint =>
        Footprint.HasValue && (Rotation == 90 || Rotation == 270)
            ? new GridSize(Footprint.Value.Height, Footprint.Value.Width)
            : Footprint;

    /// <summary>
    /// Optional explicit local spatial position for placements that do not use the wreck grid.
    /// </summary>
    public WreckLocalPosition? LocalPosition { get; }

    #endregion

    #region Construction

    /// <summary>Creates validated, immutable placement data.</summary>
    /// <param name="instanceId">Unique identifier for this generated instance.</param>
    /// <param name="definitionId">Identifier of the object definition.</param>
    /// <param name="position">Lower-left grid coordinate of the placement area.</param>
    /// <param name="footprint">Unrotated dimensions of the placement area.</param>
    /// <param name="rotation">Clockwise rotation in degrees; any multiple of 90 is accepted.</param>
    /// <exception cref="ArgumentException">Thrown when an identifier is blank or the footprint is invalid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the position is negative or rotation is not a quarter-turn.</exception>
    public GeneratedObject(
        InstanceId instanceId,
        string definitionId,
        GridCoordinates position,
        GridSize? footprint,
        int rotation = 0,
        bool occupiesGrid = true)
        : this(instanceId, definitionId, position, footprint, null, rotation, occupiesGrid)
    {
    }

    public GeneratedObject(
        InstanceId instanceId,
        string definitionId,
        WreckLocalPosition localPosition,
        GridSize? footprint,
        int rotation = 0)
        : this(instanceId, definitionId, new GridCoordinates(0, 0), footprint,
            localPosition, rotation, false)
    {
    }

    private GeneratedObject(
        InstanceId instanceId,
        string definitionId,
        GridCoordinates position,
        GridSize? footprint,
        WreckLocalPosition? localPosition,
        int rotation,
        bool occupiesGrid)
    {
        if (!instanceId.IsValid)
            throw new ArgumentException(
                "Instance ID cannot be null, empty, or whitespace.",
                nameof(instanceId));

        if (string.IsNullOrWhiteSpace(definitionId))
            throw new ArgumentException(
                "Definition ID cannot be null, empty, or whitespace.",
                nameof(definitionId));

        if (occupiesGrid &&
            (!footprint.HasValue || !footprint.Value.IsValid))
            throw new ArgumentException(
                "Footprint dimensions must be positive.",
                nameof(footprint));

        if (footprint.HasValue && !footprint.Value.IsValid)
            throw new ArgumentException(
                "Footprint dimensions must be positive when supplied.",
                nameof(footprint));

        if (position.X < 0 || position.Y < 0)
            throw new ArgumentOutOfRangeException(
                nameof(position),
                "Position must be a non-negative grid coordinate.");

        if (rotation % 90 != 0)
            throw new ArgumentOutOfRangeException(
                nameof(rotation),
                "Rotation must be 0, 90, 180, or 270 degrees.");

        int normalizedRotation = ((rotation % 360) + 360) % 360;
        if (normalizedRotation != 0 &&
            normalizedRotation != 90 &&
            normalizedRotation != 180 &&
            normalizedRotation != 270)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rotation),
                "Rotation must be 0, 90, 180, or 270 degrees.");
        }

        InstanceId = instanceId;
        DefinitionId = definitionId.Trim();
        Position = position;
        Footprint = footprint;
        OccupiesGrid = occupiesGrid;
        Rotation = normalizedRotation;
        LocalPosition = localPosition;
    }

    /// <summary>Creates an object placed independently of wreck-grid cells.</summary>
    public static GeneratedObject CreateFloating(
        InstanceId instanceId,
        string definitionId,
        GridCoordinates position)
    {
        return new GeneratedObject(
            instanceId,
            definitionId,
            position,
            null,
            0,
            false);
    }

    public static GeneratedObject CreateFloating(
        InstanceId instanceId,
        string definitionId,
        WreckLocalPosition position,
        GridSize? footprint = null,
        int rotation = 0)
    {
        return new GeneratedObject(
            instanceId,
            definitionId,
            position,
            footprint,
            rotation);
    }

    /// <summary>Creates an environmental placement outside the structural wreck grid.</summary>
    public static GeneratedObject CreateEnvironmental(
        InstanceId instanceId,
        string definitionId,
        GridCoordinates position,
        GridSize? footprint = null,
        int rotation = 0)
    {
        return new GeneratedObject(
            instanceId,
            definitionId,
            position,
            footprint,
            rotation,
            false);
    }

    public static GeneratedObject CreateEnvironmental(
        InstanceId instanceId,
        string definitionId,
        WreckLocalPosition position,
        GridSize? footprint = null,
        int rotation = 0)
    {
        return new GeneratedObject(
            instanceId,
            definitionId,
            position,
            footprint,
            rotation);
    }

    #endregion
}