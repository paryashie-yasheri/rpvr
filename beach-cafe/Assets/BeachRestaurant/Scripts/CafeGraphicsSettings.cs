using System;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class CafeGraphicsSettings : MonoBehaviour
{
    public enum Option { WarmLighting, MaterialFinishes, BeachHorizon, HotSummerSun, SurfaceTextures, CanopyShade }
    public CafeVisualOptions visuals;
    public const string PreferencePrefix = "BeachCafe.Graphics.";

    private void Awake() => Load();

    public bool Get(Option option)
    {
        if (!visuals) return false;
        switch (option)
        {
            case Option.WarmLighting: return visuals.warmLighting;
            case Option.MaterialFinishes: return visuals.materialFinishes;
            case Option.BeachHorizon: return visuals.beachHorizon;
            case Option.HotSummerSun: return visuals.hotSummerSun;
            case Option.SurfaceTextures: return visuals.surfaceTextures;
            case Option.CanopyShade: return visuals.canopyShade;
            default: throw new ArgumentOutOfRangeException(nameof(option));
        }
    }

    public void Set(Option option, bool value)
    {
        Assign(option, value);
        visuals.Apply();
        PlayerPrefs.SetInt(PreferencePrefix + option, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void Load()
    {
        if (!visuals) visuals = FindAnyObjectByType<CafeVisualOptions>();
        if (!visuals) return;
        foreach (Option option in Enum.GetValues(typeof(Option)))
            Assign(option, PlayerPrefs.GetInt(PreferencePrefix + option, Get(option) ? 1 : 0) != 0);
        visuals.Apply();
    }

    private void Assign(Option option, bool value)
    {
        if (!visuals) return;
        switch (option)
        {
            case Option.WarmLighting: visuals.warmLighting = value; break;
            case Option.MaterialFinishes: visuals.materialFinishes = value; break;
            case Option.BeachHorizon: visuals.beachHorizon = value; break;
            case Option.HotSummerSun: visuals.hotSummerSun = value; break;
            case Option.SurfaceTextures: visuals.surfaceTextures = value; break;
            case Option.CanopyShade: visuals.canopyShade = value; break;
            default: throw new ArgumentOutOfRangeException(nameof(option));
        }
    }
}
