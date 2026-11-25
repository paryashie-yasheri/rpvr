using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CafeSummerSetup
{
    const string Folder = "Assets/BeachRestaurant/VisualExperiments";

    [MenuItem("Beach Restaurant/Visual Experiments/Install Summer Pass")]
    public static void Install()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
        var options = Object.FindAnyObjectByType<CafeVisualOptions>();
        if (!options) throw new System.InvalidOperationException("Install the first visual pass first.");
        if (!options.summerInitialized)
        {
            options.originalSkybox = RenderSettings.skybox;
            options.originalSunRotation = options.sunlight.transform.localRotation;
        }
        var sky = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/SummerSkybox.mat");
        if (!sky)
        {
            sky = new Material(options.originalSkybox) { name = "SummerSkybox" };
            AssetDatabase.CreateAsset(sky, Folder + "/SummerSkybox.mat");
        }
        sky.SetFloat("_SunSize", 0.035f);
        sky.SetFloat("_AtmosphereThickness", 0.72f);
        sky.SetFloat("_Exposure", 1.1f);
        sky.SetColor("_SkyTint", new Color(0.47f, 0.61f, 0.79f));
        sky.SetColor("_GroundColor", new Color(0.53f, 0.46f, 0.32f));
        EditorUtility.SetDirty(sky);
        options.summerSkybox = sky;
        options.canopyShader = Shader.Find("BeachRestaurant/MobileCanopyLit");
        if (!options.canopyShader) throw new System.InvalidOperationException("Compile the canopy shader first.");
        var roof = GameObject.Find("Simple Canopy").GetComponent<Renderer>().bounds;
        options.canopyMin = new Vector4(roof.min.x, roof.min.y, roof.min.z, 0);
        options.canopyMax = new Vector4(roof.max.x, roof.min.y, roof.max.z, 0);

        var wood = MakeTexture("StylizedWood128", true);
        var sand = MakeTexture("StylizedSand128", false);
        var styles = new List<CafeVisualOptions.SurfaceStyle>();
        foreach (string name in new[] { "BR_Wood", "BR_DarkWood", "BR_Sand" })
        {
            bool isSand = name == "BR_Sand";
            AddStyle(styles, AssetDatabase.LoadAssetAtPath<Material>("Assets/BeachRestaurant/Materials/" + name + ".mat"), isSand ? sand : wood, isSand);
            AddStyle(styles, AssetDatabase.LoadAssetAtPath<Material>(Folder + "/" + name + "_MobileFinish.mat"), isSand ? sand : wood, isSand);
        }
        options.surfaceStyles = styles.ToArray();
        options.summerInitialized = true;
        options.hotSummerSun = options.surfaceTextures = options.canopyShade = true;
        options.Apply();
        foreach (var style in styles) EditorUtility.SetDirty(style.variant);
        EditorUtility.SetDirty(options);
        EditorSceneManager.MarkSceneDirty(options.gameObject.scene);
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = options.gameObject;
    }

    static void AddStyle(List<CafeVisualOptions.SurfaceStyle> styles, Material source, Texture2D texture, bool sand)
    {
        if (!source) throw new System.InvalidOperationException("Missing source material.");
        string path = Folder + "/" + source.name + "_SummerSurface.mat";
        var variant = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!variant)
        {
            variant = new Material(source) { name = source.name + "_SummerSurface" };
            AssetDatabase.CreateAsset(variant, path);
        }
        styles.Add(new CafeVisualOptions.SurfaceStyle
        {
            source = source, variant = variant, texture = texture,
            tiling = sand ? new Vector2(32, 32) : new Vector2(1, 3),
            tintCompensation = sand ? 1.025f : 1.035f,
        });
    }

    // Deterministic seamless grayscale albedo tiles. All generation is Editor-only.
    static Texture2D MakeTexture(string name, bool wood)
    {
        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
        var pixels = new Color[size * size];
        float tau = Mathf.PI * 2;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (float)x / size, v = (float)y / size;
            float value;
            if (wood)
            {
                float warp = 0.06f * Mathf.Sin(tau * v) + 0.02f * Mathf.Sin(tau * 3 * v);
                float grain = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(tau * (7 * u + warp)), 8);
                float fine = 0.5f + 0.5f * Mathf.Sin(tau * (23 * u + 0.18f * Mathf.Sin(tau * 3 * v)));
                float broad = 0.5f + 0.5f * Mathf.Sin(tau * u) * Mathf.Sin(tau * v);
                value = 0.995f - 0.06f * grain - 0.012f * fine - 0.008f * broad;
            }
            else
            {
                // Periodic Perlin blend avoids a visible checker/ripple grid across the beach.
                float sx = Mathf.SmoothStep(0, 1, u), sy = Mathf.SmoothStep(0, 1, v);
                float a = Mathf.PerlinNoise(u * 8, v * 8);
                float b = Mathf.PerlinNoise(u * 8 - 8, v * 8);
                float c = Mathf.PerlinNoise(u * 8, v * 8 - 8);
                float d = Mathf.PerlinNoise(u * 8 - 8, v * 8 - 8);
                float noise = Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
                int hash = ((x * 73856093) ^ (y * 19349663)) & 1023;
                value = 0.972f + 0.014f * noise + 0.003f * (hash / 1023f - 0.5f);
            }
            pixels[y * size + x] = new Color(value, value, value, 1);
        }
        texture.SetPixels(pixels);
        texture.Apply();
        string path = Folder + "/" + name + ".png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.alphaSource = TextureImporterAlphaSource.None;
        importer.maxTextureSize = size;
        importer.mipmapEnabled = true;
        importer.isReadable = false;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 1;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "Android", overridden = true, maxTextureSize = size,
            format = TextureImporterFormat.ASTC_6x6, compressionQuality = 50,
        });
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
