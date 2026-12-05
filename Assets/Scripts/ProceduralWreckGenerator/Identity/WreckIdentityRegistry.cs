using System;
using System.Collections.Generic;

public sealed class WreckIdentityRegistry
{
    private readonly Dictionary<string, InstanceId> _logicalKeys;
    private readonly Dictionary<InstanceId, WreckCanonicalIdentity> _instanceIds;

    public WreckIdentityRegistry()
    {
        _logicalKeys =
            new Dictionary<string, InstanceId>(StringComparer.Ordinal);
        _instanceIds =
            new Dictionary<InstanceId, WreckCanonicalIdentity>();
    }

    public InstanceId Register(
        string logicalKey,
        WreckCanonicalIdentity canonicalIdentity,
        InstanceId instanceId)
    {
        if (string.IsNullOrWhiteSpace(logicalKey))
            throw new ArgumentException(
                "Logical key is required.",
                nameof(logicalKey));
        if (canonicalIdentity == null)
            throw new ArgumentNullException(nameof(canonicalIdentity));
        if (!instanceId.IsValid)
            throw new ArgumentException(
                "InstanceId must be initialized with a valid serialized value.",
                nameof(instanceId));

        InstanceId expectedInstanceId =
            InstanceId.FromCanonicalIdentity(canonicalIdentity);
        if (expectedInstanceId != instanceId)
        {
            throw new InvalidOperationException(
                $"Provided InstanceId '{instanceId}' does not match the SHA-256 identity canonical identity '{expectedInstanceId}'.");
        }

        string normalizedKey =
            logicalKey.Trim().Normalize(
                System.Text.NormalizationForm.FormC);
        string canonicalLogicalKey =
            canonicalIdentity.LogicalKey.Trim().Normalize(
                System.Text.NormalizationForm.FormC);
        if (!StringComparer.Ordinal.Equals(
                normalizedKey,
                canonicalLogicalKey))
        {
            throw new InvalidOperationException(
                $"Logical key '{normalizedKey}' does not match canonical logical key '{canonicalLogicalKey}'.");
        }

        if (_logicalKeys.TryGetValue(normalizedKey, out InstanceId existingId))
        {
            if (existingId == instanceId)
            {
                throw new InvalidOperationException(
                    $"Duplicate logical key '{normalizedKey}' was used for the already registered InstanceId '{instanceId}'.");
            }

            throw new InvalidOperationException(
                $"Duplicate logical key '{normalizedKey}' was used for a second object.");
        }

        if (_instanceIds.TryGetValue(
                instanceId,
                out WreckCanonicalIdentity existingCanonical))
        {
            if (!StringComparer.Ordinal.Equals(
                    existingCanonical.CanonicalText,
                    canonicalIdentity.CanonicalText))
            {
                throw new InvalidOperationException(
                    $"SHA-256 collision detected: InstanceId '{instanceId}' belongs to two distinct canonical identities.");
            }

            throw new InvalidOperationException(
                $"InstanceId '{instanceId}' is already registered.");
        }

        _logicalKeys.Add(normalizedKey, instanceId);
        _instanceIds.Add(instanceId, canonicalIdentity);
        return instanceId;
    }

    public bool TryGetInstanceId(
        string logicalKey,
        out InstanceId instanceId)
    {
        if (string.IsNullOrWhiteSpace(logicalKey))
        {
            instanceId = default;
            return false;
        }

        return _logicalKeys.TryGetValue(
            logicalKey.Trim().Normalize(
                System.Text.NormalizationForm.FormC),
            out instanceId);
    }
}
