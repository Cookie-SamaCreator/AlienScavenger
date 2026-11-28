using System;

/// <summary>Structured content-definition error that can be converted into a validation issue.</summary>
public sealed class WreckContentDefinitionException : Exception
{
    public string Code { get; }
    public string ContentId { get; }

    public WreckContentDefinitionException(
        string code,
        string message,
        string contentId)
        : base(message)
    {
        Code = code;
        ContentId = contentId;
    }
}
