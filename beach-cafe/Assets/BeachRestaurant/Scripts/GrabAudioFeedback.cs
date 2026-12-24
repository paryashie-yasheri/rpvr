using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(AudioSource), typeof(CafeAudioSettings))]
public sealed class GrabAudioFeedback : MonoBehaviour
{
    [SerializeField] private AudioClip pickupClip;
    [SerializeField, Range(0f, 1f)] private float pickupVolume = .85f;

    private AudioSource source;
    private CafeAudioSettings settings;
    private NearFarInteractor[] hands;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        settings = GetComponent<CafeAudioSettings>();
    }

    private void OnEnable()
    {
        hands = FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var hand in hands)
            hand.selectEntered.AddListener(PlayPickup);
    }

    private void OnDisable()
    {
        foreach (var hand in hands)
            if (hand) hand.selectEntered.RemoveListener(PlayPickup);
    }

    private void PlayPickup(SelectEnterEventArgs args)
    {
        if (pickupClip && args.interactableObject is XRGrabInteractable && settings.FXVolume > 0f)
            source.PlayOneShot(pickupClip, pickupVolume * settings.FXVolume);
    }
}
