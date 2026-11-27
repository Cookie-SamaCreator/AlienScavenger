using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

/// <summary>Immutable runtime content set consumed by the wreck generator.</summary>
public sealed class WreckContentSet
{
    private readonly ReadOnlyDictionary<string, MaterialDefinition> _materials;
    private readonly ReadOnlyDictionary<string, StructuralElementDefinition> _structuralElements;
    private readonly ReadOnlyDictionary<string, PatternDefinition> _patterns;
    private readonly ReadOnlyDictionary<string, ModuleDefinition> _modules;
    private readonly ReadOnlyDictionary<string, EnvironmentElementDefinition> _environmentElements;

    public CivilizationDefinition Civilization { get; }
    public EnvironmentDefinition Environment { get; }
    public IReadOnlyCollection<MaterialDefinition> Materials { get; }
    public IReadOnlyCollection<StructuralElementDefinition> StructuralElements { get; }
    public IReadOnlyCollection<PatternDefinition> Patterns { get; }
    public IReadOnlyCollection<ModuleDefinition> Modules { get; }
    public IReadOnlyCollection<EnvironmentElementDefinition> EnvironmentElements { get; }

    public WreckContentSet(
        CivilizationDefinition civilization,
        EnvironmentDefinition environment,
        IEnumerable<MaterialDefinition> materials,
        IEnumerable<StructuralElementDefinition> structuralElements,
        IEnumerable<PatternDefinition> patterns,
        IEnumerable<ModuleDefinition> modules,
        IEnumerable<EnvironmentElementDefinition> environmentElements)
    {
        Civilization = civilization ?? throw new ArgumentNullException(nameof(civilization));
        Environment = environment ?? throw new ArgumentNullException(nameof(environment));

        _materials = IndexMaterials(materials);
        _structuralElements = IndexStructuralElements(structuralElements);
        _patterns = IndexPatterns(patterns);
        _modules = IndexModules(modules);
        _environmentElements = IndexEnvironmentElements(environmentElements);

        Materials = new ReadOnlyCollection<MaterialDefinition>(new List<MaterialDefinition>(_materials.Values));
        StructuralElements = new ReadOnlyCollection<StructuralElementDefinition>(new List<StructuralElementDefinition>(_structuralElements.Values));
        Patterns = new ReadOnlyCollection<PatternDefinition>(new List<PatternDefinition>(_patterns.Values));
        Modules = new ReadOnlyCollection<ModuleDefinition>(new List<ModuleDefinition>(_modules.Values));
        EnvironmentElements = new ReadOnlyCollection<EnvironmentElementDefinition>(new List<EnvironmentElementDefinition>(_environmentElements.Values));
    }

    public bool TryGetMaterial(string id, out MaterialDefinition definition)
    {
        return _materials.TryGetValue(id ?? string.Empty, out definition);
    }

    public bool TryGetStructuralElement(string id, out StructuralElementDefinition definition)
    {
        return _structuralElements.TryGetValue(id ?? string.Empty, out definition);
    }

    public bool TryGetPattern(string id, out PatternDefinition definition)
    {
        return _patterns.TryGetValue(id ?? string.Empty, out definition);
    }

    public bool TryGetModule(string id, out ModuleDefinition definition)
    {
        return _modules.TryGetValue(id ?? string.Empty, out definition);
    }

    public bool TryGetEnvironmentElement(string id, out EnvironmentElementDefinition definition)
    {
        return _environmentElements.TryGetValue(id ?? string.Empty, out definition);
    }

    private static ReadOnlyDictionary<string, T> Index<T>(
        IEnumerable<T> items,
        Func<T, string> getId,
        string itemName)
        where T : class
    {
        var dictionary = new Dictionary<string, T>(StringComparer.Ordinal);
        if (items != null)
        {
            foreach (T item in items)
            {
                if (item == null)
                    throw new ArgumentException(itemName + " cannot contain nulls.");
                string id = getId(item);
                if (!dictionary.ContainsKey(id))
                    dictionary.Add(id, item);
                else
                    throw new ArgumentException("Duplicate " + itemName + " identifier: " + id);
            }
        }
        return new ReadOnlyDictionary<string, T>(dictionary);
    }

    private static ReadOnlyDictionary<string, MaterialDefinition> IndexMaterials(IEnumerable<MaterialDefinition> items)
    {
        return Index(items, item => item.Id, "material");
    }

    private static ReadOnlyDictionary<string, StructuralElementDefinition> IndexStructuralElements(IEnumerable<StructuralElementDefinition> items)
    {
        return Index(items, item => item.Id, "structural element");
    }

    private static ReadOnlyDictionary<string, PatternDefinition> IndexPatterns(IEnumerable<PatternDefinition> items)
    {
        return Index(items, item => item.Id, "pattern");
    }

    private static ReadOnlyDictionary<string, ModuleDefinition> IndexModules(IEnumerable<ModuleDefinition> items)
    {
        return Index(items, item => item.Id, "module");
    }

    private static ReadOnlyDictionary<string, EnvironmentElementDefinition> IndexEnvironmentElements(IEnumerable<EnvironmentElementDefinition> items)
    {
        return Index(items, item => item.Id, "environment element");
    }
}
