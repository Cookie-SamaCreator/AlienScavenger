using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum PayloadProfileStructureFilter
{
    Any,
    Ship,
    Installation
}

public enum PayloadProfileCivilizationFilter
{
    Any,
    Human,
    Alien,
    Hybrid
}

public enum PayloadProfileEnvironmentFilter
{
    Any,
    DeepSpace,
    AsteroidField,
    AsteroidSurface,
    MoonSurface
}

public enum PayloadProfileDifficultyFilter
{
    Any,
    Easy,
    Normal,
    Hard
}

[Serializable]
public sealed class PayloadLoadoutEntry
{
    [SerializeField] private ProjectileData projectileData;
    [SerializeField, Min(0)] private int amount;

    public ProjectileData ProjectileData => projectileData;
    public int Amount => amount;

    public PayloadLoadoutEntry()
    {
    }

    public PayloadLoadoutEntry(ProjectileData projectileData, int amount)
    {
        this.projectileData = projectileData;
        this.amount = Mathf.Max(0, amount);
    }
}

[Serializable]
public sealed class PayloadProfileEntry
{
    public string ProjectileId;
    public string ProjectileName;
    public int Amount;

    [NonSerialized] private ProjectileData projectileData;

    public ProjectileData ProjectileData => projectileData;

    public PayloadProfileEntry()
    {
    }

    public PayloadProfileEntry(ProjectileData data, int amount)
    {
        projectileData = data;
        ProjectileId = data != null ? data.ProjectileId : string.Empty;
        ProjectileName = data != null ? data.name : string.Empty;
        Amount = Mathf.Max(0, amount);
    }

    internal void Resolve(ProjectileData data)
    {
        projectileData = data;
        if (data != null)
        {
            ProjectileId = data.ProjectileId;
            ProjectileName = data.name;
        }
    }

    internal PayloadProfileEntry Copy()
    {
        PayloadProfileEntry copy = new()
        {
            ProjectileId = ProjectileId,
            ProjectileName = ProjectileName,
            Amount = Amount
        };
        copy.Resolve(projectileData);
        return copy;
    }
}

[Serializable]
public sealed class PayloadProfile
{
    public string ProfileId;
    public string ProfileName;
    public bool IsFavorite;
    public PayloadProfileStructureFilter StructureFilter;
    public PayloadProfileCivilizationFilter CivilizationFilter;
    public PayloadProfileEnvironmentFilter EnvironmentFilter;
    public PayloadProfileDifficultyFilter DifficultyFilter;
    public List<PayloadProfileEntry> Entries = new();

    public PayloadProfile Copy()
    {
        PayloadProfile copy = new()
        {
            ProfileId = ProfileId,
            ProfileName = ProfileName,
            IsFavorite = IsFavorite,
            StructureFilter = StructureFilter,
            CivilizationFilter = CivilizationFilter,
            EnvironmentFilter = EnvironmentFilter,
            DifficultyFilter = DifficultyFilter,
            Entries = new List<PayloadProfileEntry>()
        };

        if (Entries != null)
        {
            foreach (PayloadProfileEntry entry in Entries)
            {
                if (entry != null)
                    copy.Entries.Add(entry.Copy());
            }
        }

        return copy;
    }
}

public sealed class MissionPayloadEntry
{
    private int amount;

    public ProjectileData ProjectileData { get; }
    public int Amount => amount;

    internal MissionPayloadEntry(ProjectileData projectileData, int amount)
    {
        ProjectileData = projectileData;
        this.amount = Mathf.Max(0, amount);
    }

    internal void Consume()
    {
        if (amount > 0)
            amount--;
    }
}

public struct MissionPayloadItem
{
    public ProjectileData ProjectileData { get; }
    public int Amount { get; }
    public bool IsSelected { get; }

    public MissionPayloadItem(
        ProjectileData projectileData,
        int amount,
        bool isSelected)
    {
        ProjectileData = projectileData;
        Amount = amount;
        IsSelected = isSelected;
    }
}

