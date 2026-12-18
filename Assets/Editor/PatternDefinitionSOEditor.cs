using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PatternDefinitionSO))]
public sealed class PatternDefinitionSOEditor : Editor
{
    private StructuralElementDefinitionSO paintElement;
    private Vector2 gridScroll;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("id"));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("displayName"));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("category"));

        SerializedProperty dimensions =
            serializedObject.FindProperty("dimensions");
        EditorGUI.BeginChangeCheck();
        EditorGUILayout.PropertyField(dimensions);
        bool dimensionsChanged = EditorGUI.EndChangeCheck();
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("allowedRotations"));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("selectionWeight"));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("tags"), true);
        serializedObject.ApplyModifiedProperties();

        PatternDefinitionSO pattern =
            (PatternDefinitionSO)target;
        if (dimensionsChanged)
        {
            Undo.RecordObject(pattern, "Resize Wreck Pattern");
            pattern.SetDimensions(pattern.Dimensions);
            EditorUtility.SetDirty(pattern);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Paint Pattern", EditorStyles.boldLabel);
        paintElement = (StructuralElementDefinitionSO)
            EditorGUILayout.ObjectField(
                "Paint Element",
                paintElement,
                typeof(StructuralElementDefinitionSO),
                false);
        EditorGUILayout.HelpBox(
            "Left-click paints the selected element. Right-click clears a cell.",
            MessageType.Info);

        gridScroll = EditorGUILayout.BeginScrollView(
            gridScroll,
            GUILayout.MinHeight(120f),
            GUILayout.MaxHeight(420f));
        for (int y = pattern.Dimensions.y - 1; y >= 0; y--)
        {
            EditorGUILayout.BeginHorizontal();
            for (int x = 0; x < pattern.Dimensions.x; x++)
                DrawCell(pattern, x, y);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }

    private void DrawCell(
        PatternDefinitionSO pattern,
        int x,
        int y)
    {
        StructuralElementDefinitionSO element =
            pattern.GetStructuralElementAt(x, y);
        Rect rect = GUILayoutUtility.GetRect(
            28f,
            28f,
            GUILayout.ExpandWidth(false));
        Color previousColor = GUI.color;
        GUI.color = element != null
            ? new Color(0.55f, 0.8f, 0.6f)
            : Color.white;
        GUI.Box(
            rect,
            new GUIContent(
                element != null ? "■" : "+",
                element != null ? element.name : $"Cell {x}, {y}"));
        GUI.color = previousColor;

        Event current = Event.current;
        if (current.type != EventType.MouseDown ||
            !rect.Contains(current.mousePosition) ||
            (current.button != 0 && current.button != 1))
        {
            return;
        }

        Undo.RecordObject(pattern, "Paint Wreck Pattern");
        if (current.button == 1)
            pattern.ClearCell(x, y);
        else if (paintElement != null)
            pattern.PaintCell(x, y, paintElement);
        else
            return;

        EditorUtility.SetDirty(pattern);
        current.Use();
        Repaint();
    }
}
