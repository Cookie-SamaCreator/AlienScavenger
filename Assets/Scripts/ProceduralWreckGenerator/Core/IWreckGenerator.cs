
/// <summary>
/// Defines the entry point for the complete wreck generation pipeline.
/// </summary>
public interface IWreckGenerator
{
    /// <summary>
    /// Generates a wreck using the provided configuration.
    /// </summary>
    /// <param name="config">Configuration used for generation.</param>
    /// <returns>A validated generation result.</returns>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when config is null.
    /// </exception>
    /// <exception cref="System.InvalidOperationException">
    /// Thrown when generation cannot produce a valid result.
    /// </exception>
    WreckGenerationResult Generate(WreckGenerationConfig config);
}
