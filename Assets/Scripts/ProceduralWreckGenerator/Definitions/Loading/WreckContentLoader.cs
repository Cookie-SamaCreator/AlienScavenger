using System;
using System.Collections.Generic;

/// <summary>
/// Converts explicitly supplied Unity content assets into a validated runtime content set.
/// It performs no asset discovery and does not consume any random-number stream.
/// </summary>
public sealed class WreckContentLoader
{
    private readonly WreckContentValidator _validator;

    public WreckContentLoader()
    {
        _validator = new WreckContentValidator();
    }

    public WreckContentLoadResult Load(
        CivilizationDefinitionSO civilizationAsset,
        EnvironmentDefinitionSO environmentAsset)
    {
        if (civilizationAsset == null)
            throw new ArgumentNullException(nameof(civilizationAsset));
        if (environmentAsset == null)
            throw new ArgumentNullException(nameof(environmentAsset));

        var issues = new List<WreckContentValidationIssue>();
        CivilizationDefinition civilization = null;
        EnvironmentDefinition environment = null;
        var materials = new List<MaterialDefinition>();
        var structuralElements = new List<StructuralElementDefinition>();
        var patterns = new List<PatternDefinition>();
        var modules = new List<ModuleDefinition>();
        var environmentElements = new List<EnvironmentElementDefinition>();

        try
        {
            civilization = civilizationAsset.ToRuntime();
        }
         catch (WreckContentDefinitionException exception)
        {
            AddIssue(issues, exception.Code, exception.Message, exception.ContentId);
        }
        catch (ArgumentException exception)
        {
            AddIssue(issues, "CONTENT_001", exception.Message, civilizationAsset.Id);
        }

        try
        {
            environment = environmentAsset.ToRuntime();
        }
        catch (Exception exception)
        {
            if (exception is ArgumentException || exception is InvalidOperationException)
                AddIssue(issues, "CONTENT_004", exception.Message, environmentAsset.Id);
            else
                throw;
        }

        LoadMaterialLibraries(civilizationAsset.MaterialLibraries, materials, issues);
        LoadStructuralLibraries(civilizationAsset.StructuralLibraries, structuralElements, issues);
        LoadPatternLibraries(civilizationAsset.PatternLibraries, patterns, issues);
        LoadModuleLibraries(civilizationAsset.ModuleLibraries, modules, issues);
        LoadEnvironmentElements(environmentAsset.EnvironmentElementLibrary, environmentElements, issues);

        WreckContentValidationResult validation =
            _validator.Validate(
                civilization,
                environment,
                materials,
                structuralElements,
                patterns,
                modules,
                environmentElements);

        var allIssues = new List<WreckContentValidationIssue>(issues);
        foreach (WreckContentValidationIssue issue in validation.Issues)
            allIssues.Add(issue);

        var combinedValidation = new WreckContentValidationResult(allIssues);
        if (!combinedValidation.IsValid)
            return new WreckContentLoadResult(null, combinedValidation);

        var contentSet = new WreckContentSet(
            civilization,
            environment,
            materials,
            structuralElements,
            patterns,
            modules,
            environmentElements);

        return new WreckContentLoadResult(contentSet, combinedValidation);
    }

    private static void LoadMaterialLibraries(
        IReadOnlyList<MaterialLibrarySO> libraries,
        List<MaterialDefinition> output,
        List<WreckContentValidationIssue> issues)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (libraries == null)
            return;

