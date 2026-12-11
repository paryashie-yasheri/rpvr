using UnityEditor;
using UnityEngine;

public static class BeachCafeAudioSetup
{
    [MenuItem("Beach Cafe/Setup Audio")]
    public static void Setup()
    {
        SetupPreparation("Assets/BeachRestaurant/Models/Supplies/Patty Supply.prefab", "Assets/BeachRestaurant/Audio/SFX/PattySizzle_loop.mp3", .52f);
        SetupPreparation("Assets/BeachRestaurant/Models/Supplies/Raw Fries Supply.prefab", "Assets/BeachRestaurant/Audio/SFX/PattySizzle_loop.mp3", .35f);
        SetupPreparation("Assets/BeachRestaurant/Models/SodaCup/Soda Cup.prefab", "Assets/BeachRestaurant/Audio/SFX/SodaPour.mp3", .8f);
        var prefabPath = "Assets/BeachRestaurant/Scenes/BeachRestaurant_Blockout.unity";
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(prefabPath);
        var handoff = Object.FindAnyObjectByType<OrderHandoffController>();
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/BeachRestaurant/Audio/SFX/PerfectOrder.mp3");
        if (handoff && clip) { Undo.RecordObject(handoff, "Set perfect order audio"); handoff.perfectOrderClip = clip; EditorUtility.SetDirty(handoff); }
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
    }

    private static void SetupPreparation(string path, string clipPath, float volume)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        var behaviour = root.GetComponent<MonoBehaviour>();
        PreparationAudio audio = root.GetComponent<PreparationAudio>();
        if (!audio) audio = root.AddComponent<PreparationAudio>();
        audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        audio.volume = volume;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
