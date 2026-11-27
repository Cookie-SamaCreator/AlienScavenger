
using System;
using System.Collections.Generic;

/// <summary>
/// Orchestrates all registered rules used to validate
/// the consistency of a generated wreck grid.
/// </summary>
public sealed class WreckGridValidator : IWreckGridValidator
{
    private readonly IWreckGridValidationRule[] _rules;

    /// <summary>
    /// Creates a validator with the default validation rules.
    /// </summary>
    public WreckGridValidator()
        : this(new IWreckGridValidationRule[]
        {
            new GridDataValidationRule(),
            new GridConnectivityValidationRule(),
            new GridDamageValidationRule()
        })
    {
    }

    /// <summary>
    /// Creates a validator with a custom collection of validation rules.
    /// </summary>
    /// <param name="rules">
    /// Rules executed during validation.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when rules is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the collection contains null entries.
    /// </exception>
    public WreckGridValidator(
        IEnumerable<IWreckGridValidationRule> rules)
    {
        if (rules == null)
            throw new ArgumentNullException(nameof(rules));

        List<IWreckGridValidationRule> copiedRules =
            new(rules);

        for (int i = 0; i < copiedRules.Count; i++)
        {
            if (copiedRules[i] == null)
            {
                throw new ArgumentException(
                    "Validation rules cannot contain null entries.",
                    nameof(rules));
            }
        }

        _rules = copiedRules.ToArray();
    }

    /// <summary>
    /// Validates the generation context using all registered rules.
    /// </summary>
    /// <param name="context">
    /// Context containing the generated grid and generation data.
    /// </param>
    /// <returns>
    /// A consolidated validation result.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when context is null.
    /// </exception>
    public WreckValidationResult Validate(
        WreckGenerationContext context)
    {
        if (context == null)
            throw new ArgumentNullException(nameof(context));

        List<WreckValidationIssue> issues =
            new();

        for (int i = 0; i < _rules.Length; i++)
        {
            _rules[i].Validate(context, issues);
        }

        return new WreckValidationResult(issues);
    }
}


/*

WreckGenerationContext context =
    new WreckGenerationContext(config);

IWreckGridValidator validator =
    new WreckGridValidator();

WreckValidationResult result =
    validator.Validate(context);

if (!result.IsValid)
{
    foreach (WreckValidationIssue issue in result.Issues)
    {
        UnityEngine.Debug.LogError(
            $"[{issue.Code}] {issue.Message}");
    }
}

foreach (WreckValidationIssue issue in result.Issues)
{
    if (issue.Severity == WreckValidationSeverity.Error)
    {
        UnityEngine.Debug.LogError(
            $"[{issue.Code}] {issue.Message}");
    }
    else
    {
        UnityEngine.Debug.LogWarning(
            $"[{issue.Code}] {issue.Message}");
    }
}

*/