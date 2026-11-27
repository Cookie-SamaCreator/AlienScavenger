
/// <summary>
/// Defines the contract for validating the consistency
/// of a generated wreck before producing the final result.
/// </summary>
public interface IWreckGridValidator
{
    /// <summary>
    /// Validates the generation context without modifying it.
    /// </summary>
    /// <param name="context">
    /// Context containing the generated grid and generation data.
    /// </param>
    /// <returns>
    /// A validation result containing errors and warnings.
    /// </returns>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when context is null.
    /// </exception>
    WreckValidationResult Validate(WreckGenerationContext context);
}
