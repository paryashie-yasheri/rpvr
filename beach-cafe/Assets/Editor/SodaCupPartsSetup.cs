using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class SodaCupPartsSetup
{
    private const string Root = "Assets/BeachRestaurant/Models/SodaCup/";
    private const float LidHeight = 0.177133f;

    [MenuItem("Beach Restaurant/Setup Separate Cup And Lid")]
    public static void Setup()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
        AssetDatabase.Refresh();
        var cup = GameObject.Find("Cup");
        if (!cup) throw new System.InvalidOperationException("Cup is missing.");
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "SodaCupSeparated.fbx");
        if (!asset) throw new System.InvalidOperationException("Separated cup FBX is missing.");
        var oldModel = cup.transform.Find("Soda Cup Model");
        if (oldModel) Object.DestroyImmediate(oldModel.gameObject);
        foreach (var name in new[] { "CupBody", "Cup Collision", "Lid Anchor", "Fill Anchor" })
        {
            var old = cup.transform.Find(name);
            if (old) Object.DestroyImmediate(old.gameObject);
        }
        foreach (var shape in cup.GetComponents<Collider>()) Object.DestroyImmediate(shape);
        if (cup.GetComponent<MeshRenderer>()) cup.GetComponent<MeshRenderer>().enabled = false;
        cup.transform.localScale = Vector3.one;
        AddVisual(asset, "CupBody", cup.transform);
        ConfigureCupCollider(cup);
        var assembly = cup.GetComponent<SodaCupAssembly>() ?? cup.AddComponent<SodaCupAssembly>();
        assembly.lidAnchor = Anchor(cup.transform, "Lid Anchor", LidHeight);
        assembly.fillAnchor = Anchor(cup.transform, "Fill Anchor", .169f);
        ConfigureGrab(cup, .30f);
        SodaSceneSetup.Configure(cup);
        SodaFillingSceneSetup.ConfigureCup(cup);
        var cupOutline = cup.GetComponent<HoverOutline>();
        if (cupOutline) cupOutline.targetRenderers = System.Array.Empty<Renderer>();
        CounterModelsSetup.SavePrefab(cup, Root + "Soda Cup.prefab");
        var previousLid = GameObject.Find("Cup Lid");
        if (previousLid) Object.DestroyImmediate(previousLid);
        var lid = new GameObject("Cup Lid");
        lid.transform.SetPositionAndRotation(cup.transform.position + cup.transform.right * .19f, cup.transform.rotation);
        AddVisual(asset, "CupLid", lid.transform);
        ConfigureLidCollider(lid);
        lid.AddComponent<SodaCupLid>();
        ConfigureGrab(lid, .05f);
        var outline = cup.GetComponent<InteractableOutline>();
        if (outline) lid.AddComponent<InteractableOutline>();
        CounterModelsSetup.SavePrefab(lid, Root + "Soda Cup Lid.prefab");
        SodaFillingSceneSetup.ConfigureDispenser();
        EditorSceneManager.MarkSceneDirty(cup.scene);
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
    }

    public static void ConfigureCupCollider(GameObject cup)
    {
        ReplaceCollider(cup, "Cup Collision", CollisionMesh("CupCollision", .043f, .058f, .002f, .182f));
    }

    public static void ConfigureLidCollider(GameObject lid)
    {
        ReplaceCollider(lid, "Lid Collision", CollisionMesh("LidCollision", .061f, .061f, .001f, .011f));
    }

    private static void ReplaceCollider(GameObject item, string name, Mesh mesh)
    {
        foreach (var shape in item.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(shape);
        var old = item.transform.Find(name);
        if (old) Object.DestroyImmediate(old.gameObject);
        var collision = new GameObject(name);
        collision.transform.SetParent(item.transform, false);
        var collider = collision.AddComponent<MeshCollider>();
        collider.sharedMesh = mesh;
        collider.convex = true;
        collider.contactOffset = .001f;
        var grab = item.GetComponent<XRGrabInteractable>();
        if (!grab) return;
        grab.colliders.Clear();
        grab.colliders.Add(collider);
        EditorUtility.SetDirty(grab);
    }

    private static Mesh CollisionMesh(string name, float bottomRadius, float topRadius, float bottom, float top)
    {
        const int segments = 12;
        var vertices = new Vector3[segments * 2];
        var triangles = new System.Collections.Generic.List<int>();
        for (int index = 0; index < segments; index++)
        {
            float angle = index * Mathf.PI * 2f / segments;
            var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            vertices[index] = direction * bottomRadius + Vector3.up * bottom;
            vertices[index + segments] = direction * topRadius + Vector3.up * top;
            int next = (index + 1) % segments;
            triangles.AddRange(new[] { index, index + segments, next + segments, index, next + segments, next });
        }
        for (int index = 1; index < segments - 1; index++)
            triangles.AddRange(new[] { 0, index, index + 1, segments, segments + index + 1, segments + index });
        string path = Root + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, path);
        }
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Transform Anchor(Transform parent, string name, float height)
    {
        var anchor = new GameObject(name).transform;
        anchor.SetParent(parent, false);
        anchor.localPosition = Vector3.up * height;
        return anchor;
    }

    private static GameObject AddVisual(GameObject asset, string name, Transform parent)
    {
        MeshFilter source = null;
        foreach (var mesh in asset.GetComponentsInChildren<MeshFilter>())
            if (mesh.name == name) source = mesh;
        if (!source) throw new System.InvalidOperationException("FBX part missing: " + name);
        var visual = Object.Instantiate(source.gameObject, parent, false);
        visual.name = name;
        visual.transform.localPosition = Vector3.zero;
        var renderer = visual.GetComponent<MeshRenderer>();
        var materials = renderer.sharedMaterials;
        for (int index = 0; index < materials.Length; index++)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Root + materials[index].name + ".mat");
            if (material) materials[index] = material;
        }
        renderer.sharedMaterials = materials;
        return visual;
    }

    private static void ConfigureGrab(GameObject item, float mass)
    {
        var body = item.GetComponent<Rigidbody>();
        if (!body) body = item.AddComponent<Rigidbody>();
        body.mass = mass;
        body.isKinematic = false;
        body.useGravity = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var grab = item.GetComponent<XRGrabInteractable>();
        if (!grab) grab = item.AddComponent<XRGrabInteractable>();
        grab.useDynamicAttach = true;
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        grab.colliders.Clear();
        foreach (var shape in item.GetComponentsInChildren<Collider>())
            if (!shape.isTrigger) grab.colliders.Add(shape);
    }
}
