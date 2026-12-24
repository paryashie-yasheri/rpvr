using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.EventSystems;

public sealed class CafeMenuController : MonoBehaviour, IXRSelectFilter
{
    public enum Screen { Hidden, Main, Pause, Settings, Results }
    public Canvas menuCanvas;
    public GameObject mainPanel;
    public GameObject pausePanel;
    public GameObject settingsPanel;
    public GameObject resultsPanel;
    public Text resultsCashLabel;
    public Text resultsSummaryLabel;
    public Toggle[] graphicsToggles;
    public CafeGraphicsSettings graphics;
    public CafeAudioSettings audioSettings;
    public Slider fxVolumeSlider;
    public Slider musicVolumeSlider;
    public Text fxVolumeLabel;
    public Text musicVolumeLabel;
    public Camera viewer;
    public Shader pauseDimShader;
    public AudioClip buttonClick;

    public static bool GameplayInputBlocked { get; private set; }

    private MeshRenderer pauseDim;
    private Material pauseDimMaterial;
    private AudioSource buttonDown;
    private AudioSource buttonUp;
    private readonly Dictionary<LineProperties, Gradient> gameplayRayGradients = new();
    private readonly Dictionary<LineProperties, Gradient> normalRayGradients = new();
    private static readonly Gradient BlockedRayGradient = CreateBlockedRayGradient();
    [FormerlySerializedAs("pauseMenuAnchor")]
    public Transform boardMenuAnchor;
    public float menuDistance = .95f;
    public float menuSideOffset = .32f;
    public float menuVerticalOffset = .1f;
    [Tooltip("Enable IJKL and arrow-key locomotion for keyboard builds. XR controller sticks stay enabled either way.")]
    public bool enableKeyboardLocomotion;
    [Tooltip("Show the title menu on launch. Enable for builds that should start at the title screen.")]
    public bool showMainMenuOnStart;
    public Screen CurrentScreen { get; private set; }
    public bool IsOpen => CurrentScreen != Screen.Hidden;
    public bool canProcess => isActiveAndEnabled;
    private Screen settingsOrigin;
    private bool ownsPause;
    private bool started;
    private GameManager gameManager;
    private static bool showMainMenuAfterReload;
    private InputAction pauseAction;
    private float previousTimeScale;
    private bool previousAudioPause;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;
    private readonly List<NearFarInteractor> hands = new List<NearFarInteractor>();
    private readonly List<bool> previousHandUI = new List<bool>();
    private readonly List<LocomotionProvider> pausedLocomotionProviders = new List<LocomotionProvider>();
    private readonly List<bool> previousLocomotionEnabled = new List<bool>();
    private bool locomotionStateCached;
    private bool previousStrafeEnabled;
    private XRUIInputModule uiInput;
    private bool previousXRInput, previousMouseInput, previousTouchInput, previousGamepadInput, previousJoystickInput;
    private bool previousTrackedRaycaster;

    private void Awake()
    {
        pauseAction = new InputAction("Cafe Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<XRController>{LeftHand}/menuButton");
        pauseAction.AddBinding("<XRController>{RightHand}/menuButton");
        pauseAction.AddBinding("<XRController>{RightHand}/secondaryButton");
        foreach (var hand in FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            hands.Add(hand);
            hand.selectFilters.Add(this);
            hand.hoverEntered.AddListener(OnHandHoverChanged);
            hand.hoverExited.AddListener(OnHandHoverChanged);
        }
        ConfigureButtonAudio();
        for (int index = 0; index < graphicsToggles.Length; index++)
        {
            var option = (CafeGraphicsSettings.Option)index;
            graphicsToggles[index].onValueChanged.AddListener(value => graphics.Set(option, value));
        }
        fxVolumeSlider.onValueChanged.AddListener(value => { audioSettings.SetFXVolume(value); UpdateVolumeLabels(); });
        musicVolumeSlider.onValueChanged.AddListener(value => { audioSettings.SetMusicVolume(value); UpdateVolumeLabels(); });
    }

