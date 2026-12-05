using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MissionParameters))]
public sealed class MissionParametersEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("Identity", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.PropertyField(
                serializedObject.FindProperty("missionId"),
                new GUIContent("Mission ID"));
        }

        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("displayName"));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("description"));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("missionIcon"),
            new GUIContent("Mission Icon"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Generation", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("useRandomSeed"));

        SerializedProperty seed =
            serializedObject.FindProperty("seed");
        SerializedProperty useRandomSeed =
            serializedObject.FindProperty("useRandomSeed");
        using (new EditorGUI.DisabledScope(useRandomSeed.boolValue))
        {
            EditorGUILayout.PropertyField(seed);
        }

        SerializedProperty useDifficultySize =
            serializedObject.FindProperty("useDifficultySize");
        EditorGUILayout.PropertyField(useDifficultySize);
        using (new EditorGUI.DisabledScope(useDifficultySize.boolValue))
        {
            EditorGUILayout.PropertyField(
                serializedObject.FindProperty("gridWidth"),
                new GUIContent("Manual Grid Width"));
            EditorGUILayout.PropertyField(
                serializedObject.FindProperty("gridHeight"),
                new GUIContent("Manual Grid Height"));
        }
        DrawRandomizableField(
            "randomizeStructureType",
            "structureType");
        DrawRandomizableField(
            "randomizeCivilization",
            "civilization");
        DrawRandomizableField(
            "randomizeEnvironment",
            "environment");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Damage", EditorStyles.boldLabel);
        SerializedProperty generateDamage =
            serializedObject.FindProperty("generateDamage");
        EditorGUILayout.PropertyField(
            generateDamage);
        SerializedProperty damageIntensity =
            serializedObject.FindProperty("damageIntensity");
        if (!generateDamage.boolValue)
            damageIntensity.floatValue = 0f;
        using (new EditorGUI.DisabledScope(!generateDamage.boolValue))
        {
            EditorGUILayout.PropertyField(damageIntensity);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Mission", EditorStyles.boldLabel);
        DrawRandomizableField(
            "randomizeDifficulty",
            "difficulty");
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("energyCost"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Payload", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("maxPayloadSize"));

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawRandomizableField(
        string randomPropertyName,
        string valuePropertyName)
    {
        SerializedProperty randomize =
            serializedObject.FindProperty(randomPropertyName);
        SerializedProperty value =
            serializedObject.FindProperty(valuePropertyName);

        EditorGUILayout.PropertyField(randomize);
        using (new EditorGUI.DisabledScope(randomize.boolValue))
        {
            EditorGUILayout.PropertyField(value);
        }
    }
}
