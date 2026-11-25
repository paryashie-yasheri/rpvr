using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OrderDeliverySceneSetup
{
    private const string TrayPrefabPath = "Assets/BeachRestaurant/Models/Tray/Serving Tray.prefab";

    [MenuItem("Beach Restaurant/Setup Order Delivery and Scoring")]
    public static void Setup()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before configuring order delivery.");

        var manager = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        var tray = UnityEngine.Object.FindAnyObjectByType<TrayContents>();
        var bellObject = GameObject.Find("Table Bell");
        var label = UnityEngine.Object.FindAnyObjectByType<OrderLabel>();
        var orderCard = GameObject.Find("Fixed Order Card");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TrayPrefabPath);
        if (!manager || !tray || !bellObject || !label || !orderCard || !prefab)
            throw new InvalidOperationException("The scene needs its GameManager, tray, Table Bell, order label, and Serving Tray prefab.");

        var bell = bellObject.GetComponent<HoverPressButton>();
        if (!bell) throw new InvalidOperationException("Configure the Table Bell with BellSceneSetup first.");
        var delivery = bellObject.GetComponent<OrderHandoffController>();
        if (!delivery) delivery = Undo.AddComponent<OrderHandoffController>(bellObject);
        delivery.manager = manager;
        delivery.bell = bell;
        delivery.activeTray = tray;
        delivery.trayPrefab = prefab;
        delivery.trayParent = tray.transform.parent;
        delivery.handoffOffset = new Vector3(0f, .32f, .48f);
        delivery.handoffDuration = 1.1f;

        manager.basePointsPerOrder = 100;
        manager.maximumTip = 50;
        manager.tipWindowSeconds = 90f;
        manager.finePerBadItem = 25;
        var textMesh = label.GetComponent<TextMesh>();
        // Keep the order card in its original near-ceiling position above the counter.
        label.transform.localPosition = new Vector3(0f, 1.79f, .27000004f);
        orderCard.transform.localPosition = new Vector3(0f, 1.75f, .32f);
        textMesh.characterSize = .008f;
        textMesh.lineSpacing = .82f;
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(delivery);
        EditorUtility.SetDirty(textMesh);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("Order delivery configured: base 100, up to 50 fast tip, and 25 fine per under/overcooked item.");
    }
}