public sealed class MissionManager : Singleton<MissionManager>
{
    private const string MainMenuSceneName = "MainMenu_Scene";
    private const string GameSceneName = "Game_Scene";
    private const string DifficultyGridSizeSettingsResourcePath =
        "MissionDifficultyGridSizeSettings";

    private readonly List<MissionPayloadEntry> activePayload = new();
    private MissionParameters currentParameters;
    private PayloadProfile activePayloadProfile;
    private MissionParameters selectedMissionParameters;
    private PayloadProfile selectedPayloadProfile;
    private MissionPayloadEntry selectedPayload;
    private WreckGenerationConfig cachedGenerationConfig;
    private bool hasResolvedMissionValues;
    private int resolvedSeed;
    private StructureType resolvedStructureType;
    private CivilizationType resolvedCivilization;
    private EnvironmentType resolvedEnvironment;
    private Difficulty resolvedDifficulty;
    private GridSize resolvedGridSize;
    private PWG_Orchestrator wreckOrchestrator;

    public event Action PayloadChanged;
    public event Action MissionSelectionChanged;

    public MissionParameters CurrentParameters => currentParameters;
    public bool HasLoadedParameters => currentParameters != null;
    public bool HasActivePayload => activePayload.Any(entry => entry.Amount > 0);
    public MissionParameters SelectedMissionParameters =>
        selectedMissionParameters;
    public PayloadProfile SelectedPayloadProfile =>
        selectedPayloadProfile != null
            ? selectedPayloadProfile.Copy()
            : null;
    public bool IsSelectedTemporaryPayloadProfile =>
        selectedPayloadProfile != null
        && string.IsNullOrWhiteSpace(selectedPayloadProfile.ProfileId);
    public PayloadProfile CurrentPayloadProfile =>
        activePayloadProfile != null ? activePayloadProfile.Copy() : null;
    public bool IsTemporaryPayloadProfile =>
        activePayloadProfile != null
        && string.IsNullOrWhiteSpace(activePayloadProfile.ProfileId);
    public ProjectileData SelectedProjectile =>
        selectedPayload != null && selectedPayload.Amount > 0
            ? selectedPayload.ProjectileData
            : null;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    public bool LoadMissionParameters(MissionParameters parameters)
    {
        if (parameters == null)
        {
            Debug.LogError(
                "[MissionManager] Cannot load null mission parameters.",
                this);
            return false;
        }

        try
        {
            _ = parameters.MissionId;
            _ = parameters.GridSize;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[MissionManager] Mission parameters are invalid: " +
                exception.Message,
                this);
            return false;
        }

        currentParameters = parameters;
        cachedGenerationConfig = null;
        ResolveMissionParameters(parameters);

