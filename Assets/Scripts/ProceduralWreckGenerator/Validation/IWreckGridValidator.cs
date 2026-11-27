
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


/// <summary>
/// Defines the severity of a generation validation issue.
/// </summary>
public enum WreckValidationSeverity
{
    Warning = 0,
    Error
}

// TODO : Add Error codes likes GRID_INVALID_SIZE or CELL_INVALID_INTEGRITY
// + Create specialized validators (grid, structure, objects, Environment)