using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class BeachAmbience : MonoBehaviour
{
    [Range(0f, 1f)] public float baseVolume = .65f;
    private AudioSource source;
    private CafeAudioSettings settings;

    private void Start()
    {
        source = GetComponent<AudioSource>();
        settings = FindAnyObjectByType<CafeAudioSettings>();
        if (settings) settings.MusicVolumeChanged += SetVolume;
        SetVolume(settings ? settings.MusicVolume : 1f);
        source.loop = true;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        if (source.clip) source.Play();
    }

    private void SetVolume(float volume) => source.volume = baseVolume * volume;
    private void OnDestroy() { if (settings) settings.MusicVolumeChanged -= SetVolume; }
}
