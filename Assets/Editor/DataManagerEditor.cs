using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DataManager))]
public sealed class DataManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        if (GUILayout.Button("Reset Save File to Defaults"))
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Reset Save File",
                "This will replace the current save file with a new save using the DataManager's default values.",
                "Reset Save",
                "Cancel");

            if (confirmed)
            {
                ((DataManager)target).EraseSaveData();
            }
        }
    }
}
