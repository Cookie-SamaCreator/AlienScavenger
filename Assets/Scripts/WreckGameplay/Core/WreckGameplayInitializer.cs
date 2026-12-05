using System;

public sealed class WreckGameplayInitializer
{
    private readonly WreckGameplayProfileLibrary _profiles;

    public WreckGameplayInitializer(
        WreckGameplayProfileLibrary profiles)
    {
        _profiles = profiles ??
            throw new ArgumentNullException(nameof(profiles));
    }

    public WreckGameplayWorld Initialize(
        string worldId,
        WreckGenerationResult snapshot)
    {
        if (snapshot == null)
            throw new ArgumentNullException(nameof(snapshot));
        return new WreckGameplayWorld(worldId, snapshot, _profiles);
    }
}
