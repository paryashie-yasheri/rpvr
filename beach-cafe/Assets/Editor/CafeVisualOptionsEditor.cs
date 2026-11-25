using UnityEditor;

[CustomEditor(typeof(CafeVisualOptions))]
public sealed class CafeVisualOptionsEditor : Editor
{
    private void OnEnable() => Undo.undoRedoPerformed += Reapply;
    private void OnDisable() => Undo.undoRedoPerformed -= Reapply;
    private void Reapply() { if (target) ((CafeVisualOptions)target).Apply(); }
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("Independent mobile visual experiments. Disable this component to restore the original look. Summer sun changes the existing light/sky. Surface textures are small shared tiles. Canopy Shade approximates this fixed roof without shadow maps; it does not shade moving food or equipment.", MessageType.Info);
        serializedObject.Update();
        EditorGUI.BeginChangeCheck();
        DrawPropertiesExcluding(serializedObject, "m_Script");
        if (EditorGUI.EndChangeCheck())
        {
            serializedObject.ApplyModifiedProperties();
            ((CafeVisualOptions)target).Apply();
            if (!EditorApplication.isPlaying)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(((CafeVisualOptions)target).gameObject.scene);
        }
    }
}
