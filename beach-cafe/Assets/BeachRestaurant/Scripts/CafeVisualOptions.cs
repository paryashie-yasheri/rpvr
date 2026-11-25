using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Independent, reversible visual experiments. No per-frame work or extra light passes.</summary>
[ExecuteAlways]
public sealed class CafeVisualOptions : MonoBehaviour
{
    public bool warmLighting = true;
    public bool materialFinishes = true;
    public bool beachHorizon = true;
    [Header("Summer experiments")]
    public bool hotSummerSun;
    public bool surfaceTextures;
    public bool canopyShade;

    [Serializable]
    public struct MaterialSwap
    {
        public Renderer renderer;
        public Material[] original;
        public Material[] improved;
    }

    [Serializable]
    public struct SurfaceStyle
    {
        public Material source, variant;
        public Texture2D texture;
        public Vector2 tiling;
        public float tintCompensation;
    }

    [HideInInspector] public Light sunlight;
    [HideInInspector] public Color originalSunColor;
    [HideInInspector] public float originalSunIntensity;
    [HideInInspector] public AmbientMode originalAmbientMode;
    [HideInInspector] public Color originalSky, originalEquator, originalGround;
    [HideInInspector] public MaterialSwap[] materials = Array.Empty<MaterialSwap>();
    [HideInInspector] public GameObject horizon;
    [HideInInspector] public bool initialized;
    [HideInInspector] public bool summerInitialized;
    [HideInInspector] public Quaternion originalSunRotation;
    [HideInInspector] public Material originalSkybox, summerSkybox;
    [HideInInspector] public Shader canopyShader;
    [HideInInspector] public Vector4 canopyMin, canopyMax;
    [HideInInspector] public SurfaceStyle[] surfaceStyles = Array.Empty<SurfaceStyle>();

    private void OnEnable() => Apply();
    private void OnDisable() => ApplyState(false, false, false, false, false, false);

    public void Apply() => ApplyState(isActiveAndEnabled && warmLighting,
        isActiveAndEnabled && materialFinishes, isActiveAndEnabled && beachHorizon,
        isActiveAndEnabled && hotSummerSun, isActiveAndEnabled && surfaceTextures,
        isActiveAndEnabled && canopyShade);

    private void ApplyState(bool lighting, bool finishes, bool backdrop, bool summer, bool textures, bool shade)
    {
        if (!initialized) return;
        summer &= summerInitialized;
        if (sunlight)
        {
            sunlight.color = summer ? new Color(1f, 0.96f, 0.87f) : lighting ? new Color(1f, 0.94f, 0.82f) : originalSunColor;
            sunlight.intensity = summer ? 1.35f : lighting ? 1.12f : originalSunIntensity;
            if (summerInitialized)
                sunlight.transform.localRotation = summer ? Quaternion.Euler(68f, 325f, 0) : originalSunRotation;
        }
        RenderSettings.ambientMode = summer || lighting ? AmbientMode.Trilight : originalAmbientMode;
        RenderSettings.ambientSkyColor = summer ? new Color(0.36f, 0.56f, 0.82f) : lighting ? new Color(0.53f, 0.68f, 0.78f) : originalSky;
        RenderSettings.ambientEquatorColor = summer ? new Color(0.43f, 0.52f, 0.60f) : lighting ? new Color(0.43f, 0.48f, 0.48f) : originalEquator;
        RenderSettings.ambientGroundColor = summer ? new Color(0.48f, 0.36f, 0.21f) : lighting ? new Color(0.32f, 0.25f, 0.17f) : originalGround;
        if (summerInitialized) RenderSettings.skybox = summer ? summerSkybox : originalSkybox;
        var surfaces = PrepareSurfaceMaterials(textures, shade);
        foreach (var swap in materials)
        {
            if (!swap.renderer) continue;
            var chosen = finishes ? swap.improved : swap.original;
            if (surfaces != null)
            {
                chosen = (Material[])chosen.Clone();
                for (int i = 0; i < chosen.Length; i++)
                    if (chosen[i] && surfaces.TryGetValue(chosen[i], out var variant)) chosen[i] = variant;
            }
            swap.renderer.sharedMaterials = chosen;
        }
        if (horizon) horizon.SetActive(backdrop);
    }

    // Configure six shared, pre-created variants only when toggles change. Original assets stay untouched.
    private Dictionary<Material, Material> PrepareSurfaceMaterials(bool textures, bool shade)
    {
        if (!summerInitialized || (!textures && !shade)) return null;
        var result = new Dictionary<Material, Material>();
        foreach (var style in surfaceStyles)
        {
            if (!style.source || !style.variant) continue;
            var material = style.variant;
            material.shader = shade && canopyShader ? canopyShader : style.source.shader;
            material.CopyPropertiesFromMaterial(style.source);
            material.SetTexture("_BaseMap", textures ? style.texture : style.source.GetTexture("_BaseMap"));
            material.SetTextureScale("_BaseMap", textures ? style.tiling : style.source.GetTextureScale("_BaseMap"));
            material.SetTextureOffset("_BaseMap", textures ? Vector2.zero : style.source.GetTextureOffset("_BaseMap"));
            var tint = style.source.GetColor("_BaseColor");
            if (textures) { tint.r *= style.tintCompensation; tint.g *= style.tintCompensation; tint.b *= style.tintCompensation; }
            material.SetColor("_BaseColor", tint);
            if (shade && canopyShader)
            {
                material.SetVector("_CanopyMin", canopyMin);
                material.SetVector("_CanopyMax", canopyMax);
                material.SetFloat("_ShadeStrength", 0.86f);
                material.SetFloat("_ShadeSoftness", 0.065f);
            }
            result[style.source] = material;
        }
        return result;
    }
}