        Debug.Log(
            "[MissionManager] Loaded mission '" +
            parameters.MissionId +
            "'.",
            this);
        return true;
    }

    public bool SelectMission(
        MissionParameters parameters,
        out string error)
    {
        error = null;
        if (parameters == null)
        {
            error = "Mission parameters are required.";
            return false;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || !gameManager.InitializeGame())
        {
            error = "Player inventory is not initialized.";
            return false;
        }

        selectedMissionParameters = parameters;
        selectedPayloadProfile = null;

        PayloadProfile[] profiles = gameManager.UsePayloadProfiles
            ? GetProfilesForMission(parameters)
            : Array.Empty<PayloadProfile>();
        if (profiles.Length > 0)
        {
            selectedPayloadProfile = profiles[0].Copy();
        }
        else
        {
            PayloadLoadoutEntry[] defaultLoadout =
                gameManager.CreateDefaultLoadout(
                    GetEffectivePayloadCapacity(parameters));
            selectedPayloadProfile = CreateTemporaryProfile(defaultLoadout);
        }

        MissionSelectionChanged?.Invoke();
        return true;
    }

    public void ClearMissionSelection()
    {
        selectedMissionParameters = null;
        selectedPayloadProfile = null;
        MissionSelectionChanged?.Invoke();
    }

    public bool SelectPayloadProfile(
        string profileId,
        out string error)
    {
        error = null;
        if (selectedMissionParameters == null)
        {
            error = "Select a mission before choosing a payload profile.";
            return false;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || !gameManager.UsePayloadProfiles)
        {
            error = "Payload profile mode is not enabled.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(profileId))
        {
            error = "A saved payload profile ID is required.";
            return false;
        }

        foreach (PayloadProfile profile
                 in GetProfilesForMission(selectedMissionParameters))
        {
            if (StringComparer.Ordinal.Equals(profile.ProfileId, profileId))
            {
                selectedPayloadProfile = profile.Copy();
                MissionSelectionChanged?.Invoke();
                return true;
            }
        }

        error = "The selected payload profile no longer exists.";
        return false;
    }

    public bool SelectTemporaryPayloadProfile(
        PayloadProfile profile,
        out string error)
    {
        error = null;
        if (selectedMissionParameters == null)
        {
            error = "Select a mission before editing its temporary payload.";
            return false;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            error = "Player inventory is not available.";
            return false;
        }

        if (gameManager.UsePayloadProfiles
            && gameManager.GetPayloadProfiles().Length > 0)
        {
            error = "Disable payload profiles before using a temporary payload.";
            return false;
        }

        if (profile == null
            || !string.IsNullOrWhiteSpace(profile.ProfileId))
        {
            error = "A temporary payload without a saved profile ID is required.";
            return false;
        }

        PayloadLoadoutEntry[] loadout = Array.Empty<PayloadLoadoutEntry>();
        if (profile.Entries != null && profile.Entries.Count > 0)
        {
            if (!gameManager.TryCreateLoadout(profile, out loadout))
            {
                error = "The temporary payload is invalid.";
                return false;
            }

            if (!TryValidateLoadout(
                    selectedMissionParameters,
                    loadout,
                    out error))
            {
                return false;
            }
        }

        PayloadProfile temporaryProfile = profile.Copy();
        temporaryProfile.Entries ??= new List<PayloadProfileEntry>();
        temporaryProfile.ProfileId = string.Empty;
        temporaryProfile.IsFavorite = false;
        selectedPayloadProfile = temporaryProfile;
        MissionSelectionChanged?.Invoke();
        return true;
    }

    public bool TryValidateSelectedPayload(out string error)
    {
        error = null;
        if (selectedMissionParameters == null)
        {
            error = "Select a mission before launching.";
            return false;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null
            || !gameManager.TryCreateLoadout(
                selectedPayloadProfile,
                out PayloadLoadoutEntry[] loadout))
        {
            error = "The selected payload profile is empty or invalid.";
            return false;
        }

        return TryValidateLoadout(
            selectedMissionParameters,
            loadout,
            out error);
    }

    public int GetEffectivePayloadCapacity(MissionParameters parameters)
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || !gameManager.InitializeGame())
            return 0;

        int missionCapacity = parameters != null
            ? parameters.MaxPayloadSize
            : gameManager.MaxPayloadSize;
        return Mathf.Min(gameManager.MaxPayloadSize, missionCapacity);
    }

    public bool TryPrepareMission(
        MissionParameters parameters,
        IReadOnlyList<PayloadLoadoutEntry> loadout,
        out string error)
    {
        return TryPrepareMission(parameters, loadout, null, out error);
    }

    internal bool TryPrepareMission(
        MissionParameters parameters,
        IReadOnlyList<PayloadLoadoutEntry> loadout,
        PayloadProfile payloadProfile,
        out string error)
    {
        error = null;
        if (parameters == null)
        {
            error = "Mission parameters are required.";
            return false;
        }

        if (!TryValidateLoadout(parameters, loadout, out error))
        {
            Debug.LogWarning(
                "[MissionManager] Mission preparation rejected: " + error,
                this);
            return false;
        }

        if (!LoadMissionParameters(parameters))
        {
            ClearMission();
            error = "Mission parameters could not be loaded.";
            return false;
        }

        activePayload.Clear();
        foreach (PayloadLoadoutEntry entry in loadout)
        {
            activePayload.Add(
                new MissionPayloadEntry(entry.ProjectileData, entry.Amount));
        }

        activePayloadProfile = payloadProfile != null
            ? payloadProfile.Copy()
            : CreateTemporaryProfile(loadout);
        selectedPayload = FindFirstAvailableEntry();
        PayloadChanged?.Invoke();
        return true;
    }

    internal bool TryLaunchPreparedMission(out string error)
    {
        error = null;
        if (currentParameters == null
            || activePayloadProfile == null
            || !activePayload.Any(entry => entry != null && entry.Amount > 0))
        {
            error = "A prepared mission and non-empty payload are required.";
            return false;
        }

        EnergyManager energyManager = EnergyManager.Instance;
        if (energyManager == null)
        {
            error = "Energy manager is unavailable.";
            return false;
        }

        int energyCost = currentParameters.EnergyCost;
        if (!energyManager.CanAfford(energyCost)
            || !energyManager.TrySpendEnergy(energyCost))
        {
            error = "There is not enough energy to launch this mission.";
            return false;
        }

        SceneManager.LoadScene(GameSceneName);
        return true;
    }

    public void ReturnToMainMenu()
    {
        SceneManager.LoadScene(MainMenuSceneName);
    }

    public bool SelectPayload(ProjectileData projectileData)
    {
        if (projectileData == null)
            return false;

        foreach (MissionPayloadEntry entry in activePayload)
        {
            if (entry.ProjectileData == projectileData && entry.Amount > 0)
            {
                if (selectedPayload == entry)
                    return true;

                selectedPayload = entry;
                PayloadChanged?.Invoke();
                return true;
            }
        }

        return false;
    }

    public MissionPayloadItem[] GetActivePayloadSnapshot()
    {
        MissionPayloadItem[] snapshot =
            new MissionPayloadItem[activePayload.Count];
        for (int i = 0; i < activePayload.Count; i++)
        {
            MissionPayloadEntry entry = activePayload[i];
            snapshot[i] = new MissionPayloadItem(
                entry.ProjectileData,
                entry.Amount,
                entry == selectedPayload);
        }

        return snapshot;
    }

    public bool TryConsumeSelectedShot(
        ProjectileData expectedProjectileData,
        out ProjectileData projectileData)
    {
        projectileData = null;
        if (expectedProjectileData == null
            || selectedPayload == null
            || selectedPayload.Amount <= 0
            || selectedPayload.ProjectileData != expectedProjectileData)
        {
            Debug.LogWarning(
                "[MissionManager] The selected mission payload changed before the shot could be committed.",
                this);
            selectedPayload = FindFirstAvailableEntry();
            PayloadChanged?.Invoke();
            return false;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError(
                "[MissionManager] Cannot consume a shot without a GameManager.",
                this);
            return false;
        }

        if (!gameManager.TryConsumePlayerPayload(selectedPayload.ProjectileData))
            return false;

        projectileData = selectedPayload.ProjectileData;
        selectedPayload.Consume();
        if (selectedPayload.Amount <= 0)
            selectedPayload = FindFirstAvailableEntry();
        PayloadChanged?.Invoke();
        return true;
    }

    public PayloadProfile[] GetProfilesForMission(
        MissionParameters parameters)
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError(
                "[MissionManager] Cannot rank payload profiles without a GameManager.",
                this);
            return Array.Empty<PayloadProfile>();
        }

        List<PayloadProfile> profiles =
            new List<PayloadProfile>(gameManager.GetPayloadProfiles());
        return profiles
            .OrderByDescending(profile => profile.IsFavorite)
            .ThenByDescending(profile => CountMatchingFilters(profile, parameters))
            .ToArray();
    }

    public int CountMatchingFilters(
        PayloadProfile profile,
        MissionParameters parameters)
    {
        if (profile == null || parameters == null)
            return 0;

        int matches = 0;
        if (profile.StructureFilter != PayloadProfileStructureFilter.Any
            && !parameters.RandomizeStructureType
            && (int)profile.StructureFilter - 1 == (int)parameters.StructureType)
            matches++;

        if (profile.CivilizationFilter != PayloadProfileCivilizationFilter.Any
            && !parameters.RandomizeCivilization
            && (int)profile.CivilizationFilter - 1 == (int)parameters.Civilization)
            matches++;

        if (profile.EnvironmentFilter != PayloadProfileEnvironmentFilter.Any
            && !parameters.RandomizeEnvironment
            && (int)profile.EnvironmentFilter - 1 == (int)parameters.Environment)
            matches++;

        if (profile.DifficultyFilter != PayloadProfileDifficultyFilter.Any
            && !parameters.RandomizeDifficulty
            && (int)profile.DifficultyFilter - 1 == (int)parameters.Difficulty)
            matches++;

        return matches;
    }

    public void ClearMissionParameters()
    {
        ClearMission();
    }

    public void ClearMission(bool notifyPayloadChanged = true)
    {
        selectedMissionParameters = null;
        selectedPayloadProfile = null;
        ClearPreparedMission(notifyPayloadChanged);
        MissionSelectionChanged?.Invoke();
    }

    public void CancelMissionPreparation()
    {
        ClearPreparedMission(true);
    }

    private void ClearPreparedMission(bool notifyPayloadChanged)
    {
        currentParameters = null;
        activePayloadProfile = null;
        cachedGenerationConfig = null;
        hasResolvedMissionValues = false;
        activePayload.Clear();
        selectedPayload = null;
        if (GameManager.Instance != null)
            GameManager.Instance.SetDifficulty(Difficulty.Normal);
        if (notifyPayloadChanged)
            PayloadChanged?.Invoke();
    }

    public WreckGenerationConfig CreateGenerationConfig()
    {
        if (currentParameters == null)
        {
            throw new InvalidOperationException(
                "No MissionParameters are loaded.");
        }

        if (cachedGenerationConfig != null)
            return cachedGenerationConfig;

        if (!hasResolvedMissionValues)
            ResolveMissionParameters(currentParameters);

        cachedGenerationConfig = new WreckGenerationConfig(
            resolvedSeed,
            resolvedGridSize,
            resolvedStructureType,
            resolvedCivilization,
            resolvedEnvironment,
            currentParameters.GenerateDamage,
            currentParameters.DamageIntensity);
        return cachedGenerationConfig;
    }

    private bool TryValidateLoadout(
        MissionParameters parameters,
        IReadOnlyList<PayloadLoadoutEntry> loadout,
        out string error)
    {
        error = null;
        if (parameters == null)
        {
            error = "Mission parameters are required.";
            return false;
        }

        if (loadout == null || loadout.Count == 0)
        {
            error = "The mission payload is empty.";
            return false;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || !gameManager.InitializeGame())
        {
            error = "Player inventory is not initialized.";
            return false;
        }

        int missionCapacity = parameters.MaxPayloadSize;
        int capacity = Mathf.Min(gameManager.MaxPayloadSize, missionCapacity);
        long totalShots = 0;
        HashSet<ProjectileData> projectiles = new();
        foreach (PayloadLoadoutEntry entry in loadout)
        {
            if (entry == null || entry.ProjectileData == null || entry.Amount <= 0)
            {
                error = "Each payload entry must have a projectile and a positive shot count.";
                return false;
            }

            if (!projectiles.Add(entry.ProjectileData))
            {
                error = "The payload contains the same projectile more than once.";
                return false;
            }

            if (entry.Amount > entry.ProjectileData.MaxCapacity)
            {
                error = $"The amount of '{entry.ProjectileData.name}' exceeds its per-projectile capacity.";
                return false;
            }

            int ownedAmount =
                gameManager.GetPlayerPayloadAmount(entry.ProjectileData);
            if (entry.Amount > ownedAmount)
            {
                error = $"Not enough '{entry.ProjectileData.name}' ammunition is owned.";
                return false;
            }

            totalShots += entry.Amount;
            if (totalShots > capacity)
            {
                error = $"The payload exceeds its effective capacity of {capacity} shots.";
                return false;
            }
        }

        return true;
    }

    private MissionPayloadEntry FindFirstAvailableEntry()
    {
        return activePayload.FirstOrDefault(entry => entry.Amount > 0);
    }

    private static PayloadProfile CreateTemporaryProfile(
        IReadOnlyList<PayloadLoadoutEntry> loadout)
    {
        PayloadProfile profile = new()
        {
            ProfileName = "Temporary Mission Payload",
            Entries = new List<PayloadProfileEntry>(loadout.Count)
        };
        foreach (PayloadLoadoutEntry entry in loadout)
            profile.Entries.Add(
                new PayloadProfileEntry(entry.ProjectileData, entry.Amount));
        return profile;
    }

    private void ResolveMissionParameters(MissionParameters parameters)
    {
        resolvedSeed = parameters.UseRandomSeed
            ? UnityEngine.Random.Range(int.MinValue, int.MaxValue)
            : parameters.Seed;
        System.Random random = new(resolvedSeed);
        resolvedStructureType = parameters.RandomizeStructureType
            ? PickRandomEnumValue<StructureType>(random)
            : parameters.StructureType;
        resolvedCivilization = parameters.RandomizeCivilization
            ? PickRandomEnumValue<CivilizationType>(random)
            : parameters.Civilization;
        resolvedEnvironment = parameters.RandomizeEnvironment
            ? PickRandomEnumValue<EnvironmentType>(random)
            : parameters.Environment;
        resolvedDifficulty = parameters.RandomizeDifficulty
            ? PickRandomEnumValue<Difficulty>(random)
            : parameters.Difficulty;
        resolvedGridSize = ResolveGridSize(
            parameters,
            resolvedDifficulty,
            resolvedSeed);
        hasResolvedMissionValues = true;

        if (GameManager.Instance != null)
            GameManager.Instance.SetDifficulty(resolvedDifficulty);
    }

    private static GridSize ResolveGridSize(
        MissionParameters parameters,
        Difficulty difficulty,
        int seed)
    {
        if (!parameters.UseDifficultySize)
            return parameters.GridSize;

        MissionDifficultyGridSizeSettingsSO settings =
            Resources.Load<MissionDifficultyGridSizeSettingsSO>(
                DifficultyGridSizeSettingsResourcePath);
        if (settings == null)
        {
            throw new InvalidOperationException(
                "[MissionManager] Could not load difficulty grid size settings. " +
                "Ensure MissionDifficultyGridSizeSettings.asset is under " +
                "Assets/Resources/.");
        }

        DifficultyGridSizeRange range = settings.GetRange(difficulty);

        IRandomProvider random = new GenerationRandom(
            WreckGenerationContext.DeriveSeed(
                seed,
                GenerationRandomStream.GridSize));

        return new GridSize(
            random.NextInt(
                range.MinimumDimension,
                range.MaximumDimension + 1),
            random.NextInt(
                range.MinimumDimension,
                range.MaximumDimension + 1));
    }

    private static T PickRandomEnumValue<T>(System.Random random)
        where T : struct, Enum
    {
        Array values = Enum.GetValues(typeof(T));
        return (T)values.GetValue(random.Next(values.Length));
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (StringComparer.Ordinal.Equals(scene.name, MainMenuSceneName))
        {
            wreckOrchestrator = null;
            ClearMission(false);
            return;
        }

        if (StringComparer.Ordinal.Equals(scene.name, GameSceneName))
        {
            selectedMissionParameters = null;
            selectedPayloadProfile = null;
            MissionSelectionChanged?.Invoke();

            wreckOrchestrator = PWG_Orchestrator.Instance;
            if (wreckOrchestrator == null)
            {
                Debug.LogError(
                    "[MissionManager] Cannot generate the wreck because " +
                    "the GameScene has no active PWG_Orchestrator.",
                    this);
                return;
            }

            if (currentParameters == null)
            {
                Debug.LogError(
                    "[MissionManager] Cannot generate the wreck because " +
                    "no mission parameters are loaded.",
                    this);
                return;
            }

            wreckOrchestrator.Generate(CreateGenerationConfig());
        }
    }
}
