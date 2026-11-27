using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ProjectileData))]
public sealed class ProjectileDataEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty isExplosive =
            serializedObject.FindProperty("isExplosive");
        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;

        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;

            if (property.propertyPath == "explosionData" &&
                !isExplosive.boolValue)
            {
                continue;
            }

            using (new EditorGUI.DisabledScope(property.propertyPath == "m_Script"))
            {
                EditorGUILayout.PropertyField(property, true);
            }
        }

        serializedObject.ApplyModifiedProperties();
    }
}
