/// <summary>Entry point for the concrete, deterministic wreck-generation pipeline.</summary>
public class WreckGenerator : IWreckGenerator
{
    public WreckGenerationResult Generate(WreckGenerationConfig config)
    {
        if (config == null)
            throw new System.ArgumentNullException(nameof(config));

        WreckGenerationContext context = new WreckGenerationContext(config);

        PrepareEnvironment(context);
        GenerateStructure(context);
        ApplyCivilization(context);
        PlaceObjects(context);
        ApplyDamage(context);
        FinalizeEnvironment(context);

        return CreateSnapshot(context);
    }

    private static void PrepareEnvironment(WreckGenerationContext context)
    {
        context.Environment.ClearEnvironment();
        context.MarkEnvironmentPrepared();
    }

    private static void GenerateStructure(WreckGenerationContext context)
    {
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

    private static void ApplyCivilization(WreckGenerationContext context)
    {
        if (context.Config.Civilization == CivilizationType.Human)
            new HumanCivilizationModule().Apply(context);
        else if (context.Config.Civilization == CivilizationType.Alien)
            new AlienCivilizationModule().Apply(context);
        else
        {
            IRandomProvider random = context.GetRandomStream(
                GenerationRandomStream.Modules);
            if (random.NextBool())
                new HumanCivilizationModule().Apply(context);
            else
                new AlienCivilizationModule().Apply(context);
        }

        context.MarkCivilizationApplied();
    }

    private static void PlaceObjects(WreckGenerationContext context)
    {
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
