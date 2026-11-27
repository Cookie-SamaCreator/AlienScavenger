using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResourceDisplay : MonoBehaviour
{
    #region Configuration and state

    [Header("Resource Preview")]
    [SerializeField] private Image resourceIcon;
    [SerializeField] private TMP_Text resourceAmountText;
    [SerializeField] private RectTransform resourceDisplayContent;
    [SerializeField] private RectTransform resourceDisplayItems;
    [SerializeField, Min(0f)] private float resourceDisplayDuration = 3f;
    [SerializeField, Min(0f)] private float resourceSwapSpeed = 0.25f;

    [Header("Full Inventory")]
    [SerializeField] private Button fullDisplayButton;
    [SerializeField] private GameObject fullDisplayPanel;
    [SerializeField] private Transform fullDisplayContainer;
    [SerializeField] private ResourceSlotUI resourceSlotPrefab;
    [SerializeField] private Button closeDisplayButton;

    private readonly List<ResourceData> allResources = new();
    private int currentResourceIndex;
    private bool isInitialized;
    private Coroutine displayRoutine;

    #endregion

    #region Lifecycle

    private void OnEnable()
    {
        if (fullDisplayButton != null)
        {
            fullDisplayButton.onClick.AddListener(ToggleFullDisplay);
        }

        if (closeDisplayButton != null)
        {
            closeDisplayButton.onClick.AddListener(CloseFullDisplay);
        }

        if (isInitialized)
        {
            StartDisplayRoutine();
        }
    }

    private void Start()
    {
        if (!InitializeDisplay())
        {
            return;
        }

        isInitialized = true;
        if (allResources.Count > 0)
        {
            ShowCurrentResource();
            StartDisplayRoutine();
        }

    }

    private void OnDisable()
    {
        if (fullDisplayButton != null)
        {
            fullDisplayButton.onClick.RemoveListener(ToggleFullDisplay);
        }

        if (closeDisplayButton != null)
        {
            closeDisplayButton.onClick.RemoveListener(CloseFullDisplay);
        }

        if (displayRoutine != null)
        {
            StopCoroutine(displayRoutine);
            displayRoutine = null;
        }
    }

    #endregion

    #region Resource preview

    private bool InitializeDisplay()
    {
        if (resourceIcon == null || resourceAmountText == null
            || resourceDisplayContent == null || resourceDisplayItems == null)
        {
            Debug.LogError("[ResourceDisplay] Preview icon, amount text, viewport, and animated content must be assigned.", this);
            return false;
        }

        DataManager dataManager = DataManager.Instance;
        if (dataManager == null || GameManager.Instance == null)
        {
            Debug.LogError("[ResourceDisplay] DataManager and GameManager are required.", this);
            return false;
        }

        AddResources(dataManager.ResourceCatalog);
        AddResources(dataManager.LoadResources());
        if (allResources.Count == 0)
        {
            Debug.LogWarning("[ResourceDisplay] No ResourceData assets are configured.", this);
        }

        return true;
    }

    private void AddResources(IEnumerable<ResourceData> resources)
    {
        if (resources == null)
        {
            return;
        }

        foreach (ResourceData resource in resources)
        {
            if (resource != null && !allResources.Contains(resource))
            {
                allResources.Add(resource);
            }
        }
    }

    private void StartDisplayRoutine()
    {
        if (displayRoutine == null && allResources.Count > 1)
        {
            displayRoutine = StartCoroutine(AnimationLoop());
        }
    }

    private IEnumerator AnimationLoop()
    {
        while (true)
        {
            float elapsed = 0f;
            float displayDuration = Mathf.Max(0.01f, resourceDisplayDuration);
            while (elapsed < displayDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            RectTransform viewport = resourceDisplayContent;
            if (viewport.rect.height <= 0f || resourceSwapSpeed <= 0f)
            {
                ShowNextResource();
                continue;
            }

            Vector2 startPosition = resourceDisplayItems.anchoredPosition;
            float slideDistance = viewport.rect.height;
            Vector2 offscreenAbove = startPosition + Vector2.up * slideDistance;
            yield return SlideContent(startPosition, offscreenAbove);

            ShowNextResource();
            Vector2 offscreenBelow = startPosition - Vector2.up * slideDistance;
            resourceDisplayItems.anchoredPosition = offscreenBelow;
            yield return SlideContent(offscreenBelow, startPosition);
        }
    }

    private IEnumerator SlideContent(Vector2 start, Vector2 destination)
    {
        float elapsed = 0f;
        while (elapsed < resourceSwapSpeed)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / resourceSwapSpeed);
            progress = progress * progress * (3f - 2f * progress);
            resourceDisplayItems.anchoredPosition = Vector2.LerpUnclamped(start, destination, progress);
            yield return null;
        }

        resourceDisplayItems.anchoredPosition = destination;
    }

    private void ShowNextResource()
    {
        currentResourceIndex = (currentResourceIndex + 1) % allResources.Count;
        ShowCurrentResource();
    }

    private void ShowCurrentResource()
    {
        ResourceData resource = allResources[currentResourceIndex];
        resourceIcon.sprite = resource.resourceIcon;
        resourceIcon.enabled = resource.resourceIcon != null;
        resourceAmountText.SetText("{0}", GameManager.Instance.GetResourceAmount(resource));
    }

    #endregion

    #region Full inventory panel

    private void ToggleFullDisplay()
    {
        if (fullDisplayPanel == null)
        {
            Debug.LogError("[ResourceDisplay] Full inventory panel is not assigned.", this);
            return;
        }

        if (fullDisplayPanel.activeSelf)
        {
            CloseFullDisplay();
            return;
        }

        fullDisplayPanel.SetActive(true);
        RefreshFullDisplay();
    }

    public void CloseFullDisplay()
    {
        if (fullDisplayPanel == null)
        {
            Debug.LogError("[ResourceDisplay] Full inventory panel is not assigned.", this);
            return;
        }

        fullDisplayPanel.SetActive(false);
    }

    private void RefreshFullDisplay()
    {
        if (fullDisplayContainer == null || resourceSlotPrefab == null)
        {
            Debug.LogError("[ResourceDisplay] Full inventory container or slot prefab is not assigned.", this);
            return;
        }

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("[ResourceDisplay] Cannot show inventory because no GameManager is available.", this);
            return;
        }

        for (int i = fullDisplayContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(fullDisplayContainer.GetChild(i).gameObject);
        }

        foreach (ResourceData resource in allResources)
        {
            ResourceSlotUI slot = Instantiate(resourceSlotPrefab, fullDisplayContainer, false);
            slot.Initialize(resource.resourceIcon, gameManager.GetResourceAmount(resource));
        }
    }

    #endregion
}
