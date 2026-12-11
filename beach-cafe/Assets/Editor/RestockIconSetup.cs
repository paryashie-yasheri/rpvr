using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RestockIconSetup
{
    [MenuItem("Beach Cafe/Apply Restock Icons")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
        var station = UnityEngine.Object.FindAnyObjectByType<RestockDispenser>();
        if (!station || station.supplies.Length != 5) throw new InvalidOperationException("Restock station with five buttons is required.");
        string[] names = { "BottomBun", "TopBun", "Patty", "Fries", "Cup" };
        for (int i = 0; i < names.Length; i++)
        {
            var button = station.supplies[i].button;
            if (!button) throw new InvalidOperationException("Missing restock button " + names[i]);
            string path = "Assets/BeachRestaurant/Art/RestockIcons/" + names[i] + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) throw new InvalidOperationException("Could not import " + path);
            var child = button.transform.Find("Ingredient Icon");
            var icon = child ? child.gameObject : new GameObject("Ingredient Icon");
            icon.transform.SetParent(button.transform, false);
            var bounds = button.GetComponent<Renderer>().bounds;
            icon.transform.position = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - .003f);
            icon.transform.rotation = Quaternion.identity;
            icon.transform.localScale = Vector3.one;
            var renderer = icon.GetComponent<SpriteRenderer>();
            if (!renderer) renderer = icon.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            float scale = .046f / sprite.bounds.size.x;
            Vector3 parentScale = button.transform.lossyScale;
            icon.transform.localScale = new Vector3(scale / Mathf.Abs(parentScale.x), scale / Mathf.Abs(parentScale.y), scale / Mathf.Abs(parentScale.z));
            EditorUtility.SetDirty(icon);
        }
        EditorSceneManager.MarkSceneDirty(station.gameObject.scene);
        EditorSceneManager.SaveOpenScenes();
    }
}
