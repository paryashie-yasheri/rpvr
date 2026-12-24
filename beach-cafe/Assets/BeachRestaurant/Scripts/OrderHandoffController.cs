using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Scores a complete tray, carries it away, and places a clean tray for the next order.</summary>
public sealed class OrderHandoffController : MonoBehaviour
{
    public GameManager manager;
    public HoverPressButton bell;
    public TrayContents activeTray;
    public GameObject trayPrefab;
    public Transform trayParent;
    public Vector3 handoffOffset = new Vector3(0f, .32f, .48f);
    [Min(.1f)] public float handoffDuration = 1.1f;
    public AudioClip perfectOrderClip;
    [Range(0f, 1f)] public float perfectOrderVolume = .8f;
    public AudioClip imperfectOrderClip;

    private Vector3 spawnLocalPosition;
    private Quaternion spawnLocalRotation;
    private Vector3 spawnLocalScale;
    private bool delivering;
    private AudioSource feedbackSource;
    private CafeAudioSettings audioSettings;

    private void Start()
    {
        if (!manager) manager = GameManager.Instance;
        if (!bell) bell = GetComponent<HoverPressButton>();
        if (!activeTray) activeTray = FindAnyObjectByType<TrayContents>();
        if (!manager || !bell || !activeTray || !trayPrefab)
        {
            Debug.LogError("OrderHandoffController requires a manager, bell, active tray, and tray prefab.", this);
            enabled = false;
            return;
        }
        audioSettings = FindAnyObjectByType<CafeAudioSettings>();
        feedbackSource = gameObject.AddComponent<AudioSource>();
        feedbackSource.playOnAwake = false;
        feedbackSource.spatialBlend = 0f;

        if (!trayParent) trayParent = activeTray.transform.parent;
        spawnLocalPosition = activeTray.transform.localPosition;
        spawnLocalRotation = activeTray.transform.localRotation;
        spawnLocalScale = activeTray.transform.localScale;
        manager.SetActiveTray(activeTray);
        WatchTray(activeTray);
        bell.Pressed += OnBellPressed;
    }

    private void OnDestroy()
    {
        if (bell) bell.Pressed -= OnBellPressed;
        WatchTray(null);
    }

    private void WatchTray(TrayContents tray)
    {
        if (activeTray) activeTray.ContentsChanged -= OnTrayContentsChanged;
        activeTray = tray;
        if (activeTray) activeTray.ContentsChanged += OnTrayContentsChanged;
    }

    private void OnTrayContentsChanged() => manager.ClearDeliveryMessage();

    private void OnBellPressed()
    {
        if (delivering || !activeTray) return;
        if (!manager.EvaluateDelivery(activeTray.Items, out var receipt))
        {
            PlayFeedback(imperfectOrderClip, 1.15f);
            return;
        }
        bool perfect = receipt.QualityFaults == 0;
        PlayFeedback(perfect ? perfectOrderClip : imperfectOrderClip, perfect ? 1f : .6f);
        StartCoroutine(Handoff(receipt));
    }

    private void PlayFeedback(AudioClip clip, float pitch)
    {
        if (!clip) return;
        feedbackSource.Stop();
        feedbackSource.clip = clip;
        feedbackSource.pitch = pitch;
        feedbackSource.volume = perfectOrderVolume * (audioSettings ? audioSettings.FXVolume : 1f);
        feedbackSource.Play();
    }

    private IEnumerator Handoff(OrderDeliveryReceipt receipt)
    {
        delivering = true;
        var oldTray = activeTray;
        var servedItems = oldTray.Items.Where(item => item).ToArray();

        foreach (var slot in oldTray.slots)
            if (slot) slot.enabled = false;
        foreach (var item in servedItems)
        {
            // XRI can restore the item's previous parent when it releases a selection.
            foreach (var interactable in item.GetComponentsInChildren<XRGrabInteractable>(true))
                interactable.enabled = false;
            item.transform.SetParent(oldTray.transform, true);
        }
        foreach (var body in oldTray.GetComponentsInChildren<Rigidbody>(true))
        {
            body.interpolation = RigidbodyInterpolation.None;
            body.isKinematic = true;
            body.detectCollisions = false;
        }

        Vector3 startPosition = oldTray.transform.position;
        Quaternion startRotation = oldTray.transform.rotation;
        Vector3 startScale = oldTray.transform.localScale;
        Quaternion endRotation = startRotation * Quaternion.Euler(-18f, 12f, 8f);
        float elapsed = 0f;
        while (elapsed < handoffDuration)
        {
            elapsed += manager.IsShiftOver ? Time.unscaledDeltaTime : Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / handoffDuration);
            float t = Mathf.SmoothStep(0f, 1f, progress);
            oldTray.transform.SetPositionAndRotation(
                Vector3.Lerp(startPosition, startPosition + handoffOffset, t),
                Quaternion.Slerp(startRotation, endRotation, t));
            float vanish = Mathf.SmoothStep(1f, .001f, Mathf.InverseLerp(.7f, 1f, progress));
            oldTray.transform.localScale = startScale * (Mathf.Lerp(1f, .82f, t) * vanish);
            yield return null;
        }

        WatchTray(null);
        manager.SetActiveTray(null);
        Destroy(oldTray.gameObject);
        manager.CompleteDelivery(receipt);
        yield return new WaitForSecondsRealtime(.12f);

        if (manager.IsShiftOver)
        {
            delivering = false;
            yield break;
        }

        var nextTray = Instantiate(trayPrefab, trayParent, false);
        nextTray.name = "Serving Tray";
        nextTray.transform.localPosition = spawnLocalPosition;
        nextTray.transform.localRotation = spawnLocalRotation;
        nextTray.transform.localScale = spawnLocalScale;
        WatchTray(nextTray.GetComponent<TrayContents>());
        manager.SetActiveTray(activeTray);
        delivering = false;
    }
}
