using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class CafeMenuSceneSetup
{
    private static readonly Color Background = new Color(.025f, .065f, .09f, .98f);
    private static readonly Color Surface = new Color(.07f, .15f, .19f);
    private static readonly Color Accent = new Color(1f, .69f, .26f);
    private static readonly Color Ink = new Color(.96f, .94f, .86f);

    [MenuItem("Beach Restaurant/Setup World Space Menus")]
    public static void Setup()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
        var existing = GameObject.Find("Cafe Menus");
        if (existing) Object.DestroyImmediate(existing);
        var root = new GameObject("Cafe Menus");
        var graphics = root.AddComponent<CafeGraphicsSettings>();
        graphics.visuals = Object.FindAnyObjectByType<CafeVisualOptions>();
        if (!graphics.visuals) throw new System.InvalidOperationException("Cafe visual options are missing.");
        var menu = root.AddComponent<CafeMenuController>();
        menu.graphics = graphics;
        menu.audioSettings = root.AddComponent<CafeAudioSettings>();
        menu.viewer = Camera.main;
        var canvasRect = Rect("World Space Menu", root.transform, new Vector2(800, 920), Vector2.zero);
        var canvas = canvasRect.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        canvas.sortingOrder = 100;
        canvasRect.localScale = Vector3.one * .00085f;
        canvasRect.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
        menu.menuCanvas = canvas;
        Image("Backdrop", canvasRect, new Vector2(800, 920), Vector2.zero, Background);
        Image("Accent", canvasRect, new Vector2(680, 5), new Vector2(0, 395), Accent);
        Label("Brand", canvasRect, "BEACH CAFE", new Vector2(680, 54), new Vector2(0, 428), 30, Accent);
        menu.mainPanel = Panel("Main Menu", canvasRect);
        Label("Title", menu.mainPanel.transform, "A fresh shift awaits", new Vector2(680, 90), new Vector2(0, 215), 42, Ink);
        Label("Description", menu.mainPanel.transform, "Cook, pour, and serve by the sea.", new Vector2(680, 50), new Vector2(0, 145), 25, Ink);
        Button("Start Shift", menu.mainPanel.transform, -5, menu.StartGame, true);
        Button("Settings", menu.mainPanel.transform, -100, menu.OpenSettings);
        Button("Quit", menu.mainPanel.transform, -195, menu.QuitGame);
        menu.pausePanel = Panel("Pause Menu", canvasRect);
        Label("Title", menu.pausePanel.transform, "Shift paused", new Vector2(680, 90), new Vector2(0, 215), 42, Ink);
        Button("Resume", menu.pausePanel.transform, 85, menu.ResumeGame, true);
        Button("Settings", menu.pausePanel.transform, -10, menu.OpenSettings);
        Button("Main Menu", menu.pausePanel.transform, -105, menu.ReturnToMainMenu);
        Button("Quit", menu.pausePanel.transform, -200, menu.QuitGame);
        menu.settingsPanel = Panel("Settings Menu", canvasRect);
        Label("Title", menu.settingsPanel.transform, "Settings", new Vector2(680, 65), new Vector2(0, 345), 36, Ink);
        var toggles = new List<Toggle>();
        string[] names = { "Warm lighting", "Material finishes", "Beach horizon", "Hot summer sun", "Surface textures", "Canopy shade" };
        for (int index = 0; index < names.Length; index++)
        {
            var row = Image(names[index], menu.settingsPanel.transform, new Vector2(680, 46), new Vector2(0, 270 - index * 54), Surface);
            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = row;
            var box = Image("Checkbox", row.transform, new Vector2(38, 38), new Vector2(295, 0), new Color(.02f, .04f, .05f));
            var check = Image("Enabled", box.transform, new Vector2(26, 26), Vector2.zero, Accent);
            toggle.graphic = check;
            box.raycastTarget = false;
            check.raycastTarget = false;
            toggle.isOn = graphics.Get((CafeGraphicsSettings.Option)index);
            Label("Label", row.transform, names[index], new Vector2(540, 44), new Vector2(-40, 0), 25, Ink, TextAnchor.MiddleLeft);
            SetColors(toggle);
            toggles.Add(toggle);
        }
        menu.graphicsToggles = toggles.ToArray();
        menu.fxVolumeSlider = VolumeSlider("FX volume", menu.settingsPanel.transform, -95, out menu.fxVolumeLabel);
        menu.musicVolumeSlider = VolumeSlider("BG music volume", menu.settingsPanel.transform, -195, out menu.musicVolumeLabel);
        Label("Saved Hint", menu.settingsPanel.transform, "Graphics and volume preferences are saved.", new Vector2(680, 36), new Vector2(0, -269), 20, Ink);
        Button("Back", menu.settingsPanel.transform, -343, menu.Back, true);
        Label("Controls", canvasRect, "Move with controller stick  |  Aim ray  |  Menu button to pause", new Vector2(740, 32), new Vector2(0, -431), 17, Ink);
        menu.pausePanel.SetActive(false);
        menu.settingsPanel.SetActive(false);
        menu.PlaceInFrontOfViewer();
        var eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (!eventSystem) eventSystem = new GameObject("EventSystem").AddComponent<EventSystem>();
        foreach (var module in eventSystem.GetComponents<BaseInputModule>())
            if (!(module is XRUIInputModule)) module.enabled = false;
        var input = eventSystem.GetComponent<XRUIInputModule>();
        if (!input) input = eventSystem.gameObject.AddComponent<XRUIInputModule>();
        input.enableXRInput = true;
        input.enableMouseInput = false;
        input.enableTouchInput = false;
        input.enableGamepadInput = false;
        input.enableJoystickInput = false;
        foreach (var hand in Object.FindObjectsByType<NearFarInteractor>())
        {
            hand.enableUIInteraction = true;
            hand.blockUIOnInteractableSelection = false;
            EditorUtility.SetDirty(hand);
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveOpenScenes();
    }

    private static GameObject Panel(string name, Transform parent) => Rect(name, parent, new Vector2(800, 920), Vector2.zero).gameObject;

    private static Slider VolumeSlider(string name, Transform parent, float vertical, out Text label)
    {
        var row = Image(name + " Row", parent, new Vector2(680, 80), new Vector2(0, vertical), Surface);
        row.raycastTarget = false;
        label = Label("Label", row.transform, name + "  100%", new Vector2(620, 32), new Vector2(0, 22), 23, Ink, TextAnchor.MiddleLeft);
        var track = Image(name + " Slider", row.transform, new Vector2(640, 40), new Vector2(0, -15), new Color(.02f, .04f, .05f));
        var slider = track.gameObject.AddComponent<Slider>();
        var fillArea = Rect("Fill Area", track.transform, new Vector2(600, 10), Vector2.zero);
        var fill = Image("Fill", fillArea, new Vector2(600, 10), Vector2.zero, Accent);
        fill.raycastTarget = false;
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        var handleArea = Rect("Handle Area", track.transform, new Vector2(600, 40), Vector2.zero);
        var handle = Image("Handle", handleArea, new Vector2(28, 36), Vector2.zero, Ink);
        handle.raycastTarget = false;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        handle.rectTransform.sizeDelta = new Vector2(28, -4);
        slider.targetGraphic = handle;
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.value = 1;
        SetColors(slider);
        return slider;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = LayerMask.NameToLayer("UI");
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static Image Image(string name, Transform parent, Vector2 size, Vector2 position, Color color)
    {
        var image = Rect(name, parent, size, position).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static Text Label(string name, Transform parent, string content, Vector2 size, Vector2 position, int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var text = Rect(name, parent, size, position).gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static void Button(string name, Transform parent, float vertical, UnityAction action, bool primary = false)
    {
        var image = Image(name, parent, new Vector2(680, 76), new Vector2(0, vertical), primary ? Accent : Surface);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        SetColors(button);
        Label("Label", image.transform, name, new Vector2(650, 70), Vector2.zero, 30, primary ? Background : Ink);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static void SetColors(Selectable selectable)
    {
        var colors = selectable.colors;
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
        colors.pressedColor = new Color(.72f, .85f, .9f);
        colors.selectedColor = colors.normalColor;
        selectable.colors = colors;
        var navigation = selectable.navigation;
        navigation.mode = Navigation.Mode.None;
        selectable.navigation = navigation;
    }
}
