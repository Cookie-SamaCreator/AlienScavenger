using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum BackgroundDisplayMode
{
    WorldBackground,
    FullscreenOverlay
}

[DefaultExecutionOrder(-1000)]
public sealed class BackgroundController : Singleton<BackgroundController>
{
    private const int WorldBackgroundSortingOrder = short.MinValue;
    private const int FullscreenOverlaySortingOrder = short.MaxValue;
    private const float DefaultWorldPlaneDistance = 10f;

    [SerializeField, Min(0.1f)]
    private float worldPlaneDistance = DefaultWorldPlaneDistance;

    private SpriteRenderer worldRenderer;
    private Transform worldTransform;
    private Canvas overlayCanvas;
    private Image overlayImage;
    private RectTransform overlayImageRect;
    private Sprite currentSprite;
    private Camera targetCamera;
    private BackgroundDisplayMode displayMode;
    private Coroutine defaultBackgroundRoutine;
    private int sceneEntryVersion;
    private int commandVersion;
    private int lastCommandFrame = -1;
    private bool isVisible;
    private bool hasReportedMissingCamera;
    private Vector2 previousOverlayViewportSize;
    private Vector2 previousOverlayImageSize;
    private float previousOrthographicSize = float.NaN;
    private float previousFieldOfView = float.NaN;
    private float previousCameraAspect = float.NaN;
    private float previousPlaneDistance = float.NaN;
    private Sprite previousWorldSprite;

    public Sprite CurrentSprite => currentSprite;
    public bool IsVisible => isVisible;
    public BackgroundDisplayMode DisplayMode => displayMode;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
            return;

