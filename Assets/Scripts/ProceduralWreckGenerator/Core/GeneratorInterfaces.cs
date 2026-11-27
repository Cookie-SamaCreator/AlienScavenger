using System.Collections.Generic;
public interface IPatternPlacementSystem
{
    IReadOnlyList<PlacedPattern> PlacePatterns(WreckGenerationContext context, WreckGrid grid);
}