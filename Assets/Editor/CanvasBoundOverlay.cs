
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

[InitializeOnLoad]
public static class CanvasBoundsOverlay
{
    #region Editor Preferences

    private const string EnabledKey =
        "AlienSalvager.CanvasBounds.Enabled";

    private const string NestedKey =
        "AlienSalvager.CanvasBounds.Nested";

    private const string ThicknessKey =
        "AlienSalvager.CanvasBounds.Thickness";

    private const string ColorRKey =
        "AlienSalvager.CanvasBounds.ColorR";

    private const string ColorGKey =
        "AlienSalvager.CanvasBounds.ColorG";

    private const string ColorBKey =
        "AlienSalvager.CanvasBounds.ColorB";

    private const string ColorAKey =
        "AlienSalvager.CanvasBounds.ColorA";

    #endregion

    #region Cached Data

    private static readonly Vector3[] WorldCorners =
        new Vector3[4];

    private static readonly Vector3[] ClosedCorners =
        new Vector3[5];

    private static Canvas[] CachedCanvases;

    #endregion

    #region Settings

    private static bool IsEnabled
    {
        get => EditorPrefs.GetBool(EnabledKey, true);
        set => EditorPrefs.SetBool(EnabledKey, value);
    }

    private static bool IncludeNested
    {
        get => EditorPrefs.GetBool(NestedKey, false);
        set => EditorPrefs.SetBool(NestedKey, value);
    }

    private static float Thickness
    {
        get => EditorPrefs.GetFloat(ThicknessKey, 3f);
        set => EditorPrefs.SetFloat(ThicknessKey, value);
    }

    private static Color OutlineColor
    {
        get
        {
            return new Color(
                EditorPrefs.GetFloat(ColorRKey, 0f),
                EditorPrefs.GetFloat(ColorGKey, 1f),
                EditorPrefs.GetFloat(ColorBKey, 1f),
                EditorPrefs.GetFloat(ColorAKey, 1f)
            );
        }

        set
        {
            EditorPrefs.SetFloat(ColorRKey, value.r);
            EditorPrefs.SetFloat(ColorGKey, value.g);
            EditorPrefs.SetFloat(ColorBKey, value.b);
            EditorPrefs.SetFloat(ColorAKey, value.a);
        }
    }

    #endregion

    #region Initialization

    static CanvasBoundsOverlay()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        SceneView.duringSceneGui += OnSceneGUI;

