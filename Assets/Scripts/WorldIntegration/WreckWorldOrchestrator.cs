using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public interface IWreckPresentationRenderer
{
    IDisposable Create(WreckPresentationSnapshot presentation);
}

public sealed class WreckWorldInitializationResult
{
    public bool IsActive { get; }
    public WreckGenerationResult Snapshot { get; }
    public WreckGameplayWorld GameplayWorld { get; }
    public WreckPresentationSnapshot PresentationSnapshot { get; }
    public IDisposable PresentationHandle { get; }
    public string Error { get; }

    private WreckWorldInitializationResult(
        bool isActive,
        WreckGenerationResult snapshot,
        WreckGameplayWorld gameplayWorld,
        WreckPresentationSnapshot presentationSnapshot,
        IDisposable presentationHandle,
        string error)
    {
        IsActive = isActive;
        Snapshot = snapshot;
        GameplayWorld = gameplayWorld;
        PresentationSnapshot = presentationSnapshot;
        PresentationHandle = presentationHandle;
        Error = error;
    }

    public static WreckWorldInitializationResult Success(
        WreckGenerationResult snapshot,
        WreckGameplayWorld gameplayWorld,
        WreckPresentationSnapshot presentationSnapshot,
        IDisposable presentationHandle)
    {
        return new WreckWorldInitializationResult(
            true,
            snapshot,
            gameplayWorld,
            presentationSnapshot,
            presentationHandle,
            null);
    }

    public static WreckWorldInitializationResult Failure(
        WreckGenerationResult snapshot,
        string error)
    {
        return new WreckWorldInitializationResult(
            false,
            snapshot,
            null,
            null,
            null,
            error);
    }
}

public sealed class WreckWorldOrchestrator
{
    private readonly WreckPresentationAdapter _presentationAdapter;
    private readonly WreckGameplayInitializer _gameplayInitializer;
    private readonly IWreckPresentationRenderer _renderer;

    public WreckWorldOrchestrator(
        WreckPresentationAdapter presentationAdapter,
        WreckGameplayInitializer gameplayInitializer,
        IWreckPresentationRenderer renderer)
    {
        _presentationAdapter = presentationAdapter ??
            throw new ArgumentNullException(nameof(presentationAdapter));
        _gameplayInitializer = gameplayInitializer ??
            throw new ArgumentNullException(nameof(gameplayInitializer));
        _renderer = renderer ??
            throw new ArgumentNullException(nameof(renderer));
    }

    public WreckWorldInitializationResult Initialize(
        string worldId,
        WreckGenerationResult snapshot)
    {
        if (snapshot == null)
            throw new ArgumentNullException(nameof(snapshot));

        try
        {
            WreckPresentationSnapshot presentation =
                _presentationAdapter.Prepare(snapshot);
            WreckGameplayWorld gameplay =
                _gameplayInitializer.Initialize(worldId, snapshot);
            IDisposable presentationHandle =
                _renderer.Create(presentation);

            return WreckWorldInitializationResult.Success(
                snapshot,
                gameplay,
                presentation,
                presentationHandle);
        }
        catch (Exception exception)
        {
            return WreckWorldInitializationResult.Failure(
                snapshot,
                exception.Message);
        }
    }

    public sealed class WreckMissionBootstrap : MonoBehaviour
    {
        private const string GameSceneName = "Game_Scene";
        private WreckWorldInitializationResult world;
        private Transform wreckRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallSceneListener()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!StringComparer.Ordinal.Equals(scene.name, GameSceneName))
                return;

