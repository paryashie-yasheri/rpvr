using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class PreparationAudio : MonoBehaviour
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = .55f;
    private AudioSource source;
    private IPreparationProgress preparation;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        foreach (var behaviour in GetComponents<MonoBehaviour>())
            if (behaviour is IPreparationProgress value) { preparation = value; break; }
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = .25f;
        source.volume = volume;
        source.clip = clip;
    }

    private void Update()
    {
        bool shouldPlay = preparation != null && preparation.IsPreparing && clip;
        if (shouldPlay && !source.isPlaying) source.Play();
        else if (!shouldPlay && source.isPlaying) source.Stop();
    }
}
