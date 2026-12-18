using System;
using System.Collections.Generic;

/// <summary>Validates runtime content references and values independently of ScriptableObjects.</summary>
public sealed class WreckContentValidator
{
    public WreckContentValidationResult Validate(
        CivilizationDefinition civilization,
        EnvironmentDefinition environment,
        IEnumerable<MaterialDefinition> materials,
        IEnumerable<StructuralElementDefinition> structuralElements,
        IEnumerable<PatternDefinition> patterns,
        IEnumerable<ModuleDefinition> modules,
        IEnumerable<EnvironmentElementDefinition> environmentElements,
        bool allowEmptyModules = false)
    {
        var issues = new List<WreckContentValidationIssue>();

        if (civilization == null)
            AddError(issues, "CONTENT_001", "Civilization definition is missing.", null);
        if (environment == null)
            AddError(issues, "CONTENT_001", "Environment definition is missing.", null);

        ValidateMaterials(materials, issues);
        ValidateStructuralElements(structuralElements, materials, issues);
        ValidatePatterns(patterns, materials, structuralElements, issues);
        ValidateModules(modules, issues, allowEmptyModules);
        ValidateEnvironmentElements(environmentElements, issues);

        if (civilization != null)
        {
            ValidateCivilizationLibraries(civilization, issues);
            if (civilization.CivilizationType == CivilizationType.Hybrid)
                AddWarning(issues, "CONTENT_010", "Hybrid civilization composition requires specialized future rules.", civilization.Id);
        }

        if (environment != null)
        {
            if (environment.AllowedStructures.Count == 0)
                AddError(issues, "CONTENT_011", "Environment does not allow any structure.", environment.Id);

            ValidateEnvironmentSettings(environment, issues);
        }

        return new WreckContentValidationResult(issues);
    }

    private static void ValidateMaterials(IEnumerable<MaterialDefinition> items, List<WreckContentValidationIssue> issues)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (items == null)
        {
            AddError(issues, "CONTENT_008", "Material library is empty or unavailable.", null);
            return;
        }

