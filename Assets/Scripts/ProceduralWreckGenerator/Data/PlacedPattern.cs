public sealed class PlacedPattern
{
    public string PatternId {get;}

    public GridCoordinates Origin {get;}

    public PatternRotation Rotation {get;}

    public bool WasModified {get;}

    public PlacedPattern(
        string patternId,
        GridCoordinates origin,
        PatternRotation rotation,
        bool wasModified

    )
    {
        PatternId = patternId;
        Origin = origin;
        Rotation = rotation;
        WasModified = wasModified;
    }
}
