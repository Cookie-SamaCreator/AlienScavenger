public class HumanCivilizationModule : ICivilizationModule
{
    public void Apply(WreckGenerationContext context)
    {
        if (context == null)
            throw new System.ArgumentNullException(nameof(context));
    }
}