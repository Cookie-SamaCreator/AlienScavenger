
/// <summary>
/// Defines a civilization-specific module that applies
/// architectural and technological characteristics
/// to an already generated wreck structure.
/// </summary>
public interface ICivilizationModule
{
    /// <summary>
    /// Applies civilization-specific rules and modifications
    /// to the generation context.
    /// </summary>
    /// <param name="context">
    /// Context containing the configuration, grid and random streams.
    /// </param>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when context is null.
    /// </exception>
    /// <exception cref="System.InvalidOperationException">
    /// Thrown when civilization rules cannot be applied.
    /// </exception>
    void Apply(WreckGenerationContext context);
}
