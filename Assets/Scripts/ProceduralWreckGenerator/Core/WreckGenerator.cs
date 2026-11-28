/// <summary>
/// Entry point for wreck generation. The generation pipeline is not yet available;
/// completed contexts can still be converted to snapshots with <see cref="CreateSnapshot"/>.
/// </summary>
public class WreckGenerator : IWreckGenerator
{
    /// <summary>
    /// Generation is unavailable until the concrete pipeline is implemented.
    /// </summary>
    /// <exception cref="System.NotSupportedException">
    /// The complete generation pipeline is not implemented.
    /// </exception>
    public WreckGenerationResult Generate(WreckGenerationConfig config)
    {
        if (config == null)
            throw new System.ArgumentNullException(nameof(config));

        throw new System.NotSupportedException(
            "The complete wreck-generation pipeline is not implemented. " +
            "Use CreateSnapshot with a completed generation context.");
    }

    /// <summary>
    /// Creates a snapshot from a context whose generation phases are complete
    /// and whose data passes grid validation.
    /// </summary>
    public static WreckGenerationResult CreateSnapshot(
        WreckGenerationContext context)
    {
        if (context == null)
            throw new System.ArgumentNullException(nameof(context));

        if (!context.IsGenerationComplete)
        {
            throw new System.InvalidOperationException(
                "Cannot create a snapshot from an incomplete generation context.");
        }

        WreckValidationResult validation =
            new WreckGridValidator().Validate(context);

        if (!validation.IsValid)
        {
            throw new System.InvalidOperationException(
                "Generation context is invalid.");
        }

        return new WreckGenerationResult(
            context.Config,
            context.Grid,
            context.GeneratedObjects,
            context.Environment.Obstacles);
    }
}
