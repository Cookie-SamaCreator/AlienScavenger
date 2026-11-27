using System;

[Serializable]
public sealed class WreckValidationIssue
{
    public WreckValidationSeverity Severity { get; }
    public string Code { get; }
    public string Message { get; }

    public WreckValidationIssue(
        WreckValidationSeverity severity,
        string code,
        string message)
    {
        if (!Enum.IsDefined(typeof(WreckValidationSeverity), severity))
            throw new ArgumentOutOfRangeException(nameof(severity));

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Validation code cannot be empty.", nameof(code));

        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Validation message cannot be empty.", nameof(message));

        Severity = severity;
        Code = code;
        Message = message;
    }
}