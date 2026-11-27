using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public sealed class WreckValidationResult
{
    private readonly ReadOnlyCollection<WreckValidationIssue> _issues;

    public IReadOnlyList<WreckValidationIssue> Issues => _issues;

    public bool IsValid { get; }

    public int ErrorCount { get; }
    public int WarningCount { get; }

    public WreckValidationResult(IEnumerable<WreckValidationIssue> issues)
    {
        if (issues == null)
            throw new ArgumentNullException(nameof(issues));

        List<WreckValidationIssue> copiedIssues =
            new(issues);

        int errorCount = 0;
        int warningCount = 0;

        for (int i = 0; i < copiedIssues.Count; i++)
        {
            WreckValidationIssue issue = copiedIssues[i] ?? throw new ArgumentException(
                    "Validation issues cannot contain null entries.",
                    nameof(issues));
            if (issue.Severity == WreckValidationSeverity.Error)
                errorCount++;
            else
                warningCount++;
        }

        _issues = copiedIssues.AsReadOnly();

        ErrorCount = errorCount;
        WarningCount = warningCount;
        IsValid = errorCount == 0;
    }
}