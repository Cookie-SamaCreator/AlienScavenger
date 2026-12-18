using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameSceneOrchestrator : MonoBehaviour
{
    private const string GameSceneName = "Game_Scene";
    private const float GridCellSize = 1f;

    [Header("Camera")]
    [SerializeField] private CinemachineCamera cinemachineCamera;
    [SerializeField] private Camera outputCamera;
    [SerializeField] private Transform cameraLeftLimit;
    [SerializeField] private Transform cameraRightLimit;

    [Header("Cannon")]
    [SerializeField] private Transform cannon;
    [SerializeField] private SpriteRenderer cannonRenderer;
    [SerializeField] private Transform cannonRail;
    [SerializeField] private SpriteRenderer cannonRailRenderer;
    [SerializeField] private Transform cannonRailTop;
    [SerializeField] private Transform cannonRailBottom;

    [Header("Layout Margins (world units)")]
    [SerializeField, Min(0f)] private float wreckMargin = 1f;
    [SerializeField, Min(0f)] private float cannonGap = 2f;
    [SerializeField, Min(0f)] private float cannonMargin = 1f;
    [SerializeField, Min(0f)] private float cannonVerticalMargin = 1f;
    [SerializeField, Min(0f)] private float cameraMargin = 2f;
    [SerializeField, Min(0.1f)] private float minimumOrthographicSize = 2f;
    [SerializeField, Min(0.1f)] private float maximumOrthographicSize = 100f;

    private PWG_Orchestrator subscribedWreckOrchestrator;
    private WreckGenerationResult appliedResult;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnsubscribeFromWreckOrchestrator();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!StringComparer.Ordinal.Equals(scene.name, GameSceneName))
            return;

        PWG_Orchestrator orchestrator = PWG_Orchestrator.Instance;
        if (orchestrator == null)
        {
            Debug.LogError(
                "[GameSceneOrchestrator] No active PWG_Orchestrator was found.",
                this);
            return;
        }

        SubscribeToWreckOrchestrator(orchestrator);
        if (orchestrator.GenerationResult != null)
            ApplyLayout(orchestrator, orchestrator.GenerationResult);
    }

    private void SubscribeToWreckOrchestrator(
        PWG_Orchestrator orchestrator)
    {
        if (subscribedWreckOrchestrator == orchestrator)
            return;

        UnsubscribeFromWreckOrchestrator();
        subscribedWreckOrchestrator = orchestrator;
        subscribedWreckOrchestrator.WreckGenerated += HandleWreckGenerated;
    }

    private void UnsubscribeFromWreckOrchestrator()
    {
        if (subscribedWreckOrchestrator != null)
        {
            subscribedWreckOrchestrator.WreckGenerated -=
                HandleWreckGenerated;
            subscribedWreckOrchestrator = null;
        }
    }

    private void HandleWreckGenerated(WreckGenerationResult result)
    {
        if (subscribedWreckOrchestrator != null)
            ApplyLayout(subscribedWreckOrchestrator, result);
    }

    private void ApplyLayout(
        PWG_Orchestrator orchestrator,
        WreckGenerationResult result)
    {
        if (result == null || result == appliedResult)
            return;

        if (!HasRequiredReferences() || !HasValidSettings())
            return;

        Transform wreckOrigin = orchestrator.PresentationRoot;
        if (wreckOrigin == null)
        {
            Debug.LogError(
                "[GameSceneOrchestrator] The PWG presentation root is unavailable.",
                this);
            return;
        }

        if (!TryGetWreckBounds(result, wreckOrigin, out Bounds wreckBounds))
        {
            Debug.LogError(
                "[GameSceneOrchestrator] The generated wreck has no usable bounds.",
                this);
            return;
        }

        wreckBounds.Expand(new Vector3(
            2f * wreckMargin,
            2f * wreckMargin,
            0f));

        float bottomY = wreckBounds.min.y - cannonVerticalMargin;
        float topY = wreckBounds.max.y + cannonVerticalMargin;
        if (!TryGetRailScaleY(topY - bottomY, out float railScaleY))
        {
            Debug.LogError(
                "[GameSceneOrchestrator] The cannon rail needs a sprite " +
                "with non-zero height and a valid parent scale.",
                this);
            return;
        }

        PositionCannon(wreckBounds);
        PositionCannonRail(bottomY, topY, railScaleY);
        FrameGameplay(wreckBounds);
        appliedResult = result;
    }

    private bool HasRequiredReferences()
    {
        if (cinemachineCamera == null ||
            outputCamera == null ||
            cameraLeftLimit == null ||
            cameraRightLimit == null ||
            cannon == null ||
            cannonRenderer == null ||
            cannonRail == null ||
            cannonRailRenderer == null ||
            cannonRailTop == null ||
            cannonRailBottom == null)
        {
            Debug.LogError(
                "[GameSceneOrchestrator] Assign the camera, camera markers, " +
                "cannon, rail, and rail endpoints in the Inspector.",
                this);
            return false;
        }

        if (cameraLeftLimit == cameraRightLimit ||
            cannonRailTop == cannonRailBottom)
        {
            Debug.LogError(
                "[GameSceneOrchestrator] Each pair of layout markers must " +
                "reference two different Transforms.",
                this);
            return false;
        }

        return true;
    }

    private bool HasValidSettings()
    {
        if (!IsFiniteNonNegative(wreckMargin) ||
            !IsFiniteNonNegative(cannonGap) ||
            !IsFiniteNonNegative(cannonMargin) ||
            !IsFiniteNonNegative(cannonVerticalMargin) ||
            !IsFiniteNonNegative(cameraMargin) ||
            !IsFinitePositive(minimumOrthographicSize) ||
            !IsFinitePositive(maximumOrthographicSize) ||
            maximumOrthographicSize < minimumOrthographicSize)
        {
            Debug.LogError(
                "[GameSceneOrchestrator] Layout margins and orthographic " +
                "size limits must be finite, non-negative, and ordered.",
                this);
            return false;
        }

        if (!outputCamera.orthographic || outputCamera.aspect <= 0f)
        {
            Debug.LogError(
                "[GameSceneOrchestrator] An orthographic output camera with " +
                "a valid aspect ratio is required.",
                this);
            return false;
        }

        return true;
    }

    private void PositionCannon(Bounds wreckBounds)
    {
        Vector3 cannonPosition = cannon.position;
        float targetRightEdge = wreckBounds.min.x - cannonGap;
        cannonPosition.x += targetRightEdge - cannonRenderer.bounds.max.x;
        cannonPosition.y = wreckBounds.center.y;
        cannon.position = cannonPosition;
    }

    private void PositionCannonRail(
        float bottomY,
        float topY,
        float railScaleY)
    {
        Vector3 cannonPosition = cannon.position;
        cannonPosition.y = Mathf.Clamp(
            (bottomY + topY) * 0.5f,
            bottomY,
            topY);
        cannon.position = cannonPosition;

        SetMarkerPosition(cannonRailBottom, cannon.position.x, bottomY);
        SetMarkerPosition(cannonRailTop, cannon.position.x, topY);

        Vector3 railPosition = cannonRail.position;
        railPosition.x = cannon.position.x;
        railPosition.y = (bottomY + topY) * 0.5f;
        cannonRail.position = railPosition;

        Vector3 railScale = cannonRail.localScale;
        railScale.y = railScaleY;
        cannonRail.localScale = railScale;
    }

    private bool TryGetRailScaleY(float targetHeight, out float scaleY)
    {
        scaleY = 0f;
        float spriteHeight = cannonRailRenderer.sprite != null
            ? cannonRailRenderer.sprite.bounds.size.y
            : 0f;
        float parentScaleY = cannonRail.parent != null
            ? Mathf.Abs(cannonRail.parent.lossyScale.y)
            : 1f;
        if (!IsFinitePositive(spriteHeight) ||
            !IsFinitePositive(parentScaleY) ||
            !IsFinitePositive(targetHeight))
        {
            return false;
        }

        scaleY = targetHeight / (spriteHeight * parentScaleY);
        return IsFinitePositive(scaleY);
    }

    private void FrameGameplay(Bounds wreckBounds)
    {
        Bounds frameBounds = wreckBounds;
        Bounds cannonBounds = cannonRenderer.bounds;
        cannonBounds.Expand(new Vector3(
            2f * cannonMargin,
            2f * cannonMargin,
            0f));
        frameBounds.Encapsulate(cannonBounds);
        frameBounds.Encapsulate(cannonRailRenderer.bounds);
        frameBounds.Expand(new Vector3(
            2f * cameraMargin,
            2f * cameraMargin,
            0f));

        SetMarkerPosition(
            cameraLeftLimit,
            frameBounds.min.x,
            frameBounds.center.y);
        SetMarkerPosition(
            cameraRightLimit,
            frameBounds.max.x,
            frameBounds.center.y);

        float requiredVerticalSize = frameBounds.size.y * 0.5f;
        float requiredHorizontalSize =
            frameBounds.size.x / (2f * outputCamera.aspect);
        float orthographicSize = Mathf.Clamp(
            Mathf.Max(requiredVerticalSize, requiredHorizontalSize),
            minimumOrthographicSize,
            maximumOrthographicSize);

        LensSettings lens = cinemachineCamera.Lens;
        lens.OrthographicSize = orthographicSize;
        cinemachineCamera.Lens = lens;
        cinemachineCamera.PreviousStateIsValid = false;
    }

    private static bool TryGetWreckBounds(
        WreckGenerationResult result,
        Transform origin,
        out Bounds worldBounds)
    {
        bool hasLocalBounds = false;
        Bounds localBounds = default;
        IReadOnlyWreckGrid grid = result.Grid;

        for (int y = 0; y < grid.Height; y++)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                if (!grid.GetCell(new GridCoordinates(x, y)).IsOccupied)
                    continue;

                EncapsulateLocalBounds(
                    ref localBounds,
                    ref hasLocalBounds,
                    x * GridCellSize,
                    y * GridCellSize,
                    (x + 1) * GridCellSize,
                    (y + 1) * GridCellSize);
            }
        }

        foreach (GeneratedObject generatedObject in result.GeneratedObjects)
        {
            if (generatedObject == null ||
                !generatedObject.OccupiesGrid ||
                !generatedObject.RotatedFootprint.HasValue)
            {
                continue;
            }

            GridSize footprint = generatedObject.RotatedFootprint.Value;
            EncapsulateLocalBounds(
                ref localBounds,
                ref hasLocalBounds,
                generatedObject.Position.X * GridCellSize,
                generatedObject.Position.Y * GridCellSize,
                (generatedObject.Position.X + footprint.Width) * GridCellSize,
                (generatedObject.Position.Y + footprint.Height) * GridCellSize);
        }

        if (!hasLocalBounds)
        {
            worldBounds = default;
            return false;
        }

        worldBounds = TransformBounds(localBounds, origin);
        return true;
    }

    private static void EncapsulateLocalBounds(
        ref Bounds bounds,
        ref bool hasBounds,
        float minX,
        float minY,
        float maxX,
        float maxY)
    {
        Bounds area = new Bounds(
            new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f),
            new Vector3(maxX - minX, maxY - minY, 0f));
        if (!hasBounds)
        {
            bounds = area;
            hasBounds = true;
        }
        else
        {
            bounds.Encapsulate(area);
        }
    }

    private static Bounds TransformBounds(Bounds bounds, Transform origin)
    {
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        Vector3 first = origin.TransformPoint(
            new Vector3(min.x, min.y, 0f));
        Bounds transformed = new Bounds(first, Vector3.zero);
        transformed.Encapsulate(origin.TransformPoint(
            new Vector3(min.x, max.y, 0f)));
        transformed.Encapsulate(origin.TransformPoint(
            new Vector3(max.x, min.y, 0f)));
        transformed.Encapsulate(origin.TransformPoint(
            new Vector3(max.x, max.y, 0f)));
        return transformed;
    }

    private static void SetMarkerPosition(
        Transform marker,
        float x,
        float y)
    {
        Vector3 position = marker.position;
        position.x = x;
        position.y = y;
        marker.position = position;
    }

    private static bool IsFiniteNonNegative(float value)
    {
        return !float.IsNaN(value) &&
               !float.IsInfinity(value) &&
               value >= 0f;
    }

    private static bool IsFinitePositive(float value)
    {
        return !float.IsNaN(value) &&
               !float.IsInfinity(value) &&
               value > 0f;
    }
}
