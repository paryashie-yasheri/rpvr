using System;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public sealed class CafeAudioSettings : MonoBehaviour
{
    public const string FXPreference = "BeachCafe.Audio.FXVolume";
    public const string MusicPreference = "BeachCafe.Audio.MusicVolume";
    public float FXVolume { get; private set; } = 1f;
    public float MusicVolume { get; private set; } = 1f;
    public event Action<float> FXVolumeChanged;
    public event Action<float> MusicVolumeChanged;

    private void Awake() => Load();

    public void Load()
    {
        FXVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(FXPreference, 1f));
        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicPreference, 1f));
    }

    public void SetFXVolume(float value)
    {
        FXVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(FXPreference, FXVolume);
        PlayerPrefs.Save();
        FXVolumeChanged?.Invoke(FXVolume);
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicPreference, MusicVolume);
        PlayerPrefs.Save();
        MusicVolumeChanged?.Invoke(MusicVolume);
    }
}
