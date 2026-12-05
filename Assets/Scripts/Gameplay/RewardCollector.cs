using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RewardCollector : Singleton<RewardCollector>
{
    [SerializeField] private GameObject rewardPanel;
    [SerializeField] private Transform rewardListContainer;
    [SerializeField] private ResourceSlotUI rewardSlotPrefab;
    [SerializeField] private Button closeRewardPanelButton;
    [SerializeField, Min(0f)] private float gameOverRewardDelay = 4f;

    private readonly List<ResourceInventoryEntry> collectedResources = new();
    private bool gameOver;
    private bool gameOverSequenceStarted;

    private void OnEnable()
    {
        if (closeRewardPanelButton != null)
        {
            closeRewardPanelButton.onClick.AddListener(CloseRewardPanel);
        }
    }

    private void OnDisable()
    {
        if (closeRewardPanelButton != null)
        {
            closeRewardPanelButton.onClick.RemoveListener(CloseRewardPanel);
        }
    }

    public bool CollectResource(ResourceData data, int amount)
    {
        if (data == null)
        {
            Debug.LogError("[RewardCollector] Cannot collect a reward without ResourceData.", this);
            return false;
        }

        if (amount <= 0)
        {
            Debug.LogWarning("[RewardCollector] Cannot collect a non-positive resource amount.", this);
            return false;
        }

        if (gameOver)
        {
            Debug.LogWarning("[RewardCollector] Cannot collect resources after game over.", this);
            return false;
        }

        foreach (ResourceInventoryEntry entry in collectedResources)
        {
            if (entry.Data != data)
            {
                continue;
            }

            if (entry.Amount > int.MaxValue - amount)
            {
                Debug.LogError($"[RewardCollector] Collected amount for '{data.name}' exceeds the inventory limit.", this);
                return false;
            }

            entry.Amount += amount;
            return true;
        }

        collectedResources.Add(new ResourceInventoryEntry(data, amount));
        return true;
    }

    public void GameOver()
    {
        if (gameOverSequenceStarted)
        {
            return;
        }

        gameOverSequenceStarted = true;
        StartCoroutine(FinalizeGameOver());
    }

    private IEnumerator FinalizeGameOver()
    {
        if (gameOverRewardDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(gameOverRewardDelay);
        }

        gameOver = true;
        DisplayRewardRecap();

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("[RewardCollector] Cannot grant collected rewards because no GameManager is available.", this);
            yield break;
        }

        bool addedAnyRewards = false;
        foreach (ResourceInventoryEntry entry in collectedResources)
        {
            if (!gameManager.AddResource(entry.Data, entry.Amount, false))
            {
                Debug.LogError($"[RewardCollector] Could not grant {entry.Amount} '{entry.Data.name}'.", this);
                continue;
            }

            addedAnyRewards = true;
        }

        if (addedAnyRewards)
        {
            gameManager.SaveProgress();
        }
    }

    private void DisplayRewardRecap()
    {
        if (collectedResources.Count == 0)
        {
            return;
        }

        if (rewardPanel == null)
        {
            Debug.LogError("[RewardCollector] Reward panel is not assigned.", this);
            return;
        }

        rewardPanel.SetActive(true);
        if (rewardListContainer == null || rewardSlotPrefab == null)
        {
            Debug.LogError("[RewardCollector] Reward list container and slot prefab must be assigned.", this);
            return;
        }

        for (int i = rewardListContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(rewardListContainer.GetChild(i).gameObject);
        }

        foreach (ResourceInventoryEntry entry in collectedResources)
        {
            ResourceSlotUI slot = Instantiate(rewardSlotPrefab, rewardListContainer, false);
            slot.Initialize(entry.Data.resourceIcon, entry.Amount, true);
        }
    }

    private void CloseRewardPanel()
    {
        MissionManager missionManager = MissionManager.Instance;
        if (missionManager == null)
        {
            Debug.LogError(
                "[RewardCollector] Cannot return to the Main Menu because no MissionManager is available.",
                this);
            return;
        }

        if (rewardPanel != null)
        {
            rewardPanel.SetActive(false);
        }

        missionManager.ReturnToMainMenu();
    }
}