        CreateWorldBackground();
        CreateFullscreenOverlay();
        targetCamera = Camera.main;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (defaultBackgroundRoutine != null)
        {
            StopCoroutine(defaultBackgroundRoutine);
            defaultBackgroundRoutine = null;
        }
    }

    private void LateUpdate()
    {
        if (!isVisible)
            return;

        if (displayMode == BackgroundDisplayMode.WorldBackground)
            UpdateWorldBackground();
        else
            UpdateOverlayLayout();
    }

    public void ShowImage(Sprite sprite, BackgroundDisplayMode mode)
    {
        if (sprite == null)
            throw new ArgumentNullException(nameof(sprite));
        ValidateDisplayMode(mode);

        commandVersion++;
        lastCommandFrame = Time.frameCount;
        currentSprite = sprite;
        worldRenderer.sprite = sprite;
        overlayImage.sprite = sprite;
        previousWorldSprite = null;
        previousOverlayImageSize = Vector2.zero;
        displayMode = mode;
        isVisible = true;
        UpdatePresentationVisibility();
        RefreshPresentation();
    }

    public void SetImage(Sprite sprite)
    {
        if (sprite == null)
            throw new ArgumentNullException(nameof(sprite));

        commandVersion++;
        lastCommandFrame = Time.frameCount;
        currentSprite = sprite;
        worldRenderer.sprite = sprite;
        overlayImage.sprite = sprite;
        previousWorldSprite = null;
        previousOverlayImageSize = Vector2.zero;

        if (isVisible)
            RefreshPresentation();
    }

    public void SetDisplayMode(BackgroundDisplayMode mode)
    {
        ValidateDisplayMode(mode);

        commandVersion++;
        lastCommandFrame = Time.frameCount;
        displayMode = mode;
        if (isVisible)
        {
            UpdatePresentationVisibility();
            RefreshPresentation();
        }
    }

    private static void ValidateDisplayMode(BackgroundDisplayMode mode)
    {
        if (!Enum.IsDefined(typeof(BackgroundDisplayMode), mode))
        {
            throw new ArgumentOutOfRangeException(
                nameof(mode),
                mode,
                "Unsupported background display mode.");
        }
    }

    public void Hide()
    {
        commandVersion++;
        lastCommandFrame = Time.frameCount;
        isVisible = false;
        UpdatePresentationVisibility();
    }

    private void CreateWorldBackground()
    {
        GameObject backgroundObject = new("World Background");
        worldTransform = backgroundObject.transform;
        worldTransform.SetParent(transform, false);

        worldRenderer = backgroundObject.AddComponent<SpriteRenderer>();
        worldRenderer.sortingOrder = WorldBackgroundSortingOrder;
        worldRenderer.enabled = false;
    }

    private void CreateFullscreenOverlay()
    {
        GameObject canvasObject = new(
            "Fullscreen Background Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        overlayCanvas = canvasObject.GetComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = FullscreenOverlaySortingOrder;
        overlayCanvas.enabled = false;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject imageObject = new(
            "Fullscreen Background Image",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        imageObject.transform.SetParent(canvasObject.transform, false);

        overlayImage = imageObject.GetComponent<Image>();
        overlayImage.raycastTarget = true;
        overlayImage.preserveAspect = false;
        overlayImageRect = overlayImage.rectTransform;
        overlayImageRect.anchorMin = new Vector2(0.5f, 0.5f);
        overlayImageRect.anchorMax = new Vector2(0.5f, 0.5f);
        overlayImageRect.pivot = new Vector2(0.5f, 0.5f);
        overlayImageRect.anchoredPosition = Vector2.zero;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        targetCamera = Camera.main;
        hasReportedMissingCamera = false;
        previousOrthographicSize = float.NaN;
        previousFieldOfView = float.NaN;
        previousCameraAspect = float.NaN;

        if (isVisible)
            RefreshPresentation();

        if (defaultBackgroundRoutine != null)
            StopCoroutine(defaultBackgroundRoutine);

        int currentSceneEntry = ++sceneEntryVersion;
        int commandVersionAtEntry = commandVersion;
        bool commandIssuedDuringSceneLoad =
            lastCommandFrame == Time.frameCount;
        defaultBackgroundRoutine = StartCoroutine(
            ApplyDefaultBackgroundIfUncommanded(
                currentSceneEntry,
                commandVersionAtEntry,
                commandIssuedDuringSceneLoad));
    }

    private IEnumerator ApplyDefaultBackgroundIfUncommanded(
        int expectedSceneEntry,
        int expectedCommandVersion,
        bool commandIssuedDuringSceneLoad)
    {
        yield return null;

        if (expectedSceneEntry != sceneEntryVersion ||
            expectedCommandVersion != commandVersion ||
            commandIssuedDuringSceneLoad)
        {
            defaultBackgroundRoutine = null;
            yield break;
        }

        DataManager dataManager = DataManager.Instance;
        if (dataManager == null)
        {
            Debug.LogError(
                "[BackgroundController] No DataManager is available to provide " +
                "the default background wallpaper.",
                this);
            defaultBackgroundRoutine = null;
            yield break;
        }

        Sprite defaultWallpaper = dataManager.DefaultBackgroundWallpaper;
        if (defaultWallpaper == null)
        {
            Debug.LogError(
                "[BackgroundController] DataManager has no default background wallpaper assigned.",
                dataManager);
            defaultBackgroundRoutine = null;
            yield break;
        }

        ShowImage(defaultWallpaper, BackgroundDisplayMode.WorldBackground);
        defaultBackgroundRoutine = null;
    }

    private void RefreshPresentation()
    {
        if (!isVisible || currentSprite == null)
            return;

        UpdatePresentationVisibility();
        if (displayMode == BackgroundDisplayMode.WorldBackground)
            UpdateWorldBackground();
        else
            UpdateOverlayLayout();
    }

    private void UpdatePresentationVisibility()
    {
        bool showWorld = isVisible &&
                         displayMode == BackgroundDisplayMode.WorldBackground;
        bool showOverlay = isVisible &&
                           displayMode == BackgroundDisplayMode.FullscreenOverlay;
        worldRenderer.enabled = showWorld;
        overlayCanvas.enabled = showOverlay;
        overlayImage.raycastTarget = showOverlay;
    }

    private void UpdateWorldBackground()
    {
        if (!TryGetTargetCamera())
            return;

        float distance = Mathf.Max(0.1f, worldPlaneDistance);
        worldTransform.SetPositionAndRotation(
            targetCamera.transform.position +
            targetCamera.transform.forward * distance,
            targetCamera.transform.rotation);

        float orthographicSize = targetCamera.orthographic
            ? targetCamera.orthographicSize
            : -1f;
        float fieldOfView = targetCamera.orthographic
            ? -1f
            : targetCamera.fieldOfView;

        bool cameraViewChanged =
            !Mathf.Approximately(previousOrthographicSize, orthographicSize) ||
            !Mathf.Approximately(previousFieldOfView, fieldOfView) ||
            !Mathf.Approximately(previousCameraAspect, targetCamera.aspect) ||
            !Mathf.Approximately(previousPlaneDistance, distance) ||
            previousWorldSprite != currentSprite;
        if (!cameraViewChanged)
            return;

        float height = targetCamera.orthographic
            ? targetCamera.orthographicSize * 2f
            : 2f * distance *
              Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float width = height * targetCamera.aspect;
        Vector2 spriteSize = currentSprite.bounds.size;
        if (spriteSize.x <= Mathf.Epsilon || spriteSize.y <= Mathf.Epsilon)
        {
            Debug.LogError(
                "[BackgroundController] The assigned sprite has no usable dimensions.",
                this);
            return;
        }

        float coverScale = Mathf.Max(
            width / spriteSize.x,
            height / spriteSize.y);
        worldTransform.localScale = Vector3.one * coverScale;

        previousOrthographicSize = orthographicSize;
        previousFieldOfView = fieldOfView;
        previousCameraAspect = targetCamera.aspect;
        previousPlaneDistance = distance;
        previousWorldSprite = currentSprite;
    }

    private void UpdateOverlayLayout()
    {
        if (currentSprite == null)
            return;

        RectTransform canvasRect = overlayCanvas.GetComponent<RectTransform>();
        Vector2 viewportSize = canvasRect.rect.size;
        if (viewportSize.x <= 0f || viewportSize.y <= 0f)
            return;

        if (currentSprite.rect.width <= Mathf.Epsilon ||
            currentSprite.rect.height <= Mathf.Epsilon)
        {
            Debug.LogError(
                "[BackgroundController] The assigned sprite has no usable dimensions.",
                this);
            return;
        }

        float spriteAspect =
            currentSprite.rect.width / currentSprite.rect.height;
        float viewportAspect = viewportSize.x / viewportSize.y;
        Vector2 imageSize = spriteAspect >= viewportAspect
            ? new Vector2(viewportSize.y * spriteAspect, viewportSize.y)
            : new Vector2(viewportSize.x, viewportSize.x / spriteAspect);

        if (viewportSize == previousOverlayViewportSize &&
            imageSize == previousOverlayImageSize)
        {
            return;
        }

        overlayImageRect.sizeDelta = imageSize;
        previousOverlayViewportSize = viewportSize;
        previousOverlayImageSize = imageSize;
    }

    private bool TryGetTargetCamera()
    {
        if (targetCamera == null || !targetCamera.isActiveAndEnabled)
            targetCamera = Camera.main;

        if (targetCamera != null)
        {
            hasReportedMissingCamera = false;
            return true;
        }

        if (!hasReportedMissingCamera)
        {
            Debug.LogError(
                "[BackgroundController] World background mode requires an active Main Camera.",
                this);
            hasReportedMissingCamera = true;
        }

        return false;
    }
}
