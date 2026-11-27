/// <summary>Explicit loading outcome for Unity ScriptableObject content.</summary>
public sealed class WreckContentLoadResult
{
    public bool IsSuccess { get; }
    public WreckContentSet ContentSet { get; }
    public WreckContentValidationResult Validation { get; }

    public WreckContentLoadResult(
        WreckContentSet contentSet,
        WreckContentValidationResult validation)
    {
        ContentSet = contentSet;
        Validation = validation;
        IsSuccess = contentSet != null &&
                    validation != null &&
                    validation.IsValid;
    }
}
