using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.EditorCoroutines.Editor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class RPVRMenuSmokeTest
{
    public const string ResultPath = "/tmp/rpvr-menu-test.txt";

    public static void Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        File.WriteAllText(ResultPath, "RUNNING\n");
        EditorCoroutineUtility.StartCoroutineOwnerless(CheckMenus());
    }

    private static IEnumerator CheckMenus()
    {
        yield return null;
        var menu = UnityEngine.Object.FindAnyObjectByType<CafeMenuController>();
        var options = (CafeGraphicsSettings.Option[])Enum.GetValues(typeof(CafeGraphicsSettings.Option));
        var saved = options.Select(option => PlayerPrefs.HasKey(CafeGraphicsSettings.PreferencePrefix + option)).ToArray();
        var values = options.Select(option => PlayerPrefs.GetInt(CafeGraphicsSettings.PreferencePrefix + option)).ToArray();
        var originalVisuals = options.Select(option => menu.graphics.Get(option)).ToArray();
        string[] audioKeys = { CafeAudioSettings.FXPreference, CafeAudioSettings.MusicPreference };
        var audioSaved = audioKeys.Select(PlayerPrefs.HasKey).ToArray();
        var audioValues = audioKeys.Select(key => PlayerPrefs.GetFloat(key, 1f)).ToArray();
        var keyboard = InputSystem.AddDevice<Keyboard>("Cafe Menu Test Keyboard");
        bool passed = false;
        try
        {
            Check(menu.CurrentScreen == CafeMenuController.Screen.Hidden && !menu.menuCanvas.gameObject.activeSelf && Time.timeScale == 1,
                "The title menu is hidden by default while gameplay starts");
            menu.OpenMainMenu();
            yield return null;
            Check(menu.CurrentScreen == CafeMenuController.Screen.Main, "The title menu can be opened when needed");
            Check(menu.menuCanvas.renderMode == RenderMode.WorldSpace, "Menu is an in-world canvas");
            var orderCard = GameObject.Find("Fixed Order Card");
            var forward = Vector3.ProjectOnPlane(menu.viewer.transform.forward, Vector3.up).normalized;
            Check(Vector3.Dot(menu.menuCanvas.transform.position - menu.viewer.transform.position, forward) <
                Vector3.Dot(orderCard.transform.position - menu.viewer.transform.position, forward), "Menu opens in front of the order board");
            Check(EventSystem.current.currentInputModule is XRUIInputModule input && input.enableXRInput && !input.enableMouseInput &&
                !input.enableTouchInput && !input.enableGamepadInput && !input.enableJoystickInput,
                "Menu input is XR-ray only");
            foreach (var hand in UnityEngine.Object.FindObjectsByType<NearFarInteractor>())
            {
                Check(hand.enableUIInteraction && !hand.blockUIOnInteractableSelection && hand.uiPressInput.inputActionReferencePerformed,
                    "Near-Far controller has UI ray and press input enabled");
                Check(!menu.Process(hand, GameObject.Find("Patty").GetComponent<XRGrabInteractable>()), "Main menu blocks new gameplay grabs");
            }
            Click(menu, menu.mainPanel.transform.Find("Settings").gameObject);
            yield return null;
            Check(menu.CurrentScreen == CafeMenuController.Screen.Settings && menu.graphicsToggles.Length == 6, "Settings contains all six graphics switches");
            string[] fields = { "warmLighting", "materialFinishes", "beachHorizon", "hotSummerSun", "surfaceTextures", "canopyShade" };
            for (int index = 0; index < options.Length; index++)
            {
                bool before = menu.graphics.Get(options[index]);
                Click(menu, menu.graphicsToggles[index].gameObject);
                Check(menu.graphics.Get(options[index]) == !before, "Toggle applies " + options[index]);
                Check(PlayerPrefs.GetInt(CafeGraphicsSettings.PreferencePrefix + options[index]) == (before ? 0 : 1), "Toggle saves " + options[index]);
                typeof(CafeVisualOptions).GetField(fields[index]).SetValue(menu.graphics.visuals, before);
                menu.graphics.Load();
                Check(menu.graphics.Get(options[index]) == !before, "Saved setting reloads " + options[index]);
            }
            Check(menu.graphics.visuals.horizon.activeSelf == menu.graphics.Get(CafeGraphicsSettings.Option.BeachHorizon), "Graphics changes update the scene");
            menu.fxVolumeSlider.value = .25f;
            menu.musicVolumeSlider.value = .75f;
            menu.audioSettings.Load();
            menu.SyncSettings();
            Check(menu.fxVolumeSlider.value == .25f && menu.musicVolumeSlider.value == .75f, "FX and music sliders persist independently");
            yield return Escape(keyboard);
            Check(menu.CurrentScreen == CafeMenuController.Screen.Main && Time.timeScale == 1, "Escape returns settings to main menu");
            Click(menu, menu.mainPanel.transform.Find("Start Shift").gameObject);
            yield return null;
            Check(!menu.IsOpen && Time.timeScale == 1 && !AudioListener.pause, "Start resumes gameplay and audio");
            var moveProvider = UnityEngine.Object.FindAnyObjectByType<DynamicMoveProvider>();
            var playerRoot = moveProvider.transform.root;
            var startPosition = playerRoot.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
            for (int frame = 0; frame < 20; frame++) yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            for (int frame = 0; frame < 2; frame++) yield return null;
            Check(Vector3.Distance(startPosition, playerRoot.position) > .05f, "Editor keyboard input moves the XR origin during gameplay");
            RPVRPickupSmokeTest.Run();
            yield return Escape(keyboard);
            Check(menu.CurrentScreen == CafeMenuController.Screen.Pause && Time.timeScale == 0 && AudioListener.pause, "Escape opens pause, freezes game time, and pauses audio");
            Check(!UnityEngine.Object.FindObjectsByType<LocomotionProvider>().Any(provider => provider.enabled), "Pause suspends locomotion without disabling UI");
            float frozen = Time.time;
            for (int frame = 0; frame < 3; frame++) yield return null;
            Check(Time.time == frozen, "Game time stays frozen while menus work");
            Click(menu, menu.pausePanel.transform.Find("Settings").gameObject);
            yield return null;
            Click(menu, menu.settingsPanel.transform.Find("Back").gameObject);
            Check(menu.CurrentScreen == CafeMenuController.Screen.Pause && Time.timeScale == 0, "Back returns settings to the frozen pause screen");
            yield return Escape(keyboard);
            Check(!menu.IsOpen && Time.timeScale == 1, "Escape resumes the paused shift");
            menu.PauseGame();
            menu.enabled = false;
            Check(Time.timeScale == 1 && !AudioListener.pause && !menu.menuCanvas.gameObject.activeSelf, "Disabling menu restores time and audio and hides UI");
            menu.enabled = true;
            menu.PauseGame();
            yield return null;
            var cup = UnityEngine.Object.FindAnyObjectByType<SodaFillable>();
            cup.fillProgress = .5f;
            var oldInstance = menu.GetEntityId();
            Click(menu, menu.pausePanel.transform.Find("Main Menu").gameObject);
            float deadline = Time.realtimeSinceStartup + 15;
            do
            {
                yield return null;
                menu = UnityEngine.Object.FindAnyObjectByType<CafeMenuController>();
            }
            while ((!menu || menu.GetEntityId() == oldInstance || menu.CurrentScreen != CafeMenuController.Screen.Main) && Time.realtimeSinceStartup < deadline);
            Check(menu && menu.GetEntityId() != oldInstance && menu.CurrentScreen == CafeMenuController.Screen.Main && Time.timeScale == 1,
                "Main Menu reloads a fresh paused shift");
            Check(UnityEngine.Object.FindAnyObjectByType<SodaFillable>().fillProgress == 0, "Returning to main menu resets gameplay state");
            passed = true;
            File.AppendAllText(ResultPath, "PASS\n");
            Debug.Log("RPVR world-space menu smoke test passed.");
        }
        finally
        {
            if (menu)
            {
                for (int index = 0; index < options.Length; index++) menu.graphics.Set(options[index], originalVisuals[index]);
                menu.SyncSettings();
                if (!passed) menu.StartGame();
            }
            for (int index = 0; index < options.Length; index++)
            {
                string key = CafeGraphicsSettings.PreferencePrefix + options[index];
                if (saved[index]) PlayerPrefs.SetInt(key, values[index]);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
            for (int index = 0; index < audioKeys.Length; index++)
            {
                if (audioSaved[index]) PlayerPrefs.SetFloat(audioKeys[index], audioValues[index]);
                else PlayerPrefs.DeleteKey(audioKeys[index]);
            }
            PlayerPrefs.Save();
            if (menu) { menu.audioSettings.Load(); menu.SyncSettings(); }
            InputSystem.RemoveDevice(keyboard);
        }
    }

    private static IEnumerator Escape(Keyboard keyboard)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        for (int frame = 0; frame < 3; frame++) yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        for (int frame = 0; frame < 2; frame++) yield return null;
    }

    private static void Click(CafeMenuController menu, GameObject target)
    {
        Canvas.ForceUpdateCanvases();
        var start = menu.viewer.transform.position;
        var direction = (target.transform.position - start).normalized;
        var data = new TrackedDeviceEventData(EventSystem.current)
        {
            layerMask = ~0,
            rayPoints = new List<Vector3> { start, target.transform.position + direction * .1f },
            button = PointerEventData.InputButton.Left
        };
        var hits = new List<RaycastResult>();
        menu.menuCanvas.GetComponent<TrackedDeviceGraphicRaycaster>().Raycast(data, hits);
        Check(hits.Any(hit => hit.gameObject == target), "XR ray reaches " + target.name);
        ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
    }

    private static void Check(bool condition, string message)
    {
        File.AppendAllText(ResultPath, (condition ? "OK " : "FAIL ") + message + "\n");
        if (!condition) throw new InvalidOperationException(message);
    }
}
