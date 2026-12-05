using System;
using System.Collections.Generic;

public sealed class WreckVisualLibrary
{
    private readonly Dictionary<string, WreckVisualDefinition> _visuals;
    private readonly Dictionary<string, WreckVisualDefinition> _contextMappings;

    public WreckVisualLibrary(
        IEnumerable<WreckVisualDefinition> visuals,
        IEnumerable<WreckVisualMapping> mappings)
    {
        if (visuals == null)
            throw new ArgumentNullException(nameof(visuals));
        if (mappings == null)
            throw new ArgumentNullException(nameof(mappings));

        _visuals = new Dictionary<string, WreckVisualDefinition>(StringComparer.Ordinal);
        foreach (WreckVisualDefinition visual in visuals)
        {
            if (visual == null)
                throw new ArgumentException("Visual definitions cannot contain null entries.");
            if (!_visuals.TryAdd(visual.VisualId, visual))
                throw new ArgumentException($"Duplicate visual ID '{visual.VisualId}'.");
        }

        _contextMappings =
            new Dictionary<string, WreckVisualDefinition>(StringComparer.Ordinal);
        foreach (WreckVisualMapping mapping in mappings)
        {
            if (mapping == null)
                throw new ArgumentException("Visual mappings cannot contain null entries.");
            if (!_visuals.TryGetValue(mapping.VisualId, out WreckVisualDefinition visual))
                throw new ArgumentException(
                    $"Visual mapping '{mapping.Key}' references missing visual '{mapping.VisualId}'.");
            if (!_contextMappings.TryAdd(mapping.Key, visual))
                throw new ArgumentException(
                    $"Duplicate visual mapping for '{mapping.Key}'.");
        }
    }

    public bool TryResolve(string definitionId, out WreckVisualDefinition visual)
    {
        if (string.IsNullOrWhiteSpace(definitionId))
            throw new ArgumentException("Definition ID is required.", nameof(definitionId));
        return _contextMappings.TryGetValue(definitionId.Trim(), out visual);
    }

    public WreckVisualDefinition ResolveRequired(string definitionId)
    {
        if (!TryResolve(definitionId, out WreckVisualDefinition visual))
        {
            throw new InvalidOperationException(
                $"Missing required visual mapping for DefinitionId '{definitionId}'.");
        }

        return visual;
    }
}

public sealed class WreckVisualMapping
{
    public string Key { get; }
    public string VisualId { get; }

    public WreckVisualMapping(string definitionId, string visualId)
    {
        if (string.IsNullOrWhiteSpace(definitionId))
            throw new ArgumentException("Definition ID is required.", nameof(definitionId));
        if (string.IsNullOrWhiteSpace(visualId))
            throw new ArgumentException("Visual ID is required.", nameof(visualId));

        Key = definitionId.Trim();
        VisualId = visualId.Trim();
    }
}
