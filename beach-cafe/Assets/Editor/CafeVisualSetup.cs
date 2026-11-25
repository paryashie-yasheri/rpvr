using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CafeVisualSetup
{
    const string Folder = "Assets/BeachRestaurant/VisualExperiments";

    [MenuItem("Beach Restaurant/Visual Experiments/Install First Pass")]
    public static void Install()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
        if (Object.FindAnyObjectByType<CafeVisualOptions>()) throw new System.InvalidOperationException("Visual options already installed.");
        System.IO.Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        var root = new GameObject("Visual Experiments (independent toggles)");
        Undo.RegisterCreatedObjectUndo(root, "Install cafe visual experiments");
        var options = root.AddComponent<CafeVisualOptions>();
        options.sunlight = Object.FindAnyObjectByType<Light>();
        options.originalSunColor = options.sunlight.color;
        options.originalSunIntensity = options.sunlight.intensity;
        options.originalAmbientMode = RenderSettings.ambientMode;
        options.originalSky = RenderSettings.ambientSkyColor;
        options.originalEquator = RenderSettings.ambientEquatorColor;
        options.originalGround = RenderSettings.ambientGroundColor;

        var replacements = new Dictionary<Material, Material>();
        AddFinish(replacements, "BR_Wood", new Color(0.52f, 0.34f, 0.19f), 0, 0.18f);
        AddFinish(replacements, "BR_DarkWood", new Color(0.28f, 0.19f, 0.12f), 0, 0.12f);
        AddFinish(replacements, "BR_Sand", new Color(0.84f, 0.75f, 0.56f), 0, 0.05f);
        AddFinish(replacements, "BR_Metal", new Color(0.64f, 0.68f, 0.69f), 0.65f, 0.32f);
        AddFinish(replacements, "BR_DarkMetal", new Color(0.12f, 0.14f, 0.15f), 0.35f, 0.25f);
        var swaps = new List<CafeVisualOptions.MaterialSwap>();
        foreach (var renderer in Object.FindObjectsByType<Renderer>())
        {
            var original = renderer.sharedMaterials;
            var improved = (Material[])original.Clone();
            bool changed = false;
            for (int i = 0; i < original.Length; i++)
                if (original[i] && replacements.TryGetValue(original[i], out var replacement))
                { improved[i] = replacement; changed = true; }
            if (changed) swaps.Add(new CafeVisualOptions.MaterialSwap { renderer = renderer, original = original, improved = improved });
        }
        options.materials = swaps.ToArray();
        options.horizon = MakeHorizon(root.transform);
        options.initialized = true;
        options.Apply();
        EditorUtility.SetDirty(options);
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = root;
    }

    static void AddFinish(Dictionary<Material, Material> map, string name, Color color, float metallic, float smoothness)
    {
        var original = AssetDatabase.LoadAssetAtPath<Material>("Assets/BeachRestaurant/Materials/" + name + ".mat");
        if (!original) return;
        var copy = new Material(original) { name = name + "_MobileFinish" };
        copy.SetColor("_BaseColor", color);
        copy.SetFloat("_Metallic", metallic);
        copy.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(copy, Folder + "/" + copy.name + ".mat");
        map.Add(original, copy);
    }

    static GameObject MakeHorizon(Transform parent)
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var triangles = new List<int>();
        float[] radii = { 6f, 7f, 25f, 120f };
        Color[] shades = { new Color(0.52f, 0.78f, 0.72f), new Color(0.24f, 0.66f, 0.67f), new Color(0.15f, 0.52f, 0.63f), new Color(0.57f, 0.73f, 0.77f) };
        for (int ring = 0; ring < radii.Length; ring++)
        {
            float r = radii[ring];
            vertices.AddRange(new[] { new Vector3(-r, -0.045f, -r), new Vector3(-r, -0.045f, r), new Vector3(r, -0.045f, r), new Vector3(r, -0.045f, -r) });
            for (int side = 0; side < 4; side++) colors.Add(shades[ring]);
            if (ring == 0) continue;
            for (int side = 0; side < 4; side++)
            {
                int a = (ring - 1) * 4 + side, b = (ring - 1) * 4 + (side + 1) % 4;
                int c = ring * 4 + side, d = ring * 4 + (side + 1) % 4;
                triangles.AddRange(new[] { a, c, b, b, c, d });
            }
        }
        var mesh = new Mesh { name = "Beach Horizon 24 Triangles" };
        mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, Folder + "/BeachHorizon.asset");
        var material = new Material(Shader.Find("BeachRestaurant/BeachHorizon")) { name = "BeachHorizon" };
        AssetDatabase.CreateAsset(material, Folder + "/BeachHorizon.mat");
        var go = new GameObject("Beach Horizon (24 triangles, no collision)");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        return go;
    }
}
