
/// <summary>
/// Defines the contract for an individual rule used
/// to validate the consistency of a wreck generation context.
/// </summary>
public interface IWreckGridValidationRule
{
    /// <summary>
    /// Evaluates the generation context and reports
    /// any detected validation issues.
    /// </summary>
    /// <param name="context">
    /// Context containing the generated grid and generation data.
    /// </param>
    /// <param name="issues">
    /// Collection receiving the validation issues detected by this rule.
    /// </param>
    /// <exception cref="System.ArgumentNullException">
    /// Thrown when context or issues is null.
    /// </exception>
    void Validate(
        WreckGenerationContext context,
        System.Collections.Generic.ICollection<WreckValidationIssue> issues);
}
