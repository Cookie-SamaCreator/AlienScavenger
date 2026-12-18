/// <summary>Entry point for the concrete, deterministic wreck-generation pipeline.</summary>
public class WreckGenerator : IWreckGenerator
{
    public WreckGenerationResult Generate(WreckGenerationConfig config)
    {
        return Generate(config, null);
    }

    public WreckGenerationResult Generate(
        WreckGenerationConfig config,
        WreckContentSet content)
    {
        if (config == null)
            throw new System.ArgumentNullException(nameof(config));

        ValidateContentFilters(config, content);
        WreckGenerationContext context = new WreckGenerationContext(
            config,
            1_000_000,
            null,
            content);

        PrepareEnvironment(context);
        GenerateStructure(context);
        context.MarkCivilizationApplied();
        PlaceObjects(context);
        ApplyDamage(context);
        FinalizeEnvironment(context);

        return CreateSnapshot(context);
    }

    private static void ValidateContentFilters(
        WreckGenerationConfig config,
        WreckContentSet content)
    {
        if (content == null)
            return;

        if (content.Civilization.CivilizationType != config.Civilization)
        {
            throw new System.InvalidOperationException(
                "Loaded content civilization does not match generation configuration.");
        }

        if (content.Environment.EnvironmentType != config.Environment)
        {
            throw new System.InvalidOperationException(
                "Loaded content environment does not match generation configuration.");
        }

        if (!content.Environment.Supports(config.StructureType))
        {
            throw new System.InvalidOperationException(
                "Loaded environment does not allow the configured structure type.");
        }
    }

    private static void PrepareEnvironment(WreckGenerationContext context)
    {
        context.Environment.ClearEnvironment();
        context.MarkEnvironmentPrepared();
    }

    private static void GenerateStructure(WreckGenerationContext context)
    {
        if (context.Content != null)
        {
            GenerateStructureFromPatterns(context);
            context.MarkStructureGenerated();
            return;
        }

        WreckGrid grid = context.Grid;
        IRandomProvider random = context.GetRandomStream(
            GenerationRandomStream.Structure);

        int width = grid.Width;
        int height = grid.Height;
        int left = System.Math.Max(1, width / 6);
        int right = System.Math.Max(left + 1, width - System.Math.Max(1, width / 6));
        int bottom = System.Math.Max(1, height / 4);
        int top = System.Math.Max(bottom + 1, height - System.Math.Max(1, height / 4));

        string structuralMaterial =
            context.Config.Civilization == CivilizationType.Alien
                ? "organic-alloy"
                : "steel";

        for (int y = bottom; y <= top; y++)
        {
            for (int x = left; x <= right; x++)
            {
                bool border = x == left || x == right || y == bottom || y == top;
                bool crossbeam = y == bottom + (top - bottom) / 2 ||
                                 x == left + (right - left) / 2;
                if (!border && !crossbeam && random.NextFloat() > 0.18f)
                    continue;

                CellType type = border
                    ? CellType.Armor
                    : crossbeam ? CellType.Mechanical : CellType.Structural;
                grid.SetCell(
                    new GridCoordinates(x, y),
                    new WreckCell(type, structuralMaterial));
            }
        }

        context.MarkStructureGenerated();
    }

    private static void GenerateStructureFromPatterns(
        WreckGenerationContext context)
    {
        IRandomProvider random = context.GetRandomStream(
            GenerationRandomStream.Structure);
        var options = new System.Collections.Generic.List<PatternOption>();
        double totalWeight = 0d;

        foreach (PatternDefinition pattern in context.Content.Patterns)
        {
            var patternOptions =
                new System.Collections.Generic.List<PatternOption>();
            AddPatternOption(
                patternOptions,
                pattern,
                ElementRotation.Rotate0,
                context.Grid.Size);
            AddPatternOption(
                patternOptions,
                pattern,
                ElementRotation.Rotate90,
                context.Grid.Size);
            AddPatternOption(
                patternOptions,
                pattern,
                ElementRotation.Rotate180,
                context.Grid.Size);
            AddPatternOption(
                patternOptions,
                pattern,
                ElementRotation.Rotate270,
                context.Grid.Size);

            if (patternOptions.Count == 0)
                continue;

            double rotationWeight =
                pattern.SelectionWeight / patternOptions.Count;
            foreach (PatternOption option in patternOptions)
            {
                option.Weight = rotationWeight;
                options.Add(option);
            }
            totalWeight += pattern.SelectionWeight;
        }

        if (options.Count == 0)
        {
            throw new System.InvalidOperationException(
                "The content catalog has no non-empty pattern that fits the generation grid.");
        }

        double selection = random.NextFloat() * totalWeight;
        PatternOption selected = options[options.Count - 1];
        foreach (PatternOption option in options)
        {
            selection -= option.Weight;
            if (selection < 0d)
            {
                selected = option;
                break;
            }
        }

        PatternDefinition transformed =
            selected.Pattern.Transform(selected.Rotation);
        int originX = (context.Grid.Width - transformed.Width) / 2;
        int originY = (context.Grid.Height - transformed.Height) / 2;
        foreach (PatternCellDefinition cell in transformed.Cells)
        {
            context.Grid.SetCell(
                new GridCoordinates(originX + cell.X, originY + cell.Y),
                new WreckCell(
                    cell.Type,
                    cell.MaterialId,
                    1f,
                    cell.StructuralElementId));
        }
    }