    private void ConfigureButtonAudio()
    {
        if (!buttonClick) return;
        buttonDown = CreateButtonSource(1.05f);
        buttonUp = CreateButtonSource(.78f);
        foreach (var control in menuCanvas.GetComponentsInChildren<Selectable>(true))
        {
            if (!(control is Button || control is Toggle)) continue;
            var trigger = control.GetComponent<EventTrigger>();
            if (!trigger) trigger = control.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(data =>
            {
                if (control.IsInteractable() && data is PointerEventData pointer &&
                    pointer.button == PointerEventData.InputButton.Left)
                    PlayButtonSound(true);
            });
            trigger.triggers.Add(down);
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(data =>
            {
                if (control.IsInteractable() && data is PointerEventData pointer &&
                    pointer.button == PointerEventData.InputButton.Left)
                    PlayButtonSound(false);
            });
            trigger.triggers.Add(up);
        }
    }

    private AudioSource CreateButtonSource(float pitch)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.ignoreListenerPause = true;
        source.pitch = pitch;
        return source;
    }

    public void PlayButtonSound(bool pressed)
    {
        var source = pressed ? buttonDown : buttonUp;
        if (source && audioSettings.FXVolume > 0f)
            source.PlayOneShot(buttonClick, audioSettings.FXVolume * (pressed ? .425f : .325f));
    }

    private void OnEnable() => pauseAction?.Enable();

    private void Start()
    {
        ConfigureKeyboardLocomotion();
        SyncSettings();
        gameManager = GameManager.Instance;
        if (gameManager)
        {
            gameManager.ShiftEnded += OnShiftEnded;
            gameManager.StateChanged += OnGameStateChanged;
        }
        if (showMainMenuOnStart || showMainMenuAfterReload || !Application.isEditor)
            OpenMainMenu();
        else
        {
            showMainMenuAfterReload = false;
            started = true;
            Show(Screen.Hidden);
        }
    }

    private void ConfigureKeyboardLocomotion()
    {
        var provider = FindAnyObjectByType<DynamicMoveProvider>();
        var moveAction = provider ? provider.leftHandMoveInput.inputActionReference?.action : null;
        if (moveAction == null) return;
#if UNITY_EDITOR
        bool allowKeyboardLocomotion = true;
#else
        bool allowKeyboardLocomotion = enableKeyboardLocomotion;
#endif
        for (int index = 0; index < moveAction.bindings.Count; index++)
        {
            var path = moveAction.bindings[index].path;
            if (path == null || !path.StartsWith("<Keyboard>/")) continue;
            if (allowKeyboardLocomotion)
                moveAction.RemoveBindingOverride(index);
            else
                moveAction.ApplyBindingOverride(index, new InputBinding { overridePath = string.Empty });
        }
    }

    private void Update()
    {
        if (pauseAction.WasPressedThisFrame()) TogglePause();
    }

    public void StartGame()
    {
        if (GameManager.Instance) GameManager.Instance.StartShift();
        started = true;
        Show(Screen.Hidden);
    }

    public void ShowResults()
    {
        UpdateResultsText();
        started = true;
        Show(Screen.Results);
    }

    public void OpenMainMenu()
    {
        showMainMenuAfterReload = false;
        started = true;
        Show(Screen.Main);
    }

    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
    {
        if (!IsOpen) return true;
        foreach (var selecting in interactable.interactorsSelecting)
            if (selecting == interactor) return true;
        return false;
    }

    public void PauseGame()
    {
        if (started && !IsOpen) Show(Screen.Pause);
    }

    public void ResumeGame()
    {
        if (started) Show(Screen.Hidden);
    }

    public void TogglePause()
    {
        if (CurrentScreen == Screen.Settings) Back();
        else if (CurrentScreen == Screen.Pause) ResumeGame();
        else if (CurrentScreen == Screen.Hidden) PauseGame();
    }

    public void OpenSettings()
    {
        if (CurrentScreen != Screen.Main && CurrentScreen != Screen.Pause) return;
        settingsOrigin = CurrentScreen;
        SyncSettings();
        Show(Screen.Settings);
    }

    public void Back()
    {
        if (CurrentScreen == Screen.Settings) Show(settingsOrigin);
    }

    public void ReturnToMainMenu()
    {
        RestoreWorld();
        showMainMenuAfterReload = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
        RestoreWorld();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SyncSettings()
    {
        for (int index = 0; index < graphicsToggles.Length; index++)
            graphicsToggles[index].SetIsOnWithoutNotify(graphics.Get((CafeGraphicsSettings.Option)index));
        fxVolumeSlider.SetValueWithoutNotify(audioSettings.FXVolume);
        musicVolumeSlider.SetValueWithoutNotify(audioSettings.MusicVolume);
        UpdateVolumeLabels();
    }

    private void UpdateVolumeLabels()
    {
        fxVolumeLabel.text = "SFX  " + Mathf.RoundToInt(audioSettings.FXVolume * 100) + "%";
        musicVolumeLabel.text = "MUSIC  " + Mathf.RoundToInt(audioSettings.MusicVolume * 100) + "%";
    }

    public void PlaceInFrontOfViewer()
    {
        if (!viewer) viewer = Camera.main;
        if (!viewer) return;
        var forward = Vector3.ProjectOnPlane(viewer.transform.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
        float distance = menuDistance;
        if (Physics.SphereCast(viewer.transform.position, .2f, forward, out var hit, menuDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            distance = Mathf.Clamp(hit.distance - .05f, .7f, menuDistance);
        var right = Vector3.ProjectOnPlane(viewer.transform.right, Vector3.up).normalized;
        var position = viewer.transform.position + forward * distance + right * menuSideOffset;
        position.y = Mathf.Max(1f, viewer.transform.position.y + menuVerticalOffset);
        menuCanvas.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
        menuCanvas.transform.localScale = Vector3.one * (.0008f * distance / menuDistance);
        menuCanvas.worldCamera = viewer;
    }

    private void Show(Screen screen)
    {
        bool wasOpen = IsOpen;
        CurrentScreen = screen;
        SetGameplayInputBlocked(IsOpen);
        SetPauseDim(screen == Screen.Pause || (screen == Screen.Settings && settingsOrigin == Screen.Pause));
        if (IsOpen && boardMenuAnchor)
        {
            menuCanvas.transform.SetPositionAndRotation(boardMenuAnchor.position, boardMenuAnchor.rotation);
            menuCanvas.transform.localScale = Vector3.one * .0005f;
            menuCanvas.worldCamera = viewer ? viewer : Camera.main;
        }
        else if (IsOpen && !wasOpen) PlaceInFrontOfViewer();
        if (IsOpen) PauseWorld();
        else RestoreWorld();
        menuCanvas.gameObject.SetActive(IsOpen);
        mainPanel.SetActive(screen == Screen.Main);
        pausePanel.SetActive(screen == Screen.Pause);
        settingsPanel.SetActive(screen == Screen.Settings);
        if (resultsPanel) resultsPanel.SetActive(screen == Screen.Results);
        if (screen != Screen.Hidden) ApplyScreenRuntimeState(screen);
    }

    private static Gradient CreateBlockedRayGradient()
    {
        var gradient = new Gradient();
        var red = new Color(1f, .05f, .03f);
        gradient.SetKeys(
            new[] { new GradientColorKey(red, 0f), new GradientColorKey(red, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.85f, 1f) });
        return gradient;
    }

    private void OnHandHoverChanged(HoverEnterEventArgs args) => UpdateBlockedRay(args.interactorObject as NearFarInteractor);
    private void OnHandHoverChanged(HoverExitEventArgs args) => UpdateBlockedRay(args.interactorObject as NearFarInteractor);

    private void UpdateBlockedRay(NearFarInteractor hand)
    {
        if (!IsOpen || !hand) return;
        bool blockedTargetHovered = false;
        foreach (var hovered in hand.interactablesHovered)
        {
            if (hovered is IXRSelectInteractable selectable && !Process(hand, selectable))
            {
                blockedTargetHovered = true;
                break;
            }
        }

        foreach (var curve in hand.GetComponentsInChildren<CurveVisualController>(true))
        {
            SetRayStateGradient(curve.hoverHitProperties, blockedTargetHovered);
            SetRayStateGradient(curve.selectHitProperties, blockedTargetHovered);
        }
    }

    private void SetRayStateGradient(LineProperties state, bool blocked)
    {
        if (state == null) return;
        if (!normalRayGradients.ContainsKey(state))
            normalRayGradients.Add(state, state.gradient);
        var nextGradient = blocked ? BlockedRayGradient : normalRayGradients[state];
        if (gameplayRayGradients.TryGetValue(state, out var current) && current == nextGradient) return;
        gameplayRayGradients[state] = nextGradient;
        state.gradient = nextGradient;
    }

    private void SetGameplayInputBlocked(bool blocked)
    {
        GameplayInputBlocked = blocked;
        if (!blocked)
        {
            foreach (var pair in normalRayGradients)
                if (pair.Key != null) pair.Key.gradient = pair.Value;
            normalRayGradients.Clear();
            gameplayRayGradients.Clear();
            return;
        }

        foreach (var hand in hands)
            UpdateBlockedRay(hand);
    }

    private void SetPauseDim(bool dim)
    {
        if (dim && !pauseDim && pauseDimShader)
        {
            if (!viewer) viewer = Camera.main;
            if (!viewer) return;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Pause World Dim";
            quad.layer = viewer.gameObject.layer;
            var collider = quad.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            quad.transform.SetParent(viewer.transform, false);
            float distance = viewer.nearClipPlane + .025f;
            quad.transform.localPosition = Vector3.forward * distance;
            quad.transform.localScale = Vector3.one * Mathf.Max(2f, distance * 10f);
            pauseDim = quad.GetComponent<MeshRenderer>();
            pauseDim.sortingOrder = 90;
            pauseDimMaterial = new Material(pauseDimShader);
            pauseDim.sharedMaterial = pauseDimMaterial;
        }
        if (pauseDim) pauseDim.gameObject.SetActive(dim);
    }

    private void OnShiftEnded() => ShowResults();

    private void OnGameStateChanged()
    {
        if (CurrentScreen == Screen.Results) UpdateResultsText();
    }

    private void UpdateResultsText()
    {
        var manager = gameManager ? gameManager : GameManager.Instance;
        if (!manager) return;
        if (resultsCashLabel) resultsCashLabel.text = "$" + manager.Money;
        if (resultsSummaryLabel)
            resultsSummaryLabel.text = $"Orders served: {manager.OrdersServed}";
    }

    private void PauseWorld()
    {
        if (ownsPause) return;
        ownsPause = true;
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        previousCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ConfigureMenuRayInput();
        AudioListener.pause = true;
        // The main and settings screens remain interactive at startup. Pause applies
        // its own time and locomotion state without disabling XR menu ray input.
        Time.timeScale = 1;
    }

    private void ApplyScreenRuntimeState(Screen screen)
    {
        bool pauseSimulation = screen == Screen.Pause || screen == Screen.Results ||
            (screen == Screen.Settings && settingsOrigin == Screen.Pause);
        if (pauseSimulation)
        {
            CacheLocomotionState();
            foreach (var provider in pausedLocomotionProviders)
                if (provider) provider.enabled = false;
            Time.timeScale = 0;
            return;
        }

        bool shouldAllowMovement = screen == Screen.Main ||
            (screen == Screen.Settings && settingsOrigin == Screen.Main);
        if (shouldAllowMovement)
        {
            CacheLocomotionState();
            var moveProvider = FindAnyObjectByType<DynamicMoveProvider>();
            if (moveProvider)
            {
                moveProvider.enableStrafe = true;
                moveProvider.enabled = true;
            }
        }
        else
        {
            RestoreLocomotionProviders();
        }
        Time.timeScale = 1;
    }

    private void CacheLocomotionState()
    {
        if (locomotionStateCached) return;
        pausedLocomotionProviders.Clear();
        previousLocomotionEnabled.Clear();
        foreach (var provider in FindObjectsByType<LocomotionProvider>())
        {
            pausedLocomotionProviders.Add(provider);
            previousLocomotionEnabled.Add(provider.enabled);
        }
        var moveProvider = FindAnyObjectByType<DynamicMoveProvider>();
        previousStrafeEnabled = moveProvider && moveProvider.enableStrafe;
        locomotionStateCached = true;
    }

    private void RestoreLocomotionProviders()
    {
        if (!locomotionStateCached) return;
        for (int index = 0; index < pausedLocomotionProviders.Count; index++)
            if (pausedLocomotionProviders[index])
                pausedLocomotionProviders[index].enabled = previousLocomotionEnabled[index];
        var moveProvider = FindAnyObjectByType<DynamicMoveProvider>();
        if (moveProvider) moveProvider.enableStrafe = previousStrafeEnabled;
        pausedLocomotionProviders.Clear();
        previousLocomotionEnabled.Clear();
        locomotionStateCached = false;
    }

    private void ConfigureMenuRayInput()
    {
        uiInput = EventSystem.current ? EventSystem.current.GetComponent<XRUIInputModule>() : null;
        if (uiInput)
        {
            previousXRInput = uiInput.enableXRInput;
            previousMouseInput = uiInput.enableMouseInput;
            previousTouchInput = uiInput.enableTouchInput;
            previousGamepadInput = uiInput.enableGamepadInput;
            previousJoystickInput = uiInput.enableJoystickInput;
            uiInput.enableXRInput = true;
            uiInput.enableMouseInput = false;
            uiInput.enableTouchInput = false;
            uiInput.enableGamepadInput = false;
            uiInput.enableJoystickInput = false;
        }
        var raycaster = menuCanvas.GetComponent<TrackedDeviceGraphicRaycaster>();
        previousTrackedRaycaster = raycaster.enabled;
        raycaster.enabled = true;
        previousHandUI.Clear();
        foreach (var hand in hands)
        {
            previousHandUI.Add(hand && hand.enableUIInteraction);
            if (hand) hand.enableUIInteraction = true;
        }
    }

    private void RestoreWorld()
    {
        RestoreLocomotionProviders();
        if (!ownsPause) return;
        ownsPause = false;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        if (uiInput)
        {
            uiInput.enableXRInput = previousXRInput;
            uiInput.enableMouseInput = previousMouseInput;
            uiInput.enableTouchInput = previousTouchInput;
            uiInput.enableGamepadInput = previousGamepadInput;
            uiInput.enableJoystickInput = previousJoystickInput;
        }
        if (menuCanvas)
            menuCanvas.GetComponent<TrackedDeviceGraphicRaycaster>().enabled = previousTrackedRaycaster;
        for (int index = 0; index < hands.Count; index++)
            if (hands[index]) hands[index].enableUIInteraction = previousHandUI[index];
        previousHandUI.Clear();
    }

    private void OnDisable()
    {
        pauseAction?.Disable();
        RestoreWorld();
        SetGameplayInputBlocked(false);
        SetPauseDim(false);
        CurrentScreen = Screen.Hidden;
        if (menuCanvas) menuCanvas.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        foreach (var hand in hands)
        {
            if (!hand) continue;
            hand.selectFilters.Remove(this);
            hand.hoverEntered.RemoveListener(OnHandHoverChanged);
            hand.hoverExited.RemoveListener(OnHandHoverChanged);
        }
        if (gameManager)
        {
            gameManager.ShiftEnded -= OnShiftEnded;
            gameManager.StateChanged -= OnGameStateChanged;
        }
        if (pauseDim) Destroy(pauseDim.gameObject);
        if (pauseDimMaterial) Destroy(pauseDimMaterial);
        pauseAction?.Dispose();
    }
}