        int count = 0;
        foreach (MaterialDefinition item in items)
        {
            count++;
            if (item == null)
            {
                AddError(issues, "CONTENT_001", "Material definition is null.", null);
                continue;
            }
            if (!ValidateId(item.Id))
                AddError(issues, "CONTENT_001", "Material identifier is absent or invalid.", item.Id);
            else if (!ids.Add(item.Id))
                AddError(issues, "CONTENT_002", "Duplicate material identifier.", item.Id);
        }
        if (count == 0)
            AddError(issues, "CONTENT_008", "Material library is empty.", null);
    }

    private static void ValidateStructuralElements(
        IEnumerable<StructuralElementDefinition> items,
        IEnumerable<MaterialDefinition> materials,
        List<WreckContentValidationIssue> issues)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var materialIds = CollectMaterialIds(materials);
        if (items == null)
        {
            AddError(issues, "CONTENT_008", "Structural library is empty or unavailable.", null);
            return;
        }

        int count = 0;
        foreach (StructuralElementDefinition item in items)
        {
            count++;
            if (item == null)
                continue;
            if (!ValidateId(item.Id))
                AddError(issues, "CONTENT_001", "Structural element identifier is absent or invalid.", item.Id);
            else if (!ids.Add(item.Id))
                AddError(issues, "CONTENT_002", "Duplicate structural element identifier.", item.Id);

            if (!item.Footprint.IsValid)
                AddError(issues, "CONTENT_005", "Structural element footprint is invalid.", item.Id);
            if (float.IsNaN(item.StructuralStrength) || float.IsInfinity(item.StructuralStrength) || item.StructuralStrength <= 0f)
                AddError(issues, "CONTENT_004", "Structural strength must be finite and positive.", item.Id);
            if (!ValidateRotations(item.AllowedRotations))
                AddError(issues, "CONTENT_009", "Structural element has invalid rotations.", item.Id);
            if (!materialIds.Contains(item.DefaultMaterialId))
                AddError(issues, "CONTENT_003", "Structural element references an unknown material.", item.Id);
        }
        if (count == 0)
            AddError(issues, "CONTENT_008", "Structural library is empty.", null);
    }

    private static void ValidatePatterns(
        IEnumerable<PatternDefinition> items,
        IEnumerable<MaterialDefinition> materials,
        IEnumerable<StructuralElementDefinition> structuralElements,
        List<WreckContentValidationIssue> issues)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var materialIds = CollectMaterialIds(materials);
        var structuralElementIds = CollectStructuralElementIds(structuralElements);
        if (items == null)
        {
            AddError(issues, "CONTENT_008", "Pattern library is empty or unavailable.", null);
            return;
        }

        int count = 0;
        foreach (PatternDefinition item in items)
        {
            count++;
            if (item == null)
                continue;
            if (!ValidateId(item.Id))
                AddError(issues, "CONTENT_001", "Pattern identifier is absent or invalid.", item.Id);
            else if (!ids.Add(item.Id))
                AddError(issues, "CONTENT_002", "Duplicate pattern identifier.", item.Id);

            if (item.Width <= 0 || item.Height <= 0)
                AddError(issues, "CONTENT_005", "Pattern dimensions must be positive.", item.Id);
            if (float.IsNaN(item.SelectionWeight) || float.IsInfinity(item.SelectionWeight) || item.SelectionWeight <= 0f)
                AddError(issues, "CONTENT_004", "Pattern selection weight must be finite and positive.", item.Id);
            if (!ValidateRotations(item.AllowedRotations))
                AddError(issues, "CONTENT_009", "Pattern has invalid rotations.", item.Id);

            var coordinates = new HashSet<long>();
            foreach (PatternCellDefinition cell in item.Cells)
            {
                long coordinate = ((long)cell.Y << 32) | (uint)cell.X;
                if (!coordinates.Add(coordinate))
                    AddError(issues, "CONTENT_012", "Pattern contains duplicate coordinates.", item.Id);
                if (cell.X < 0 || cell.X >= item.Width || cell.Y < 0 || cell.Y >= item.Height)
                    AddError(issues, "CONTENT_006", "Pattern contains a cell outside its bounds.", item.Id);
                if (cell.Type == CellType.Empty || !Enum.IsDefined(typeof(CellType), cell.Type))
                    AddError(issues, "CONTENT_007", "Pattern contains an invalid or empty cell type.", item.Id);
                if (!materialIds.Contains(cell.MaterialId))
                    AddError(issues, "CONTENT_003", "Pattern cell references an unknown material.", item.Id);
                if (!string.IsNullOrWhiteSpace(cell.StructuralElementId) &&
                    !structuralElementIds.Contains(cell.StructuralElementId))
                    AddError(
                        issues,
                        "CONTENT_003",
                        "Pattern cell references an unknown structural element.",
                        item.Id);
            }
        }
        if (count == 0)
            AddError(issues, "CONTENT_008", "Pattern library is empty.", null);
    }

    private static void ValidateModules(
        IEnumerable<ModuleDefinition> items,
        List<WreckContentValidationIssue> issues,
        bool allowEmpty)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (items == null)
        {
            if (!allowEmpty)
                AddError(issues, "CONTENT_008", "Module library is empty or unavailable.", null);
            return;
        }

        int count = 0;
        foreach (ModuleDefinition item in items)
        {
            count++;
            if (item == null)
                continue;
            if (!ValidateId(item.Id))
                AddError(issues, "CONTENT_001", "Module identifier is absent or invalid.", item.Id);
            else if (!ids.Add(item.Id))
                AddError(issues, "CONTENT_002", "Duplicate module identifier.", item.Id);
            if (!item.Footprint.IsValid)
                AddError(issues, "CONTENT_005", "Module footprint is invalid.", item.Id);
            if (float.IsNaN(item.SelectionWeight) || float.IsInfinity(item.SelectionWeight) || item.SelectionWeight <= 0f)
                AddError(issues, "CONTENT_004", "Module selection weight must be finite and positive.", item.Id);
        }
        if (count == 0 && !allowEmpty)
            AddError(issues, "CONTENT_008", "Module library is empty.", null);
    }

    private static void ValidateEnvironmentElements(
        IEnumerable<EnvironmentElementDefinition> items,
        List<WreckContentValidationIssue> issues)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (items == null)
            return;

        foreach (EnvironmentElementDefinition item in items)
        {
            if (item == null)
                continue;
            if (!ValidateId(item.Id))
                AddError(issues, "CONTENT_001", "Environment element identifier is absent or invalid.", item.Id);
            else if (!ids.Add(item.Id))
                AddError(issues, "CONTENT_002", "Duplicate environment element identifier.", item.Id);
            if (item.Footprint.HasValue && !item.Footprint.Value.IsValid)
                AddError(issues, "CONTENT_005", "Environment element footprint is invalid.", item.Id);
            if (float.IsNaN(item.SelectionWeight) || float.IsInfinity(item.SelectionWeight) || item.SelectionWeight <= 0f)
                AddError(issues, "CONTENT_004", "Environment element selection weight must be finite and positive.", item.Id);
        }
    }

    private static void ValidateCivilizationLibraries(
        CivilizationDefinition civilization,
        List<WreckContentValidationIssue> issues)
    {
        if (civilization.MaterialLibraries.Count == 0)
            AddError(issues, "CONTENT_010", "Civilization has no material library.", civilization.Id);
        if (civilization.StructuralLibraries.Count == 0)
            AddError(issues, "CONTENT_010", "Civilization has no structural library.", civilization.Id);
        if (civilization.PatternLibraries.Count == 0)
            AddError(issues, "CONTENT_010", "Civilization has no pattern library.", civilization.Id);
        if (civilization.ModuleLibraries.Count == 0)
            AddError(issues, "CONTENT_010", "Civilization has no module library.", civilization.Id);
    }

    private static void ValidateEnvironmentSettings(
        EnvironmentDefinition environment,
        List<WreckContentValidationIssue> issues)
    {
        if ((environment.EnvironmentType == EnvironmentType.AsteroidSurface ||
             environment.EnvironmentType == EnvironmentType.MoonSurface) &&
            environment.SurfaceSettings == null)
            AddError(issues, "CONTENT_004", "Surface environment settings are missing.", environment.Id);

        if (environment.EnvironmentType == EnvironmentType.AsteroidField &&
            environment.AsteroidFieldSettings == null)
            AddError(issues, "CONTENT_004", "Asteroid field settings are missing.", environment.Id);

        if (environment.EnvironmentType == EnvironmentType.DeepSpace &&
            environment.DeepSpaceSettings == null)
            AddError(issues, "CONTENT_004", "Deep-space settings are missing.", environment.Id);
    }

    private static HashSet<string> CollectMaterialIds(IEnumerable<MaterialDefinition> materials)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (materials != null)
        {
            foreach (MaterialDefinition material in materials)
                if (material != null && !string.IsNullOrWhiteSpace(material.Id))
                    ids.Add(material.Id);
        }
        return ids;
    }

    private static HashSet<string> CollectStructuralElementIds(
        IEnumerable<StructuralElementDefinition> structuralElements)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (structuralElements != null)
        {
            foreach (StructuralElementDefinition element in structuralElements)
                if (element != null && !string.IsNullOrWhiteSpace(element.Id))
                    ids.Add(element.Id);
        }
        return ids;
    }

    private static bool ValidateId(string id)
    {
        return !string.IsNullOrWhiteSpace(id) &&
               id.Trim() == id;
    }

    private static bool ValidateRotations(ElementRotation rotations)
    {
        const ElementRotation valid =
            ElementRotation.Rotate0 | ElementRotation.Rotate90 |
            ElementRotation.Rotate180 | ElementRotation.Rotate270;
        return rotations != ElementRotation.None &&
               (rotations & ~valid) == ElementRotation.None;
    }

    private static void AddError(
        List<WreckContentValidationIssue> issues,
        string code,
        string message,
        string contentId)
    {
        issues.Add(new WreckContentValidationIssue(
            WreckContentValidationSeverity.Error, code, message, contentId));
    }

    private static void AddWarning(
        List<WreckContentValidationIssue> issues,
        string code,
        string message,
        string contentId)
    {
        issues.Add(new WreckContentValidationIssue(
            WreckContentValidationSeverity.Warning, code, message, contentId));
    }
}
