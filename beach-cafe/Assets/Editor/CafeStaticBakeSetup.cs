using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Prepares low-cost baked static lighting, probes, and a single baked reflection cubemap.</summary>
public static class CafeStaticBakeSetup
{
    const string ScenePath = "Assets/BeachRestaurant/Scenes/BeachRestaurant_Blockout.unity";
    const string LightingFolder = "Assets/BeachRestaurant/Lighting";
    const string SettingsPath = LightingFolder + "/BeachRestaurant_LightingSettings.asset";
    const string ReflectionPath = LightingFolder + "/CafeReflection.exr";
    const string ProbeName = "Cafe Reflection Probe";
    const string LightProbeGroupName = "Baked Light Probes";

    [MenuItem("Beach Restaurant/Lighting/Prepare Mobile Bakes")]
    public static void Prepare()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before preparing lighting bakes.");
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open the main BeachRestaurant_Blockout scene first.");
        System.IO.Directory.CreateDirectory(LightingFolder);
        AssetDatabase.Refresh();

        var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
        if (!settings)
        {
            settings = new LightingSettings();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }
        settings.bakedGI = true;
        settings.realtimeGI = false;
        settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
        settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
        settings.lightmapResolution = 8f;
        settings.indirectResolution = 2f;
        settings.lightmapPadding = 4;
        settings.lightmapMaxSize = 1024;
        settings.lightmapCompression = LightmapCompression.HighQuality;
        settings.directionalityMode = LightmapsMode.NonDirectional;
        settings.maxBounces = 2;
        settings.directSampleCount = 16;
        settings.indirectSampleCount = 64;
        settings.environmentSampleCount = 64;
        settings.ao = false;
        EditorUtility.SetDirty(settings);
        Lightmapping.SetLightingSettingsForScene(scene, settings);

        int marked = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            bool eligibleRoot = root.name == "Environment" || root.name == "Kiosk" || root.name == "Workstations" || root.name == "Labels";
            if (!eligibleRoot) continue;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || renderer.GetComponent<TextMesh>() || HasDynamicAncestor(renderer.transform, root.transform)) continue;
                if (renderer is SkinnedMeshRenderer || renderer.GetComponent<ParticleSystemRenderer>()) continue;
                var meshFilter = renderer.GetComponent<MeshFilter>();
                if (!meshFilter || !meshFilter.sharedMesh) continue;
                if (meshFilter.sharedMesh.uv2 == null || meshFilter.sharedMesh.uv2.Length != meshFilter.sharedMesh.vertexCount)
                {
                    var mesh = UnityEngine.Object.Instantiate(meshFilter.sharedMesh);
                    mesh.name = meshFilter.sharedMesh.name + " (Baked UV)";
                    Unwrapping.GenerateSecondaryUVSet(mesh);
                    meshFilter.sharedMesh = mesh;
                    EditorUtility.SetDirty(meshFilter);
                }
                var flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
                flags |= StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
                EditorUtility.SetDirty(renderer.gameObject);
                marked++;
            }
        }

        var sun = UnityEngine.Object.FindAnyObjectByType<Light>();
        if (!sun || sun.type != LightType.Directional) throw new InvalidOperationException("The scene's directional sun is missing.");
        sun.lightmapBakeType = LightmapBakeType.Mixed;
        sun.bakingOutput = new LightBakingOutput
        {
            isBaked = true,
            lightmapBakeType = LightmapBakeType.Mixed,
            mixedLightingMode = MixedLightingMode.IndirectOnly,
            occlusionMaskChannel = -1,
        };
        sun.shadows = LightShadows.None;
        EditorUtility.SetDirty(sun);

        PrepareLightProbes();
        PrepareReflectionProbe();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveOpenScenes();
        Debug.Log($"Prepared mobile bake: {marked} static renderers, 8 texels/unit, non-directional compressed lightmaps, one low-resolution reflection probe, and a light-probe grid. Dynamic food/tools remain dynamic.");
    }

    static bool HasDynamicAncestor(Transform item, Transform root)
    {
        for (var t = item; t && t != root; t = t.parent)
            if (t.GetComponent<Rigidbody>() || t.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>()) return true;
        return false;
    }

    static void PrepareLightProbes()
    {
        var existing = GameObject.Find(LightProbeGroupName);
        if (existing) return;
        var root = new GameObject(LightProbeGroupName);
        Undo.RegisterCreatedObjectUndo(root, "Prepare light probes");
        var group = root.AddComponent<LightProbeGroup>();
        var candidates = new List<Vector3>();
        foreach (float y in new[] { 1.08f, 1.72f, 2.18f })
        foreach (float z in new[] { -1.55f, -0.85f, -0.15f, 0.55f })
        foreach (float x in new[] { -1.65f, -0.85f, 0f, 0.85f, 1.65f })
        {
            var p = new Vector3(x, y, z);
            if (!Physics.CheckSphere(p, 0.09f, ~0, QueryTriggerInteraction.Ignore)) candidates.Add(p);
        }
        group.probePositions = candidates.ToArray();
        EditorUtility.SetDirty(group);
    }

    static void PrepareReflectionProbe()
    {
        var probe = GameObject.Find(ProbeName);
        if (!probe)
        {
            probe = new GameObject(ProbeName);
            Undo.RegisterCreatedObjectUndo(probe, "Prepare baked reflection probe");
            var component = probe.AddComponent<ReflectionProbe>();
            component.mode = ReflectionProbeMode.Baked;
            component.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            component.resolution = 128;
            component.hdr = true;
            component.boxProjection = true;
            component.intensity = 0.7f;
            component.size = new Vector3(5.5f, 3.2f, 5.5f);
            component.center = new Vector3(0, 1.6f, -0.25f);
            component.blendDistance = 0.4f;
            component.nearClipPlane = 0.1f;
            component.farClipPlane = 35;
            component.shadowDistance = 0;
        }
    }

    [MenuItem("Beach Restaurant/Lighting/Bake Cafe Reflection")]
    public static void BakeReflection()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before baking reflections.");
        var probe = GameObject.Find(ProbeName)?.GetComponent<ReflectionProbe>();
        if (!probe) throw new InvalidOperationException("Run Prepare Mobile Bakes first.");
        if (!Lightmapping.BakeReflectionProbe(probe, ReflectionPath)) throw new InvalidOperationException("Reflection probe bake failed.");
        EditorUtility.SetDirty(probe);
        EditorSceneManager.MarkSceneDirty(probe.gameObject.scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Cafe reflection cubemap baked: " + ReflectionPath);
    }
}
