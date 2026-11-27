using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Cannon;

/// <summary>Coordinates scene-specific UI and keeps its displayed state current.</summary>
public class UIManager : Singleton<UIManager>
{
    #region Constants and scene references

    private const string MAIN_MENU_STRING = "MainMenu_Scene";
    private const string GAME_SCENE_STRING = "Game_Scene";

    private UIMainMenuSceneReferences mainMenuSceneReferences;
    private UIGameSceneReferences gameSceneReferences;
    private int displayedChargePercent = -1;

    private TMP_Text creditsText;

    #endregion

    #region Lifecycle and scene setup

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnbindGameSceneButtonListeners();
        UnbindMainMenuSceneButtonListeners();
    }

    private void Start()
    {
        RefreshSceneReferences();
    }

    private void Update()
    {
        RefreshPlayButtonState();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshSceneReferences(scene);
    }

    /// <summary>Refreshes scene-specific UI references for the active scene.</summary>
    public void RefreshSceneReferences()
    {
        RefreshSceneReferences(SceneManager.GetActiveScene());
    }

    private void RefreshSceneReferences(Scene scene)
    {
        UnbindGameSceneButtonListeners();
        UnbindMainMenuSceneButtonListeners();
        gameSceneReferences = null;
        mainMenuSceneReferences = null;
        creditsText = null;
        // A newly loaded scene needs its charge label updated even if the percent is unchanged.
        displayedChargePercent = -1;

        if (scene.name == GAME_SCENE_STRING)
        {
            HandleGameScene();
        }
        else if (scene.name == MAIN_MENU_STRING)
        {
            HandleMainMenuScene();
        }
    }

    #endregion

    #region Game scene UI

    private void HandleGameScene()
    {
        gameSceneReferences = FindFirstObjectByType<UIGameSceneReferences>();
        if (gameSceneReferences == null)
        {
            return;
        }

        BindGameSceneButtonListeners();

        if (gameSceneReferences.QuitButton != null)
        {
            gameSceneReferences.QuitButton.gameObject.SetActive(false);
        }

        BindCreditsDisplay(gameSceneReferences.CreditsText);
        RefreshResourcesDisplay();
    }

    private void BindGameSceneButtonListeners()
    {
        AddButtonListener(gameSceneReferences.QuitButton, QuitGame);
        AddButtonListener(gameSceneReferences.MoveRotateButton, LockRotatePosition);
    }

    private void UnbindGameSceneButtonListeners()
    {
        if (gameSceneReferences == null)
        {
            return;
        }

        RemoveButtonListener(gameSceneReferences.QuitButton, QuitGame);
        RemoveButtonListener(gameSceneReferences.MoveRotateButton, LockRotatePosition);
    }

    /// <summary>Displays the current credits.</summary>
    public void RefreshCredits(int credits)
    {
        if (creditsText == null)
        {
            return;
        }

        creditsText.SetText("{0}", credits);
    }

    /// <summary>Reveals the quit button after the game ends.</summary>
    public void GameOver()
    {
        RewardCollector rewardCollector = RewardCollector.Instance;
        if (rewardCollector == null)
        {
            Debug.LogError("[UIManager] Cannot finalize level rewards because no RewardCollector is available.", this);
        }
        else
        {
            rewardCollector.GameOver();
        }

        if (gameSceneReferences == null || gameSceneReferences.QuitButton == null)
        {
            return;
        }

        gameSceneReferences.QuitButton.gameObject.SetActive(true);
    }

    /// <summary>Updates the move/rotate button icon for the active cannon mode.</summary>
    public void ToggleMoveRotateButton(bool isMoveMode)
    {
        if (gameSceneReferences == null || gameSceneReferences.MoveRotateButtonImage == null)
        {
            return;
        }

        gameSceneReferences.MoveRotateButtonImage.sprite = isMoveMode
            ? gameSceneReferences.RotateButtonSprite
            : gameSceneReferences.MoveButtonSprite;
    }

    /// <summary>Creates the UI slots for the cannon's available payloads.</summary>
    public void InitializeCannonUI(PayloadEntry[] payloads)
    {
        if (gameSceneReferences == null || gameSceneReferences.PayloadUI == null)
        {
            return;
        }

        gameSceneReferences.PayloadUI.Initialize(payloads);
    }

    /// <summary>Refreshes the cannon-related UI using the current gameplay state.</summary>
    public void RefreshCannonUI(
        PayloadEntry selectedPayload,
        bool isCharging,
        bool isShotDelayActive,
        float chargeRatio,
        bool isOutOfAmmo)
    {
        if (gameSceneReferences == null)
        {
            return;
        }

        if (gameSceneReferences.PayloadUI != null)
        {
            gameSceneReferences.PayloadUI.Refresh(selectedPayload);
        }

        bool hasPayload = selectedPayload != null;
        if (gameSceneReferences.MoveRotateButton != null)
        {
            gameSceneReferences.MoveRotateButton.interactable = hasPayload
                && !isCharging
                && !isShotDelayActive;
        }

        if (gameSceneReferences.ShootButton != null)
        {
            gameSceneReferences.ShootButton.interactable = hasPayload && !isShotDelayActive;
        }

        RefreshCannonChargeUI(
            isCharging,
            isShotDelayActive,
            chargeRatio,
            isOutOfAmmo);

        if (isOutOfAmmo)
        {
            GameOver();
        }
    }

    /// <summary>Updates the cannon's charge text and bar.</summary>
    public void RefreshCannonChargeUI(
        bool isCharging,
        bool isShotDelayActive,
        float chargeRatio,
        bool isOutOfAmmo)
    {
        if (gameSceneReferences == null)
        {
            return;
        }

        if (gameSceneReferences.PowerText != null)
        {
            if (isOutOfAmmo || isShotDelayActive || !isCharging)
            {
                displayedChargePercent = -1;
                gameSceneReferences.PowerText.text = isOutOfAmmo
                    ? "Out of ammo"
                    : isShotDelayActive ? "Reloading..." : "Hold to fire";
            }
            else
            {
                int chargePercent = Mathf.RoundToInt(chargeRatio * 100f);
                // Avoid rewriting the text while the rounded percentage is unchanged.
                if (chargePercent != displayedChargePercent)
                {
                    displayedChargePercent = chargePercent;
                    gameSceneReferences.PowerText.text = $"Power: {chargePercent}%";
                }
            }
        }

        if (gameSceneReferences.ChargeBarFillSlider != null)
        {
            gameSceneReferences.ChargeBarFillSlider.value = isCharging ? chargeRatio : 0f;
        }
    }

    /// <summary>Rebuilds the resource slots from the player's current inventory.</summary>
    public void RefreshResourcesDisplay()
    {
        if (gameSceneReferences == null)
        {
            return;
        }

        Transform slotsContainer = gameSceneReferences.ResourceSlotsContainer;
        ResourceSlotUI slotPrefab = gameSceneReferences.ResourceSlotPrefab;
        if (slotsContainer == null || slotPrefab == null)
        {
            return;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("[UIManager] Cannot create resources display because no GameManager is available.", this);
            return;
        }

        for (int i = slotsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(slotsContainer.GetChild(i).gameObject);
        }

        foreach (ResourceInventoryEntry entry in gameManager.PlayerResources)
        {
            if (entry == null || entry.Data == null || entry.Amount <= 0)
            {
                continue;
            }

            ResourceSlotUI display = Instantiate(slotPrefab, slotsContainer, false);
            display.Initialize(entry.Data.resourceIcon, entry.Amount);
        }
    }

    #endregion

    #region Shared actions

    private static void AddButtonListener(Button button, UnityAction listener)
    {
        if (button != null)
        {
            button.onClick.AddListener(listener);
        }
    }

    private static void RemoveButtonListener(Button button, UnityAction listener)
    {
        if (button != null)
        {
            button.onClick.RemoveListener(listener);
        }
    }

    private void BindCreditsDisplay(TMP_Text sceneCreditsText)
    {
        creditsText = sceneCreditsText;
        GameManager gameManager = GameManager.Instance;
        if (gameManager != null)
        {
            RefreshCredits(gameManager.Credits);
        }
    }

    private void LockRotatePosition()
    {
        if (Cannon.Instance != null)
        {
            Cannon.Instance.LockRotatePosition();
        }
        else
        {
            Debug.LogError("[UIManager] Cannot change cannon mode because no Cannon is available.", this);
        }
    }

    private void QuitGame()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.Quit();
        }
        else
        {
            Debug.LogError("[UIManager] Cannot quit because no GameManager is available.", this);
        }
    }

    #endregion

    #region Main menu scene

    private void HandleMainMenuScene()
    {
        mainMenuSceneReferences = FindFirstObjectByType<UIMainMenuSceneReferences>();

        if (mainMenuSceneReferences == null)
        {
            Debug.LogError("[UIManager.HandleMainMenuScene] No Main Menu references found.", this);
            return;
        }

        BindMainMenuSceneButtonListeners();
        BindCreditsDisplay(mainMenuSceneReferences.CreditsText);
        RefreshPlayButtonState();
    }

    private void BindMainMenuSceneButtonListeners()
    {
        AddButtonListener(mainMenuSceneReferences.PlayGameButton, HandlePlayButton);
        AddButtonListener(mainMenuSceneReferences.QuitButton, QuitGame);
    }

    private void UnbindMainMenuSceneButtonListeners()
    {
        if (mainMenuSceneReferences == null)
        {
            return;
        }

        RemoveButtonListener(mainMenuSceneReferences.PlayGameButton, HandlePlayButton);
        RemoveButtonListener(mainMenuSceneReferences.QuitButton, QuitGame);
    }

    private void HandlePlayButton()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("[UIManager] Cannot start the game because no GameManager is available.", this);
            return;
        }

        EnergyManager energyManager = EnergyManager.Instance;
        if (energyManager == null)
        {
            Debug.LogError("[UIManager] Cannot start the game because no EnergyManager is available.", this);
            return;
        }

        if (!energyManager.TrySpendEnergy())
        {
            RefreshPlayButtonState();
            return;
        }

        RefreshPlayButtonState();
        gameManager.PlayGame();
    }

    private void RefreshPlayButtonState()
    {
        if (mainMenuSceneReferences == null || mainMenuSceneReferences.PlayGameButton == null)
        {
            return;
        }

        EnergyManager energyManager = EnergyManager.Instance;
        bool canPlay = energyManager != null && energyManager.CurrentEnergy > 0;
        Button playButton = mainMenuSceneReferences.PlayGameButton;
        if (playButton.interactable != canPlay)
        {
            playButton.interactable = canPlay;
        }
    }

    #endregion
}