        foreach (MaterialLibrarySO library in libraries)
        {
            if (library == null)
            {
                AddIssue(issues, "CONTENT_003", "Material library reference is null.", null);
                continue;
            }
            if (!ValidateLibraryId(library.Id))
            {
                AddIssue(issues, "CONTENT_001", "Material library identifier is absent or invalid.", library.Id);
                continue;
            }

            foreach (MaterialDefinitionSO definition in library.Definitions)
            {
                if (definition == null)
                {
                    AddIssue(issues, "CONTENT_003", "Material library contains a null reference.", library.Id);
                    continue;
                }
                try
                {
                    MaterialDefinition runtime = definition.ToRuntime();
                    if (!ids.Add(runtime.Id))
                        AddIssue(issues, "CONTENT_002", "Duplicate material identifier.", runtime.Id);
                    else
                        output.Add(runtime);
                }
                catch (Exception exception)
                {
                    if (exception is ArgumentException)
                        AddIssue(issues, "CONTENT_001", exception.Message, definition.Id);
                    else
                        throw;
                }
            }
        }
    }

    private static void LoadStructuralLibraries(
        IReadOnlyList<StructuralLibrarySO> libraries,
        List<StructuralElementDefinition> output,
        List<WreckContentValidationIssue> issues)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (libraries == null)
            return;

        foreach (StructuralLibrarySO library in libraries)
        {
            if (library == null)
            {
                AddIssue(issues, "CONTENT_003", "Structural library reference is null.", null);
                continue;
            }

            foreach (StructuralElementDefinitionSO definition in library.Definitions)
            {
                if (definition == null)
                {
                    AddIssue(issues, "CONTENT_003", "Structural library contains a null reference.", library.Id);
                    continue;
                }
                try
                {
                    StructuralElementDefinition runtime = definition.ToRuntime();
                    if (!ids.Add(runtime.Id))
                        AddIssue(issues, "CONTENT_002", "Duplicate structural element identifier.", runtime.Id);
                    else
                        output.Add(runtime);
                }
                catch (Exception exception)
                {
                    if (exception is ArgumentException || exception is InvalidOperationException)
                        AddIssue(issues, "CONTENT_001", exception.Message, definition.Id);
                    else
                        throw;
                }
            }
        }
    }

    private static void LoadPatternLibraries(
        IReadOnlyList<PatternLibrarySO> libraries,
        List<PatternDefinition> output,
        List<WreckContentValidationIssue> issues)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (libraries == null)
            return;

        foreach (PatternLibrarySO library in libraries)
        {
            if (library == null)
            {
                AddIssue(issues, "CONTENT_003", "Pattern library reference is null.", null);
                continue;
            }

            foreach (PatternDefinitionSO definition in library.Definitions)
            {
                if (definition == null)
                {
                    AddIssue(issues, "CONTENT_003", "Pattern library contains a null reference.", library.Id);
                    continue;
                }
                try
                {
                    PatternDefinition runtime = definition.ToRuntime();
                    if (!ids.Add(runtime.Id))
                        AddIssue(issues, "CONTENT_002", "Duplicate pattern identifier.", runtime.Id);
                    else
                        output.Add(runtime);
                }
                catch (Exception exception)
                {
                    if (exception is WreckContentDefinitionException contentException)
                        AddIssue(
                            issues,
                            contentException.Code,
                            contentException.Message,
                            contentException.ContentId);
                    else if (exception is ArgumentException || exception is InvalidOperationException)
                        AddIssue(issues, "CONTENT_001", exception.Message, definition.Id);
                    else
                        throw;
                }
            }
        }
    }

    private static void LoadModuleLibraries(
        IReadOnlyList<ModuleLibrarySO> libraries,
        List<ModuleDefinition> output,
        List<WreckContentValidationIssue> issues)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (libraries == null)
            return;

        foreach (ModuleLibrarySO library in libraries)
        {
            if (library == null)
            {
                AddIssue(issues, "CONTENT_003", "Module library reference is null.", null);
                continue;
            }

            foreach (ModuleDefinitionSO definition in library.Definitions)
            {
                if (definition == null)
                {
                    AddIssue(issues, "CONTENT_003", "Module library contains a null reference.", library.Id);
                    continue;
                }
                try
                {
                    ModuleDefinition runtime = definition.ToRuntime();
                    if (!ids.Add(runtime.Id))
                        AddIssue(issues, "CONTENT_002", "Duplicate module identifier.", runtime.Id);
                    else
                        output.Add(runtime);
                }
                catch (ArgumentException exception)
                {
                    AddIssue(issues, "CONTENT_001", exception.Message, definition.Id);
                }
            }
        }
    }

    private static void LoadEnvironmentElements(
        EnvironmentElementLibrarySO library,
        List<EnvironmentElementDefinition> output,
        List<WreckContentValidationIssue> issues)
    {
        if (library == null)
        {
            AddIssue(issues, "CONTENT_008", "Environment element library is missing.", null);
            return;
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (EnvironmentElementDefinitionSO definition in library.Definitions)
        {
            if (definition == null)
            {
                AddIssue(issues, "CONTENT_003", "Environment element library contains a null reference.", library.Id);
                continue;
            }
            try
            {
                EnvironmentElementDefinition runtime = definition.ToRuntime();
                if (!ids.Add(runtime.Id))
                    AddIssue(issues, "CONTENT_002", "Duplicate environment element identifier.", runtime.Id);
                else
                    output.Add(runtime);
            }
            catch (ArgumentException exception)
            {
                AddIssue(issues, "CONTENT_001", exception.Message, definition.Id);
            }
        }
    }

    private static bool ValidateLibraryId(string id)
    {
        return !string.IsNullOrWhiteSpace(id) && id.Trim() == id;
    }

    private static void AddIssue(
        List<WreckContentValidationIssue> issues,
        string code,
        string message,
        string contentId)
    {
        issues.Add(new WreckContentValidationIssue(
            WreckContentValidationSeverity.Error,
            code,
            message,
            contentId));
    }
}
