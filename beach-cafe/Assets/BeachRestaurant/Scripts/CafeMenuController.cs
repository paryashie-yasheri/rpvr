using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.EventSystems;

public sealed class CafeMenuController : MonoBehaviour, IXRSelectFilter
{
    public enum Screen { Hidden, Main, Pause, Settings }
    public Canvas menuCanvas;
    public GameObject mainPanel;
    public GameObject pausePanel;
    public GameObject settingsPanel;
    public Toggle[] graphicsToggles;
    public CafeGraphicsSettings graphics;
    public CafeAudioSettings audioSettings;
    public Slider fxVolumeSlider;
    public Slider musicVolumeSlider;
    public Text fxVolumeLabel;
    public Text musicVolumeLabel;
    public Camera viewer;
    public float menuDistance = .85f;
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
    private bool locomotionSuspended;
    private XRUIInputModule uiInput;
    private bool previousXRInput, previousMouseInput, previousTouchInput, previousGamepadInput, previousJoystickInput;
    private bool previousTrackedRaycaster;

    private void Awake()
    {
        pauseAction = new InputAction("Cafe Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<XRController>{LeftHand}/menuButton");
        pauseAction.AddBinding("<XRController>{RightHand}/menuButton");
        foreach (var hand in FindObjectsByType<NearFarInteractor>())
        {
            hands.Add(hand);
            hand.selectFilters.Add(this);
        }
        for (int index = 0; index < graphicsToggles.Length; index++)
        {
            var option = (CafeGraphicsSettings.Option)index;
            graphicsToggles[index].onValueChanged.AddListener(value => graphics.Set(option, value));
        }
        fxVolumeSlider.onValueChanged.AddListener(value => { audioSettings.SetFXVolume(value); UpdateVolumeLabels(); });
        musicVolumeSlider.onValueChanged.AddListener(value => { audioSettings.SetMusicVolume(value); UpdateVolumeLabels(); });
    }

    private void OnEnable() => pauseAction?.Enable();

    private void Start()
    {
        ConfigureKeyboardLocomotion();
        SyncSettings();
        if (showMainMenuOnStart || showMainMenuAfterReload)
            OpenMainMenu();
        else
        {
            showMainMenuAfterReload = false;
            started = true;
            Show(Screen.Hidden, false);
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
        started = true;
        Show(Screen.Hidden, false);
    }

    public void OpenMainMenu()
    {
        showMainMenuAfterReload = false;
        started = true;
        Show(Screen.Main, true);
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
        if (started && !IsOpen) Show(Screen.Pause, true);
    }

    public void ResumeGame()
    {
        if (started) Show(Screen.Hidden, false);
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
        Show(Screen.Settings, false);
    }

    public void Back()
    {
        if (CurrentScreen == Screen.Settings) Show(settingsOrigin, false);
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
        fxVolumeLabel.text = "FX volume  " + Mathf.RoundToInt(audioSettings.FXVolume * 100) + "%";
        musicVolumeLabel.text = "BG music volume  " + Mathf.RoundToInt(audioSettings.MusicVolume * 100) + "%";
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
        var position = viewer.transform.position + forward * distance;
        position.y = Mathf.Max(1f, viewer.transform.position.y - .2f);
        menuCanvas.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
        menuCanvas.transform.localScale = Vector3.one * (.00085f * distance / menuDistance);
        menuCanvas.worldCamera = viewer;
    }

    private void Show(Screen screen, bool reposition)
    {
        CurrentScreen = screen;
        if (IsOpen) PauseWorld();
        else RestoreWorld();
        menuCanvas.gameObject.SetActive(IsOpen);
        mainPanel.SetActive(screen == Screen.Main);
        pausePanel.SetActive(screen == Screen.Pause);
        settingsPanel.SetActive(screen == Screen.Settings);
        if (reposition) PlaceInFrontOfViewer();
        if (screen != Screen.Hidden) ApplyScreenRuntimeState(screen);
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
        bool pauseSimulation = screen == Screen.Pause ||
            (screen == Screen.Settings && settingsOrigin == Screen.Pause);
        if (pauseSimulation)
        {
            if (!locomotionSuspended)
            {
                pausedLocomotionProviders.Clear();
                previousLocomotionEnabled.Clear();
                foreach (var provider in FindObjectsByType<LocomotionProvider>())
                {
                    pausedLocomotionProviders.Add(provider);
                    previousLocomotionEnabled.Add(provider.enabled);
                    provider.enabled = false;
                }
                locomotionSuspended = true;
            }
            Time.timeScale = 0;
            return;
        }

        RestoreLocomotionProviders();
        Time.timeScale = 1;
    }

    private void RestoreLocomotionProviders()
    {
        if (!locomotionSuspended) return;
        for (int index = 0; index < pausedLocomotionProviders.Count; index++)
            if (pausedLocomotionProviders[index])
                pausedLocomotionProviders[index].enabled = previousLocomotionEnabled[index];
        pausedLocomotionProviders.Clear();
        previousLocomotionEnabled.Clear();
        locomotionSuspended = false;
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
        RestoreWorld();
        CurrentScreen = Screen.Hidden;
        if (menuCanvas) menuCanvas.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        foreach (var hand in hands)
            if (hand) hand.selectFilters.Remove(this);
        pauseAction?.Dispose();
    }
}