            GameObject bootstrapObject =
                new GameObject("Wreck Mission Bootstrap");
            bootstrapObject.AddComponent<WreckMissionBootstrap>();
        }

        private void Start()
        {
            InitializeMission();
        }

        private void OnDestroy()
        {
            EndMission();
        }

        public bool InitializeMission()
        {
            if (world != null && world.IsActive)
                return true;

            wreckRoot = new GameObject("Temporary Wreck Mission").transform;

            MissionManager missionManager =
                MissionManager.Instance;
            WreckGenerationConfig config =
                missionManager != null &&
                missionManager.HasLoadedParameters
                    ? missionManager.CreateGenerationConfig()
                    : new WreckGenerationConfig(
                        UnityEngine.Random.Range(int.MinValue, int.MaxValue),
                        new GridSize(16, 10),
                        StructureType.Ship,
                        CivilizationType.Human,
                        EnvironmentType.DeepSpace,
                        false,
                        0f);

            WreckGenerationResult snapshot =
                new WreckGenerator().Generate(config);

            WreckVisualLibrary visualLibrary =
                CreateVisualLibrary();
            WreckPresentationAdapter adapter =
                new WreckPresentationAdapter(visualLibrary, 1f);

            WreckGameplayProfileLibrary profileLibrary =
                new WreckGameplayProfileLibrary(
                    new[]
                    {
                        new WreckGameplayProfile("crystal", 1f),
                        new WreckGameplayProfile("light-alloy", 3f),
                        new WreckGameplayProfile("moon-rock", 4f)
                    });
            WreckGameplayInitializer initializer =
                new WreckGameplayInitializer(profileLibrary);
            WreckUnityPresentationRenderer renderer =
                new WreckUnityPresentationRenderer(wreckRoot, 1f);

            GameObject destructiblePrefab =
                new GameObject("Wreck Destructible Prefab");
            destructiblePrefab.SetActive(false);
            SpriteRenderer prefabSprite =
                destructiblePrefab.AddComponent<SpriteRenderer>();
            prefabSprite.sprite = CreateSquareSprite(Color.cyan);
            destructiblePrefab.AddComponent<Rigidbody2D>();
            destructiblePrefab.AddComponent<BoxCollider2D>();
            destructiblePrefab.AddComponent<Destructible>();
            renderer.RegisterPrefab(
                "prefab.destructible",
                destructiblePrefab);
            renderer.RegisterTile(
                "tile.structural",
                CreateTile(new Color(0.45f, 0.45f, 0.48f)));
            renderer.RegisterTile(
                "tile.armor",
                CreateTile(new Color(0.72f, 0.76f, 0.78f)));
            renderer.RegisterTile(
                "tile.mechanical",
                CreateTile(new Color(0.30f, 0.52f, 0.70f)));

            WreckWorldOrchestrator orchestrator =
                new WreckWorldOrchestrator(
                    adapter,
                    initializer,
                    renderer);
            world = orchestrator.Initialize(
                "mission-" + snapshot.Seed,
                snapshot);

            if (!world.IsActive)
            {
                Debug.LogError(
                    "[WreckMissionBootstrap] Mission initialization failed: " +
                    world.Error,
                    this);
                EndMission();
                return false;
            }

            BindGeneratedObjects();
            return true;
        }

        private void BindGeneratedObjects()
        {
            ResourceData crystal = FindResource("Crystal");
            ResourceData metal = FindResource("Metal");
            ResourceData moonRock = FindResource("MoonRock");

            foreach (WreckPresentationObject presentationObject
                     in world.PresentationSnapshot.Objects)
            {
                GameObject unityObject = GameObject.Find(
                    presentationObject.InstanceId.ToSerializedString());
                if (unityObject == null)
                    continue;

                unityObject.SetActive(true);
                Destructible destructible =
                    unityObject.GetComponent<Destructible>();
                if (destructible == null)
                    continue;

                ResourceData resource =
                    presentationObject.DefinitionId == "crystal"
                        ? crystal
                        : presentationObject.DefinitionId == "light-alloy"
                            ? metal
                            : moonRock;

                ResourceTable table = resource == null
                    ? null
                    : new ResourceTable(
                        new[]
                        {
                            new ResourceEntry(resource, 100f)
                        });
                destructible.InitializeWreck(
                    world.GameplayWorld,
                    presentationObject.InstanceId,
                    table);
            }
        }

        private static WreckVisualLibrary CreateVisualLibrary()
        {
            WreckVisualDefinition structural =
                new WreckVisualDefinition(
                    "visual.structural",
                    WreckVisualRepresentation.Tilemap,
                    "tile.structural");
            WreckVisualDefinition armor =
                new WreckVisualDefinition(
                    "visual.armor",
                    WreckVisualRepresentation.Tilemap,
                    "tile.armor");
            WreckVisualDefinition mechanical =
                new WreckVisualDefinition(
                    "visual.mechanical",
                    WreckVisualRepresentation.Tilemap,
                    "tile.mechanical");
            WreckVisualDefinition objectVisual =
                new WreckVisualDefinition(
                    "visual.object",
                    WreckVisualRepresentation.Prefab,
                    "prefab.destructible");

            return new WreckVisualLibrary(
                new[]
                {
                    structural,
                    armor,
                    mechanical,
                    objectVisual
                },
                new[]
                {
                    new WreckVisualMapping("cell:Structural", "visual.structural"),
                    new WreckVisualMapping("cell:Armor", "visual.armor"),
                    new WreckVisualMapping("cell:Mechanical", "visual.mechanical"),
                    new WreckVisualMapping("crystal", "visual.object"),
                    new WreckVisualMapping("light-alloy", "visual.object"),
                    new WreckVisualMapping("moon-rock", "visual.object")
                });
        }

        private static ResourceData FindResource(string name)
        {
            ResourceData[] resources =
                Resources.LoadAll<ResourceData>("ResourceData");
            foreach (ResourceData resource in resources)
            {
                if (resource != null &&
                    StringComparer.OrdinalIgnoreCase.Equals(
                        resource.name,
                        name))
                {
                    return resource;
                }
            }
            return null;
        }

        private static Tile CreateTile(Color color)
        {
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = CreateSquareSprite(color);
            return tile;
        }

        private static Sprite CreateSquareSprite(Color color)
        {
            Texture2D texture = new Texture2D(
                16,
                16,
                TextureFormat.RGBA32,
                false);
            texture.filterMode = FilterMode.Point;
            Color[] pixels = texture.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = color;
            texture.Apply();
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, 16f, 16f),
                new Vector2(0.5f, 0.5f),
                16f);
        }

        public void EndMission()
        {
            if (world != null && world.PresentationHandle != null)
                world.PresentationHandle.Dispose();
            if (wreckRoot != null)
                Destroy(wreckRoot.gameObject);
            world = null;
            wreckRoot = null;
        }
    }
}
