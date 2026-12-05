using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EnergyManager : Singleton<EnergyManager>
{
    [SerializeField, Min(1)] private int maxEnergy = 3;
    [SerializeField, Min(0.01f)] private float energyRechargeRate = 3600f;

    private int currentEnergy;
    private int currentMaxEnergy;
    private long rechargeIntervalTicks;
    private long nextRechargeUtcTicks;
    private EnergyManagerUI uiManager;
    private bool isInitialized;
    private int lastDisplayedRechargeSecond = int.MinValue;

    public int MaxEnergy => currentMaxEnergy;
    public int CurrentEnergy => currentEnergy;
    public int SecondsUntilNextRecharge => GetSecondsUntilNextRecharge(DateTime.UtcNow.Ticks);

    public int GetAvailableEnergy()
    {
        if (!EnsureInitialized())
            return 0;

        ApplyPendingRecharge();
        return currentEnergy;
    }

    public bool CanAfford(int amount)
    {
        if (!EnsureInitialized())
            return false;

        if (amount < 0)
        {
            Debug.LogError(
                "[EnergyManager] Energy cost cannot be negative.",
                this);
            return false;
        }

        ApplyPendingRecharge();
        return currentEnergy >= amount;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        if (InitializeEnergy())
        {
            RefreshUIRefs();
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        if (!isInitialized)
        {
            return;
        }

        long nowUtcTicks = DateTime.UtcNow.Ticks;
        if (ProcessRecharge(nowUtcTicks))
        {
            PersistAndRefreshUI();
            return;
        }

        int secondsUntilRecharge = GetSecondsUntilNextRecharge(nowUtcTicks);
        if (secondsUntilRecharge != lastDisplayedRechargeSecond)
        {
            lastDisplayedRechargeSecond = secondsUntilRecharge;
            if (uiManager != null)
            {
                uiManager.SetTimerText(secondsUntilRecharge);
            }
        }
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused && isInitialized)
        {
            ProcessRecharge(DateTime.UtcNow.Ticks);
            PersistAndRefreshUI();
        }
    }

    private void OnApplicationQuit()
    {
        if (isInitialized)
        {
            ProcessRecharge(DateTime.UtcNow.Ticks);
            PersistEnergyState();
        }
    }

    public bool TrySpendEnergy()
    {
        return TrySpendEnergy(1);
    }

    public bool TrySpendEnergy(int amount)
    {
        if (!EnsureInitialized())
        {
            return false;
        }

        if (amount < 0)
        {
            Debug.LogError(
                "[EnergyManager] Energy cost cannot be negative.",
                this);
            return false;
        }

        ApplyPendingRecharge();
        if (currentEnergy < amount)
        {
            return false;
        }

        if (amount == 0)
            return true;

        currentEnergy -= amount;
        if (currentEnergy < currentMaxEnergy && nextRechargeUtcTicks <= 0)
        {
            nextRechargeUtcTicks = GetNextRechargeUtcTicks(DateTime.UtcNow.Ticks);
        }

        PersistAndRefreshUI();
        return true;
    }

    public void AddEnergy(int amount = 1)
    {
        if (!EnsureInitialized())
        {
            return;
        }

        ApplyPendingRecharge();
        if (amount <= 0)
        {
            Debug.LogWarning("[EnergyManager] Energy amount must be positive.", this);
            return;
        }

        if (amount > int.MaxValue - currentEnergy)
        {
            Debug.LogWarning("[EnergyManager] Energy grant exceeded the supported amount and was capped.", this);
            currentEnergy = int.MaxValue;
        }
        else
        {
            currentEnergy += amount;
        }

        if (currentEnergy >= currentMaxEnergy)
        {
            nextRechargeUtcTicks = 0;
        }
        else if (nextRechargeUtcTicks <= 0)
        {
            nextRechargeUtcTicks = GetNextRechargeUtcTicks(DateTime.UtcNow.Ticks);
        }

        PersistAndRefreshUI();
    }

    public bool UpgradeMaxEnergy(int amount = 1)
    {
        if (!EnsureInitialized())
        {
            return false;
        }

        ApplyPendingRecharge();
        if (amount <= 0)
        {
            Debug.LogWarning("[EnergyManager] Max energy upgrade must be positive.", this);
            return false;
        }

        if (amount > int.MaxValue - currentMaxEnergy)
        {
            Debug.LogError("[EnergyManager] Max energy upgrade exceeds the supported limit.", this);
            return false;
        }

        currentMaxEnergy += amount;
        if (currentEnergy < currentMaxEnergy && nextRechargeUtcTicks <= 0)
        {
            nextRechargeUtcTicks = GetNextRechargeUtcTicks(DateTime.UtcNow.Ticks);
        }

        PersistAndRefreshUI();
        return true;
    }

    public void ResetAfterSaveErased()
    {
        if (!EnsureInitialized())
        {
            return;
        }

        currentMaxEnergy = maxEnergy;
        currentEnergy = maxEnergy;
        nextRechargeUtcTicks = 0;
        PersistAndRefreshUI();
    }

    private bool InitializeEnergy()
    {
        if (isInitialized)
        {
            return true;
        }

        if (maxEnergy <= 0)
        {
            Debug.LogError("[EnergyManager] Max energy must be greater than zero.", this);
            return false;
        }

        double intervalTicks = (double)energyRechargeRate * TimeSpan.TicksPerSecond;
        if (double.IsNaN(intervalTicks)
            || double.IsInfinity(intervalTicks)
            || intervalTicks < 1
            || intervalTicks > DateTime.MaxValue.Ticks)
        {
            Debug.LogError("[EnergyManager] Recharge rate must be a valid positive number of seconds.", this);
            return false;
        }

        rechargeIntervalTicks = (long)Math.Ceiling(intervalTicks);

        DataManager dataManager = DataManager.Instance;
        if (dataManager == null)
        {
            Debug.LogError("[EnergyManager] Cannot initialize because no DataManager is available.", this);
            return false;
        }

        dataManager.Load();
        SaveData saveData = dataManager.GetSaveData();
        if (saveData == null)
        {
            Debug.LogError("[EnergyManager] Cannot initialize because no save data is available.", this);
            return false;
        }

        if (saveData.HasEnergyData)
        {
            currentMaxEnergy = saveData.MaxEnergy > 0 ? saveData.MaxEnergy : maxEnergy;
            currentEnergy = Mathf.Max(0, saveData.CurrentEnergy);
            nextRechargeUtcTicks = saveData.NextEnergyRechargeUtcTicks;
        }
        else
        {
            currentMaxEnergy = maxEnergy;
            currentEnergy = maxEnergy;
            nextRechargeUtcTicks = 0;
        }

        isInitialized = true;
        ProcessRecharge(DateTime.UtcNow.Ticks);
        PersistEnergyState();
        return true;
    }

    private bool EnsureInitialized()
    {
        return isInitialized || InitializeEnergy();
    }

    private void ApplyPendingRecharge()
    {
        if (ProcessRecharge(DateTime.UtcNow.Ticks))
        {
            PersistAndRefreshUI();
        }
    }

    private bool ProcessRecharge(long nowUtcTicks)
    {
        if (currentEnergy >= currentMaxEnergy)
        {
            bool hadRechargeTimer = nextRechargeUtcTicks != 0;
            nextRechargeUtcTicks = 0;
            return hadRechargeTimer;
        }

        if (nextRechargeUtcTicks <= 0)
        {
            nextRechargeUtcTicks = GetNextRechargeUtcTicks(nowUtcTicks);
            return true;
        }

        if (nowUtcTicks < nextRechargeUtcTicks)
        {
            return false;
        }

        // Catch up all intervals elapsed while the game was closed.
        long elapsedIntervals = 1 + (nowUtcTicks - nextRechargeUtcTicks) / rechargeIntervalTicks;
        long energyToMax = (long)currentMaxEnergy - currentEnergy;
        int energyToAdd = (int)Math.Min(energyToMax, elapsedIntervals);
        currentEnergy += energyToAdd;

        if (currentEnergy >= currentMaxEnergy)
        {
            nextRechargeUtcTicks = 0;
        }
        else
        {
            nextRechargeUtcTicks += elapsedIntervals * rechargeIntervalTicks;
        }

        return energyToAdd > 0;
    }

    private int GetSecondsUntilNextRecharge(long nowUtcTicks)
    {
        if (!isInitialized || currentEnergy >= currentMaxEnergy || nextRechargeUtcTicks <= 0)
        {
            return -1;
        }

        long remainingTicks = Math.Max(0, nextRechargeUtcTicks - nowUtcTicks);
        long remainingSeconds = (remainingTicks + TimeSpan.TicksPerSecond - 1) / TimeSpan.TicksPerSecond;
        return (int)Math.Min(int.MaxValue, remainingSeconds);
    }

    private long GetNextRechargeUtcTicks(long nowUtcTicks)
    {
        return Math.Min(DateTime.MaxValue.Ticks, nowUtcTicks + rechargeIntervalTicks);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (isInitialized)
        {
            RefreshUIRefs();
        }
    }

    private void RefreshUIRefs()
    {
        uiManager = FindFirstObjectByType<EnergyManagerUI>();
        if (uiManager != null)
        {
            uiManager.Initialize();
            lastDisplayedRechargeSecond = SecondsUntilNextRecharge;
        }
    }

    private void RefreshUI()
    {
        if (uiManager != null)
        {
            uiManager.RefreshCharge();
            lastDisplayedRechargeSecond = SecondsUntilNextRecharge;
        }
    }

    private void PersistAndRefreshUI()
    {
        PersistEnergyState();
        RefreshUI();
    }

    private void PersistEnergyState()
    {
        DataManager dataManager = DataManager.Instance;
        if (dataManager == null)
        {
            Debug.LogError("[EnergyManager] Cannot save energy because no DataManager is available.", this);
            return;
        }

        SaveData saveData = dataManager.GetSaveData();
        if (saveData == null)
        {
            Debug.LogError("[EnergyManager] Cannot save energy because no save data is available.", this);
            return;
        }

        saveData.HasEnergyData = true;
        saveData.CurrentEnergy = currentEnergy;
        saveData.MaxEnergy = currentMaxEnergy;
        saveData.NextEnergyRechargeUtcTicks = nextRechargeUtcTicks;
        dataManager.Save(saveData);
    }
}
