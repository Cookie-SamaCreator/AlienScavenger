using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

/// <summary>Runtime civilization composition formed from reusable content libraries.</summary>
public sealed class CivilizationDefinition
{
    private readonly ReadOnlyCollection<string> _materialLibraries;
    private readonly ReadOnlyCollection<string> _structuralLibraries;
    private readonly ReadOnlyCollection<string> _patternLibraries;
    private readonly ReadOnlyCollection<string> _moduleLibraries;

    public string Id { get; }
    public string DisplayName { get; }
    public CivilizationType CivilizationType { get; }
    public IReadOnlyList<string> MaterialLibraries => _materialLibraries;
    public IReadOnlyList<string> StructuralLibraries => _structuralLibraries;
    public IReadOnlyList<string> PatternLibraries => _patternLibraries;
    public IReadOnlyList<string> ModuleLibraries => _moduleLibraries;
    public TagCollection Tags { get; }

    public CivilizationDefinition(
        string id,
        string displayName,
        CivilizationType civilizationType,
        IEnumerable<string> materialLibraries,
        IEnumerable<string> structuralLibraries,
        IEnumerable<string> patternLibraries,
        IEnumerable<string> moduleLibraries,
        IEnumerable<string> tags)
    {
        Id = MaterialDefinition.ValidateId(id);
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Display name is required.", nameof(displayName));
        if (!Enum.IsDefined(typeof(CivilizationType), civilizationType))
            throw new ArgumentOutOfRangeException(nameof(civilizationType));

        DisplayName = displayName.Trim();
        CivilizationType = civilizationType;
        _materialLibraries = CopyIds(materialLibraries, "materialLibraries");
        _structuralLibraries = CopyIds(structuralLibraries, "structuralLibraries");
        _patternLibraries = CopyIds(patternLibraries, "patternLibraries");
        _moduleLibraries = CopyIds(moduleLibraries, "moduleLibraries");
        Tags = new TagCollection(tags ?? Array.Empty<string>());
    }

    private static ReadOnlyCollection<string> CopyIds(IEnumerable<string> ids, string parameterName)
    {
        var copy = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (ids == null)
            return copy.AsReadOnly();

        foreach (string id in ids)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Trim() != id)
                throw new ArgumentException("Library IDs must be stable and non-empty.", parameterName);
            if (!seen.Add(id))
                throw new WreckContentDefinitionException(
                    "CONTENT_002",
                    "Library IDs cannot be duplicated.",
                    id);
            copy.Add(id);
        }
        return copy.AsReadOnly();
    }
}
