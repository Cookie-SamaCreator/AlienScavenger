
/// <summary>
/// Defines the contract for placing generated objects
/// within an already generated wreck structure.
/// </summary>
public interface IObjectPlacementSystem
{
    /// <summary>
    /// Selects and places objects according to their definitions,
    /// footprints and placement constraints.
    /// Successfully placed objects are registered in the
    /// generation context.
    /// </summary>
    /// <param name="context">
    /// Context containing the configuration, grid and random streams.
    /// </param>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when context is null.
    /// </exception>
    /// <exception cref="System.InvalidOperationException">
    /// Thrown when the placement process cannot be completed.
    /// </exception>
    void Place(WreckGenerationContext context);
}
