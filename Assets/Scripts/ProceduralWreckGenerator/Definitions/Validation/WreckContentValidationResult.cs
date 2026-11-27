using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

/// <summary>Immutable aggregate result of wreck content validation.</summary>
public sealed class WreckContentValidationResult
{
    private readonly ReadOnlyCollection<WreckContentValidationIssue> _issues;

    public IReadOnlyList<WreckContentValidationIssue> Issues => _issues;
    public bool IsValid => ErrorCount == 0;
    public int ErrorCount { get; }
    public int WarningCount { get; }

    public WreckContentValidationResult(IEnumerable<WreckContentValidationIssue> issues)
    {
        var copy = new List<WreckContentValidationIssue>();
        int errors = 0;
        int warnings = 0;

        if (issues != null)
        {
            foreach (WreckContentValidationIssue issue in issues)
            {
                if (issue == null)
                    throw new ArgumentException("Validation issues cannot contain nulls.", nameof(issues));
                copy.Add(issue);
                if (issue.Severity == WreckContentValidationSeverity.Error)
                    errors++;
                else
                    warnings++;
            }
        }

        _issues = copy.AsReadOnly();
        ErrorCount = errors;
        WarningCount = warnings;
    }
}
