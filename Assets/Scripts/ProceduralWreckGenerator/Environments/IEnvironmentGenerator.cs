
/// <summary>
/// Defines the contract for procedurally generating
/// the environment surrounding or supporting a wreck.
/// </summary>
public interface IEnvironmentGenerator
{
    void Prepare(WreckGenerationContext context);
    /// <summary>
    /// Generates environmental data using the generation context.
    /// </summary>
    /// <param name="context">
    /// Context containing the configuration, grid and random streams.
    /// </param>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when context is null.
    /// </exception>
    /// <exception cref="System.InvalidOperationException">
    /// Thrown when environment generation cannot be completed.
    /// </exception>
    void Generate(WreckGenerationContext context);

    void Finalize(WreckGenerationContext context);
}
