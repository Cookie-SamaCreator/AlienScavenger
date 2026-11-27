/// <summary>One structured issue found while validating wreck content.</summary>
public sealed class WreckContentValidationIssue
{
    public WreckContentValidationSeverity Severity { get; }
    public string Code { get; }
    public string Message { get; }
    public string ContentId { get; }

    public WreckContentValidationIssue(
        WreckContentValidationSeverity severity,
        string code,
        string message,
        string contentId = null)
    {
        Severity = severity;
        Code = code;
        Message = message;
        ContentId = contentId;
    }
}
