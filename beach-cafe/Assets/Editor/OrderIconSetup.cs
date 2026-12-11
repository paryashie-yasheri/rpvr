using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OrderIconSetup
{
    public static void Apply()
    {
        string folder = "Assets/BeachRestaurant/Art/RestockIcons/";
        string path = folder + "Burger.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        var order = Object.FindAnyObjectByType<OrderLabel>();
        order.burgerIcon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        order.friesIcon = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Fries.png");
        order.sodaIcon = AssetDatabase.LoadAssetAtPath<Sprite>(folder + "Cup.png");
        var pos = order.transform.position;
        order.transform.position = new Vector3(pos.x, 1.77f, pos.z);
        EditorUtility.SetDirty(order);
        EditorSceneManager.MarkSceneDirty(order.gameObject.scene);
        EditorSceneManager.SaveOpenScenes();
    }
}
