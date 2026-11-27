/// <summary>
/// Defines the contract for generating the main structure
/// of a wreck, such as a ship or an installation.
/// </summary>
public interface IStructureGenerator
{
    /// <summary>
    /// Generates the main structure and writes its data
    /// into the generation context grid.
    /// </summary>
    /// <param name="context">
    /// Context containing the configuration, grid and random streams.
    /// </param>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when context is null.
    /// </exception>
    /// <exception cref="System.InvalidOperationException">
    /// Thrown when the structure cannot be generated.
    /// </exception>
    void Generate(WreckGenerationContext context);
}
