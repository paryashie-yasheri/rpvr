using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class PlaytestSceneSetup
{
    private const string ScenePath = "Assets/BeachRestaurant/Scenes/BeachRestaurant_Blockout.unity";
    private const string SupplyRoot = "Assets/BeachRestaurant/Models/Supplies/";
    private const string StationModelPath = SupplyRoot + "Ingredient Stock Station.fbx";
    private const float PlayerEyeHeight = 1.36144f;
    private const string BoldFontPath = "Assets/BeachRestaurant/Fonts/FiraSans-Bold.ttf";
    private static readonly Color BoardInk = new Color(0.055f, 0.16f, 0.18f);
    private static readonly Color BoardAccent = new Color(0.68f, 0.12f, 0.08f);

    [MenuItem("Beach Restaurant/Prepare Playtest Shift")]
    public static void Prepare()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before preparing the playtest scene.");
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        AssetDatabase.Refresh();

        var manager = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        if (!manager) throw new InvalidOperationException("The main scene needs a GameManager.");
        manager.shiftDurationSeconds = 180f;
        EditorUtility.SetDirty(manager);

        ConfigurePlayerStart();
        ConfigureOrderBoard();

        CafeMenuSceneSetup.Setup();
        ConfigureSupplyStation();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Playtest setup saved: three-minute cash shift, results screen, and ingredient restock station.");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    private static void ConfigureSupplyStation()
    {
        EnsureFolder(SupplyRoot.TrimEnd('/'));
        var supplies = new Dictionary<string, GameObject>
        {
            { "Bottom Bun", SaveSupplyPrefab("Bottom Bun", "Bottom Bun Supply.prefab") },
            { "Top Bun", SaveSupplyPrefab("Top Bun", "Top Bun Supply.prefab") },
            { "Patty", SaveSupplyPrefab("Patty", "Patty Supply.prefab") },
            { "Fries", SaveSupplyPrefab("Fries", "Raw Fries Supply.prefab") },
            { "Cup", SaveSupplyPrefab("Cup", "Empty Cup Supply.prefab") },
            { "Cup Lid", SaveSupplyPrefab("Cup Lid", "Cup Lid Supply.prefab") }
        };

        var workstations = GameObject.Find("Workstations");
        if (!workstations) throw new InvalidOperationException("Workstations root is missing from the main scene.");
        var existing = GameObject.Find("Ingredient Restock Station");
        if (existing) UnityEngine.Object.DestroyImmediate(existing);

        var station = new GameObject("Ingredient Restock Station");
        station.transform.SetParent(workstations.transform, false);
        station.transform.SetPositionAndRotation(new Vector3(-0.26f, 0.12f, 0.05f), Quaternion.Euler(0f, 180f, 0f));

        var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationModelPath);
        if (!modelPrefab) throw new InvalidOperationException("Import the Blender station FBX first: " + StationModelPath);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, station.scene);
        model.name = "Ingredient Stock Station Model";
        model.transform.SetParent(station.transform, false);
        ApplyMaterials(model);

        var body = station.AddComponent<BoxCollider>();
        body.center = new Vector3(0f, 0.30f, 0f);
        body.size = new Vector3(0.66f, 0.60f, 0.34f);

        // The cabinet stays below the wood counter, while its controls and pickup area sit on top.
        var deepTeal = AssetDatabase.LoadAssetAtPath<Material>("Assets/BeachRestaurant/Materials/Supplies/Supply Deep Teal.mat");
        CreateStationCube(station.transform, "Countertop Stock Controls", new Vector3(-0.26f, 1.40f, 0.12f),
            new Vector3(0.74f, 0.02f, 0.12f), deepTeal);
        CreateStationCube(station.transform, "Countertop Stock Control Fascia", new Vector3(-0.26f, 1.46f, 0.06f),
            new Vector3(0.74f, 0.16f, 0.02f), deepTeal);

        MoveModelPart(model.transform, "Output Shelf", new Vector3(0.40f, 1.04f, -0.25f));
        MoveModelPart(model.transform, "Output Shelf Grip", new Vector3(0.40f, 1.055f, -0.345f));
        MoveModelPart(model.transform, "Output Left Lip", new Vector3(0.09f, 1.08f, -0.25f));
        MoveModelPart(model.transform, "Output Right Lip", new Vector3(0.71f, 1.08f, -0.25f));
        MoveModelPart(model.transform, "Shelf Back Stop", new Vector3(0.40f, 1.084f, -0.156f));
        MoveModelPart(model.transform, "Shelf Caption", new Vector3(0.40f, 1.108f, -0.348f));
        HideModelPart(model.transform, "Front Control Panel");
        HideModelPart(model.transform, "Control Panel Inset");
        HideModelPart(model.transform, "Stock Label Plaque");
        HideModelPart(model.transform, "Stock Header");

        var shelfColliderObject = new GameObject("Output Shelf Collider");
        shelfColliderObject.transform.SetParent(station.transform, false);
        shelfColliderObject.transform.position = new Vector3(0.40f, 1.06f, -0.25f);
        var shelfCollider = shelfColliderObject.AddComponent<BoxCollider>();
        shelfCollider.size = new Vector3(0.62f, 0.035f, 0.18f);

        var outputPointObject = new GameObject("Output Spawn Point");
        outputPointObject.transform.SetParent(station.transform, false);
        outputPointObject.transform.position = new Vector3(0.40f, 1.12f, -0.25f);

        string[] names = { "BottomBunButton", "TopBunButton", "PattyButton", "FriesButton", "CupButton" };
        string[] labels = { "Bottom Bun", "Top Bun", "Patty", "Raw Fries", "Empty Cup" };
        string[] keys = { "Bottom Bun", "Top Bun", "Patty", "Fries", "Cup" };
        var slots = new RestockDispenser.SupplySlot[names.Length];
        for (int index = 0; index < names.Length; index++)
        {
            var buttonObject = FindChild(model.transform, names[index]);
            if (!buttonObject) throw new InvalidOperationException("The Blender station is missing button " + names[index]);
            var filter = buttonObject.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) throw new InvalidOperationException("Button mesh is missing: " + names[index]);

            var buttonPosition = buttonObject.transform.position;
            buttonObject.transform.position = new Vector3(buttonPosition.x, 1.49f, 0.045f);
            MoveModelPart(model.transform, names[index] + " Ring",
                new Vector3(buttonPosition.x, 1.49f, 0.055f));

            var label = FindChild(model.transform, names[index] + " Label");
            if (label)
            {
                label.position = new Vector3(buttonPosition.x, 1.425f, 0.045f);
                label.localScale *= 1.5f;
            }
            var labelBacker = FindChild(model.transform, names[index] + " Label Backer");
            if (labelBacker) labelBacker.position = new Vector3(buttonPosition.x, 1.425f, 0.055f);

            var collider = buttonObject.GetComponent<BoxCollider>();
            if (!collider) collider = buttonObject.gameObject.AddComponent<BoxCollider>();
            collider.center = filter.sharedMesh.bounds.center;
            collider.size = filter.sharedMesh.bounds.size + Vector3.one * 0.014f;

            var interactable = buttonObject.GetComponent<XRSimpleInteractable>();
            if (!interactable) interactable = buttonObject.gameObject.AddComponent<XRSimpleInteractable>();
            interactable.colliders.Clear();
            interactable.colliders.Add(collider);

            HoverOutlineSetup.Configure(buttonObject.gameObject);
            var button = buttonObject.GetComponent<HoverPressButton>();
            if (!button) button = buttonObject.gameObject.AddComponent<HoverPressButton>();
            button.pressVisual = buttonObject.transform;
            button.pressDepth = 0.003f;
            button.onPressed.Clear();
            EditorUtility.SetDirty(button);

            slots[index] = new RestockDispenser.SupplySlot
            {
                label = labels[index],
                button = button,
                ingredientPrefab = supplies[keys[index]],
                companionPrefab = keys[index] == "Cup" ? supplies["Cup Lid"] : null,
                companionOffset = keys[index] == "Cup" ? new Vector3(-0.15f, 0f, 0f) : Vector3.zero
            };
        }

        var dispenser = station.AddComponent<RestockDispenser>();
        dispenser.supplies = slots;
        dispenser.outputPoint = outputPointObject.transform;
        dispenser.outputArea = shelfCollider;
        EditorUtility.SetDirty(dispenser);
        EditorUtility.SetDirty(station);
    }

    private static void ConfigurePlayerStart()
    {
        var origin = UnityEngine.Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (!origin) throw new InvalidOperationException("The scene needs its XR Origin.");
        origin.RequestedTrackingOriginMode = Unity.XR.CoreUtils.XROrigin.TrackingOriginMode.NotSpecified;
        origin.CameraYOffset = PlayerEyeHeight;
        if (origin.CameraFloorOffsetObject)
        {
            var offset = origin.CameraFloorOffsetObject.transform.localPosition;
            origin.CameraFloorOffsetObject.transform.localPosition = new Vector3(offset.x, PlayerEyeHeight, offset.z);
            EditorUtility.SetDirty(origin.CameraFloorOffsetObject.transform);
        }
        EditorUtility.SetDirty(origin);
    }

    private static void ConfigureOrderBoard()
    {
        var order = UnityEngine.Object.FindAnyObjectByType<OrderLabel>();
        if (!order) throw new InvalidOperationException("The scene needs an OrderLabel on its text board.");
        var label = order.GetComponent<TextMesh>();
        if (!label) throw new InvalidOperationException("The text board needs its TextMesh component.");
        var font = AssetDatabase.LoadAssetAtPath<Font>(BoldFontPath);
        if (font) label.font = font;
        if (label.font) label.GetComponent<Renderer>().sharedMaterial = label.font.material;
        label.fontStyle = FontStyle.Bold;
        label.fontSize = 64;
        label.characterSize = 0.015f;
        label.color = BoardInk;
        label.alignment = TextAlignment.Center;
        label.anchor = TextAnchor.MiddleCenter;
        label.text = "ORDER";
        label.transform.position = new Vector3(0f, 1.66f, 0.26f);

        var oldTimer = GameObject.Find("Shift Timer");
        if (oldTimer) UnityEngine.Object.DestroyImmediate(oldTimer);
        var timerObject = new GameObject("Shift Timer");
        timerObject.transform.SetParent(order.transform.parent, true);
        timerObject.transform.SetPositionAndRotation(new Vector3(0.06f, 1.96f, 0.26f), label.transform.rotation);
        var timer = timerObject.AddComponent<TextMesh>();
        timer.font = font ? font : label.font;
        if (timer.font) timer.GetComponent<Renderer>().sharedMaterial = timer.font.material;
        timer.fontSize = 64;
        timer.characterSize = 0.015f;
        timer.fontStyle = FontStyle.Bold;
        timer.anchor = TextAnchor.MiddleCenter;
        timer.alignment = TextAlignment.Center;
        timer.color = BoardAccent;
        timer.text = "03:00";
        order.timerLabel = timer;

        var oldIcon = GameObject.Find("Shift Timer Icon");
        if (oldIcon) UnityEngine.Object.DestroyImmediate(oldIcon);
        var iconRoot = new GameObject("Shift Timer Icon");
        iconRoot.transform.SetParent(order.transform.parent, true);
        var accentMaterial = GetOrCreateMaterial("Playtest Clock Accent", BoardAccent, 0f, 0.2f);
        var inkMaterial = GetOrCreateMaterial("Playtest Clock Ink", BoardInk, 0f, 0.2f);
        var faceMaterial = GetOrCreateMaterial("Playtest Clock Face", new Color(0.99f, 0.96f, 0.86f), 0f, 0.2f);
        CreateClockPiece(iconRoot.transform, "Clock Accent", new Vector3(-0.45f, 1.96f, 0.282f),
            new Vector3(0.14f, 0.008f, 0.14f), accentMaterial, Quaternion.Euler(90f, 0f, 0f));
        CreateClockPiece(iconRoot.transform, "Clock Face", new Vector3(-0.45f, 1.96f, 0.271f),
            new Vector3(0.116f, 0.006f, 0.116f), faceMaterial, Quaternion.Euler(90f, 0f, 0f));
        CreateClockPiece(iconRoot.transform, "Clock Hand Minute", new Vector3(-0.437f, 1.969f, 0.258f),
            new Vector3(0.006f, 0.040f, 0.006f), inkMaterial, Quaternion.identity);
        CreateClockPiece(iconRoot.transform, "Clock Hand Hour", new Vector3(-0.438f, 1.949f, 0.257f),
            new Vector3(0.027f, 0.006f, 0.006f), inkMaterial, Quaternion.identity);
        EditorUtility.SetDirty(order);
    }

    private static void CreateClockPiece(Transform parent, string name, Vector3 worldPosition, Vector3 size,
        Material material, Quaternion rotation)
    {
        var piece = GameObject.CreatePrimitive(name.StartsWith("Clock Accent") || name.StartsWith("Clock Face")
            ? PrimitiveType.Cylinder : PrimitiveType.Cube);
        piece.name = name;
        piece.transform.SetParent(parent, true);
        piece.transform.SetPositionAndRotation(worldPosition, rotation);
        piece.transform.localScale = size;
        var collider = piece.GetComponent<Collider>();
        if (collider) UnityEngine.Object.DestroyImmediate(collider);
        var renderer = piece.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
    }

    private static GameObject SaveSupplyPrefab(string sourceName, string fileName)
    {
        var source = GameObject.Find(sourceName);
        if (!source) throw new InvalidOperationException("Ingredient source is missing: " + sourceName);
        string path = SupplyRoot + fileName;
        var prefab = PrefabUtility.SaveAsPrefabAsset(source, path);
        if (!prefab) throw new InvalidOperationException("Could not save ingredient prefab: " + path);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static void ApplyMaterials(GameObject model)
    {
        var materials = new Dictionary<string, Material>
        {
            { "Enamel Teal", GetOrCreateMaterial("Supply Enamel Teal", new Color(0.055f, 0.38f, 0.39f), 0.18f, 0.32f) },
            { "Deep Teal", GetOrCreateMaterial("Supply Deep Teal", new Color(0.025f, 0.15f, 0.16f), 0.22f, 0.34f) },
            { "Brushed Stainless", GetOrCreateMaterial("Supply Stainless Steel", new Color(0.62f, 0.70f, 0.72f), 0.76f, 0.25f) },
            { "Rubber and Recesses", GetOrCreateMaterial("Supply Dark Details", new Color(0.075f, 0.095f, 0.10f), 0.12f, 0.55f) },
            { "Warm Cream Lettering", GetOrCreateMaterial("Supply Cream Lettering", new Color(0.98f, 0.86f, 0.63f), 0.02f, 0.38f) },
            { "Coral Accent", GetOrCreateMaterial("Supply Coral Accent", new Color(0.96f, 0.24f, 0.16f), 0.08f, 0.30f) },
            { "Bun Button", GetOrCreateMaterial("Supply Bun Gold", new Color(0.90f, 0.56f, 0.22f), 0.04f, 0.31f) },
            { "Patty Button", GetOrCreateMaterial("Supply Patty Brown", new Color(0.34f, 0.13f, 0.065f), 0.04f, 0.34f) },
            { "Fries Button", GetOrCreateMaterial("Supply Fries Yellow", new Color(1f, 0.67f, 0.12f), 0.04f, 0.32f) },
            { "Cup Button", GetOrCreateMaterial("Supply Cup Blue", new Color(0.05f, 0.48f, 0.82f), 0.08f, 0.30f) }
        };

        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
        {
            var shared = renderer.sharedMaterials;
            for (int index = 0; index < shared.Length; index++)
                if (shared[index] && materials.TryGetValue(shared[index].name, out var material)) shared[index] = material;
            renderer.sharedMaterials = shared;
        }
    }

    private static void CreateStationCube(Transform parent, string name, Vector3 worldPosition, Vector3 size, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.SetPositionAndRotation(worldPosition, Quaternion.identity);
        cube.transform.localScale = size;
        var renderer = cube.GetComponent<MeshRenderer>();
        if (material) renderer.sharedMaterial = material;
    }

    private static void MoveModelPart(Transform root, string name, Vector3 worldPosition)
    {
        var part = FindChild(root, name);
        if (part) part.position = worldPosition;
    }

    private static void HideModelPart(Transform root, string name)
    {
        var part = FindChild(root, name);
        if (!part) return;
        var renderer = part.GetComponent<Renderer>();
        if (renderer) renderer.enabled = false;
    }

    private static Material GetOrCreateMaterial(string name, Color color, float metallic, float smoothness)
    {
        const string folder = "Assets/BeachRestaurant/Materials/Supplies";
        EnsureFolder(folder);
        string path = folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP/Lit shader is missing.");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Transform FindChild(Transform root, string name)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name) return child;
        return null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, leaf);
    }
}
