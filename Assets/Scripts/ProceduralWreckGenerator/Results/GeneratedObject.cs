using System;

/// <summary>
/// Immutable placement data for an object generated on a wreck grid.
/// </summary>
[Serializable]
public sealed class GeneratedObject
{
    #region Properties

    /// <summary>Unique identifier for this generated instance.</summary>
    public string InstanceId { get; }

    /// <summary>Identifier of the object definition used to create this instance.</summary>
    public string DefinitionId { get; }

    /// <summary>
    /// Top-left grid coordinate of the object's placement area, measured before rotation.
    /// </summary>
    public GridCoordinates Position { get; }

    /// <summary>Unrotated dimensions of the object's placement area.</summary>
    public GridSize Footprint { get; }

    /// <summary>Clockwise rotation, normalized to 0, 90, 180, or 270 degrees.</summary>
    public int Rotation { get; }

    /// <summary>Dimensions of the placement area after applying <see cref="Rotation"/>.</summary>
    public GridSize RotatedFootprint =>
        Rotation == 90 || Rotation == 270
            ? new GridSize(Footprint.Height, Footprint.Width)
            : Footprint;

    #endregion

    #region Construction

    /// <summary>Creates validated, immutable placement data.</summary>
    /// <param name="instanceId">Unique identifier for this generated instance.</param>
    /// <param name="definitionId">Identifier of the object definition.</param>
    /// <param name="position">Top-left grid coordinate of the placement area.</param>
    /// <param name="footprint">Unrotated dimensions of the placement area.</param>
    /// <param name="rotation">Clockwise rotation in degrees; any multiple of 90 is accepted.</param>
    /// <exception cref="ArgumentException">Thrown when an identifier is blank or the footprint is invalid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the position is negative or rotation is not a quarter-turn.</exception>
    public GeneratedObject(
        string instanceId,
        string definitionId,
        GridCoordinates position,
        GridSize footprint,
        int rotation = 0)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
            throw new ArgumentException(
                "Instance ID cannot be null, empty, or whitespace.",
                nameof(instanceId));

        if (string.IsNullOrWhiteSpace(definitionId))
            throw new ArgumentException(
                "Definition ID cannot be null, empty, or whitespace.",
                nameof(definitionId));

        if (!footprint.IsValid)
            throw new ArgumentException(
                "Footprint dimensions must be positive.",
                nameof(footprint));

        if (position.X < 0 || position.Y < 0)
            throw new ArgumentOutOfRangeException(
                nameof(position),
                "Position must be a non-negative top-left grid coordinate.");

        if (rotation % 90 != 0)
            throw new ArgumentOutOfRangeException(
                nameof(rotation),
                "Rotation must be a multiple of 90 degrees.");

        InstanceId = instanceId;
        DefinitionId = definitionId;
        Position = position;
        Footprint = footprint;

        // Normalize negative and full-turn rotations to the canonical range [0, 360).
        Rotation = ((rotation % 360) + 360) % 360;
    }

    #endregion
}