
/// <summary>
/// Defines the contract for procedurally generating
/// damage on an already generated wreck structure.
/// </summary>
public interface IDamageGenerator
{
    /// <summary>
    /// Generates and applies initial damage to the structure
    /// contained in the generation context.
    /// </summary>
    /// <param name="context">
    /// Context containing the configuration, grid and random streams.
    /// </param>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when context is null.
    /// </exception>
    /// <exception cref="System.InvalidOperationException">
    /// Thrown when damage generation cannot be completed.
    /// </exception>
    /// <summary>
    /// Generators implementing this interface must use
    /// <see cref="GenerationRandomStream.Damage"/> exclusively.
    /// </summary>
    void Generate(WreckGenerationContext context);
}