    private static void AddPatternOption(
        System.Collections.Generic.List<PatternOption> options,
        PatternDefinition pattern,
        ElementRotation rotation,
        GridSize gridSize)
    {
        if (pattern == null ||
            (pattern.AllowedRotations & rotation) == ElementRotation.None)
        {
            return;
        }

        int width = rotation == ElementRotation.Rotate90 ||
                    rotation == ElementRotation.Rotate270
            ? pattern.Height
            : pattern.Width;
        int height = rotation == ElementRotation.Rotate90 ||
                     rotation == ElementRotation.Rotate270
            ? pattern.Width
            : pattern.Height;
        if (width > gridSize.Width ||
            height > gridSize.Height ||
            pattern.Cells.Count == 0)
        {
            return;
        }

        options.Add(new PatternOption(pattern, rotation));
    }

    private sealed class PatternOption
    {
        public PatternDefinition Pattern { get; }
        public ElementRotation Rotation { get; }
        public double Weight { get; set; }

        public PatternOption(
            PatternDefinition pattern,
            ElementRotation rotation)
        {
            Pattern = pattern;
            Rotation = rotation;
        }
    }

    private static void PlaceObjects(WreckGenerationContext context)
    {
        if (context.Content != null)
        {
            PlaceModules(context);
            context.MarkObjectsPlaced();
            return;
        }

        IRandomProvider random = context.GetRandomStream(
            GenerationRandomStream.Modules);

        AddObject(context, "crystal", "crystal", random.NextInt(context.Grid.Width),
            random.NextInt(context.Grid.Height), 1, 1);
        AddObject(context, "light-alloy", "light-alloy",
            System.Math.Min(context.Grid.Width - 1, context.Grid.Width / 2),
            System.Math.Min(context.Grid.Height - 1, context.Grid.Height / 2),
            1, 1);
        AddObject(context, "moon-rock", "moon-rock",
            random.NextInt(context.Grid.Width),
            random.NextInt(context.Grid.Height), 1, 1);

        context.MarkObjectsPlaced();
    }

    private static void PlaceModules(WreckGenerationContext context)
    {
        IRandomProvider random = context.GetRandomStream(
            GenerationRandomStream.Modules);
        bool[] reserved = new bool[checked((int)context.Grid.CellCount)];
        var modules = new System.Collections.Generic.List<ModuleDefinition>(
            context.Content.Modules);
        modules.Sort((left, right) =>
            System.StringComparer.Ordinal.Compare(left.Id, right.Id));

        foreach (ModuleDefinition module in modules)
        {
            var candidates =
                new System.Collections.Generic.List<GridCoordinates>();
            for (int y = 0; y <= context.Grid.Height - module.Footprint.Height; y++)
            {
                for (int x = 0; x <= context.Grid.Width - module.Footprint.Width; x++)
                {
                    GridCoordinates position = new GridCoordinates(x, y);
                    if (context.Grid.IsAreaEmpty(position, module.Footprint) &&
                        IsAreaUnreserved(
                            reserved,
                            context.Grid.Width,
                            position,
                            module.Footprint))
                    {
                        candidates.Add(position);
                    }
                }
            }

            if (candidates.Count == 0)
                continue;

            GridCoordinates selected =
                candidates[random.NextInt(candidates.Count)];
            ReserveArea(
                reserved,
                context.Grid.Width,
                selected,
                module.Footprint);
            InstanceId instanceId = context.CreateAndRegisterInstanceId(
                "module",
                module.Id + ":" + selected.X + "," + selected.Y,
                module.Id);
            context.TryAddGeneratedObject(new GeneratedObject(
                instanceId,
                module.Id,
                selected,
                module.Footprint));
        }
    }

    private static bool IsAreaUnreserved(
        bool[] reserved,
        int gridWidth,
        GridCoordinates origin,
        GridSize footprint)
    {
        for (int y = 0; y < footprint.Height; y++)
        {
            for (int x = 0; x < footprint.Width; x++)
            {
                if (reserved[(origin.Y + y) * gridWidth + origin.X + x])
                    return false;
            }
        }
        return true;
    }

    private static void ReserveArea(
        bool[] reserved,
        int gridWidth,
        GridCoordinates origin,
        GridSize footprint)
    {
        for (int y = 0; y < footprint.Height; y++)
        {
            for (int x = 0; x < footprint.Width; x++)
                reserved[(origin.Y + y) * gridWidth + origin.X + x] = true;
        }
    }

    private static void AddObject(
        WreckGenerationContext context,
        string generatorId,
        string logicalPrefix,
        int x,
        int y,
        int width,
        int height)
    {
        GridCoordinates position = new GridCoordinates(x, y);
        if (!context.Grid.ContainsArea(position, new GridSize(width, height)))
            position = new GridCoordinates(
                System.Math.Max(0, context.Grid.Width - width),
                System.Math.Max(0, context.Grid.Height - height));

        InstanceId instanceId = context.CreateAndRegisterInstanceId(
            generatorId,
            logicalPrefix + ":" + position.X + "," + position.Y);
        context.TryAddGeneratedObject(new GeneratedObject(
            instanceId,
            logicalPrefix,
            position,
            new GridSize(width, height),
            0,
            false));
    }

    private static void ApplyDamage(WreckGenerationContext context)
    {
        if (!context.Config.GenerateDamage)
        {
            context.MarkDamageApplied();
            return;
        }

        IRandomProvider random = context.GetRandomStream(
            GenerationRandomStream.Damage);
        WreckGrid grid = context.Grid;

        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                GridCoordinates position = new GridCoordinates(x, y);
                WreckCell cell = grid.GetCell(position);
                if (!cell.IsOccupied)
                    continue;

                if (random.Chance(context.Config.DamageIntensity * 0.35f))
                {
                    grid.SetCell(position, cell.WithIntegrity(0f));
                }
            }
        }

        context.MarkDamageApplied();
    }

    private static void FinalizeEnvironment(WreckGenerationContext context)
    {
        context.MarkEnvironmentFinalized();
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