        EditorApplication.hierarchyChanged -= InvalidateCanvasCache;
        EditorApplication.hierarchyChanged += InvalidateCanvasCache;
    }

    #endregion

    #region Scene Drawing

    private static void OnSceneGUI(SceneView sceneView)
    {
        if (!IsEnabled)
            return;

        Canvas[] canvases = GetCanvases();
        bool includeNested = IncludeNested;
        float thickness = Thickness;

        Color previousColor = Handles.color;
        CompareFunction previousZTest = Handles.zTest;

        try
        {
            Handles.color = OutlineColor;
            Handles.zTest = CompareFunction.Always;

            foreach (Canvas canvas in canvases)
            {
                if (!IsValidCanvas(canvas))
                    continue;

                if (!includeNested && !canvas.isRootCanvas)
                    continue;

                if (canvas.transform is not RectTransform rectTransform)
                    continue;

                DrawCanvasBounds(rectTransform, thickness);
            }
        }
        finally
        {
            Handles.color = previousColor;
            Handles.zTest = previousZTest;
        }
    }

    private static Canvas[] GetCanvases()
    {
        // Reuse the scan between repaints; hierarchy changes invalidate this cache.
        CachedCanvases ??= Resources.FindObjectsOfTypeAll<Canvas>();

        return CachedCanvases;
    }

    private static void InvalidateCanvasCache()
    {
        CachedCanvases = null;
    }

    private static bool IsValidCanvas(Canvas canvas)
    {
        if (canvas == null)
            return false;

        GameObject canvasObject = canvas.gameObject;

        if (!canvasObject.scene.IsValid())
            return false;

        if (!canvasObject.scene.isLoaded)
            return false;

        if (!canvasObject.activeInHierarchy)
            return false;

        return true;
    }

    private static void DrawCanvasBounds(
        RectTransform rectTransform,
        float thickness)
    {
        rectTransform.GetWorldCorners(WorldCorners);

        for (int i = 0; i < 4; i++)
        {
            ClosedCorners[i] = WorldCorners[i];
        }

        // Close the rectangle.
        ClosedCorners[4] = WorldCorners[0];

        Handles.DrawAAPolyLine(thickness, ClosedCorners);
    }

    #endregion

    #region Menu

    [MenuItem("Tools/Canvas Bounds/Toggle Overlay")]
    private static void ToggleOverlay()
    {
        IsEnabled = !IsEnabled;
        SceneView.RepaintAll();
    }

    [MenuItem("Tools/Canvas Bounds/Toggle Overlay", true)]
    private static bool ValidateToggleOverlay()
    {
        Menu.SetChecked(
            "Tools/Canvas Bounds/Toggle Overlay",
            IsEnabled
        );

        return true;
    }

    [MenuItem("Tools/Canvas Bounds/Settings")]
    private static void OpenSettings()
    {
        CanvasBoundsSettingsWindow.Open();
    }

    #endregion

    #region Public Settings API

    public static bool GetEnabled() => IsEnabled;

    public static bool GetNested() => IncludeNested;

    public static float GetThickness() => Thickness;

    public static Color GetColor() => OutlineColor;

    public static void SetEnabled(bool value)
    {
        IsEnabled = value;
        SceneView.RepaintAll();
    }

    public static void SetNested(bool value)
    {
        IncludeNested = value;
        SceneView.RepaintAll();
    }

    public static void SetThickness(float value)
    {
        Thickness = Mathf.Clamp(value, 1f, 10f);
        SceneView.RepaintAll();
    }

    public static void SetColor(Color value)
    {
        OutlineColor = value;
        SceneView.RepaintAll();
    }

    #endregion
}

public sealed class CanvasBoundsSettingsWindow : EditorWindow
{
    #region Window

    public static void Open()
    {
        CanvasBoundsSettingsWindow window =
            GetWindow<CanvasBoundsSettingsWindow>(
                "Canvas Bounds"
            );

        window.minSize = new Vector2(300f, 190f);
        window.Show();
    }

    #endregion

    #region GUI

    private void OnGUI()
    {
        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField(
            "Canvas Bounds Overlay",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space(8);

        DrawEnabledSetting();
        DrawNestedSetting();

        EditorGUILayout.Space(8);

        DrawThicknessSetting();
        DrawColorSetting();

        EditorGUILayout.Space(12);

        EditorGUILayout.HelpBox(
            "Displays Canvas RectTransform boundaries " +
            "permanently in the Scene View.",
            MessageType.Info
        );
    }

    private void DrawEnabledSetting()
    {
        bool currentValue =
            CanvasBoundsOverlay.GetEnabled();

        bool newValue = EditorGUILayout.Toggle(
            "Enable Overlay",
            currentValue
        );

        if (newValue != currentValue)
            CanvasBoundsOverlay.SetEnabled(newValue);
    }

    private void DrawNestedSetting()
    {
        bool currentValue =
            CanvasBoundsOverlay.GetNested();

        bool newValue = EditorGUILayout.Toggle(
            "Include Nested Canvas",
            currentValue
        );

        if (newValue != currentValue)
            CanvasBoundsOverlay.SetNested(newValue);
    }

    private void DrawThicknessSetting()
    {
        float currentValue =
            CanvasBoundsOverlay.GetThickness();

        float newValue = EditorGUILayout.Slider(
            "Line Thickness",
            currentValue,
            1f,
            10f
        );

        if (!Mathf.Approximately(newValue, currentValue))
            CanvasBoundsOverlay.SetThickness(newValue);
    }

    private void DrawColorSetting()
    {
        Color currentValue =
            CanvasBoundsOverlay.GetColor();

        Color newValue = EditorGUILayout.ColorField(
            "Outline Color",
            currentValue
        );

        if (newValue != currentValue)
            CanvasBoundsOverlay.SetColor(newValue);
    }

    #endregion
}
