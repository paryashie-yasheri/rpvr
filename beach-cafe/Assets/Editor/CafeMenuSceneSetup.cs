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
    private static readonly Color Background = new Color(.98f, .91f, .74f, .98f);
    private static readonly Color Surface = new Color(.54f, .83f, .76f);
    private static readonly Color Accent = new Color(1f, .38f, .23f);
    private static readonly Color Ink = new Color(.08f, .22f, .24f);

    [MenuItem("Beach Restaurant/Setup World Space Menus")]
    public static void Setup()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
        var existing = GameObject.Find("Cafe Menus");
        if (existing)
        {
            ApplySummerStyle(existing);
            EditorSceneManager.MarkSceneDirty(existing.scene);
            EditorSceneManager.SaveOpenScenes();
            return;
        }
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
        Label("Brand", canvasRect, "BEACH CAFE", new Vector2(680, 54), new Vector2(0, 428), 30, Ink);
        menu.mainPanel = Panel("Main Menu", canvasRect);
        Label("Title", menu.mainPanel.transform, "Ready to serve?", new Vector2(680, 90), new Vector2(0, 205), 42, Ink);
        Button("Start Shift", menu.mainPanel.transform, 45, menu.StartGame, true);
        Button("Settings", menu.mainPanel.transform, -55, menu.OpenSettings);
        Button("Quit", menu.mainPanel.transform, -155, menu.QuitGame);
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
            var box = Image("Checkbox", row.transform, new Vector2(38, 38), new Vector2(295, 0), new Color(.13f, .34f, .32f));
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

    private static void ApplySummerStyle(GameObject root)
    {
        var menu = root.GetComponent<CafeMenuController>();
        menu.menuDistance = .95f;
        menu.menuVerticalOffset = .1f;
        menu.PlaceInFrontOfViewer();
        var canvas = menu.menuCanvas.transform;
        SetImage(canvas.Find("Backdrop"), Background);
        SetImage(canvas.Find("Accent"), Accent);
        SetText(canvas.Find("Brand"), Ink);

        var main = menu.mainPanel.transform;
        var description = main.Find("Description");
        if (description) Object.DestroyImmediate(description.gameObject);
        var title = main.Find("Title");
        SetText(title, Ink);
        SetLabelText(title, "Ready to serve?");
        title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 205);
        SetButton(main, "Start Shift", 45, Accent);
        SetButton(main, "Settings", -55, Surface);
        SetButton(main, "Quit", -155, Surface);

        SetButton(menu.pausePanel.transform, "Resume", 85, Accent);
        SetButton(menu.pausePanel.transform, "Settings", -10, Surface);
        SetButton(menu.pausePanel.transform, "Main Menu", -105, Surface);
        SetButton(menu.pausePanel.transform, "Quit", -200, Surface);
        SetText(menu.pausePanel.transform.Find("Title"), Ink);
        SetText(menu.settingsPanel.transform.Find("Title"), Ink);
        SetText(canvas.Find("Controls"), Ink);

        foreach (var toggle in menu.graphicsToggles)
        {
            toggle.targetGraphic.color = Surface;
            SetColors(toggle);
            SetText(toggle.transform.Find("Label"), Ink);
            SetImage(toggle.transform.Find("Checkbox"), new Color(.13f, .34f, .32f));
            SetImage(toggle.transform.Find("Checkbox/Enabled"), Accent);
        }

        foreach (var slider in new[] { menu.fxVolumeSlider, menu.musicVolumeSlider })
        {
            SetImage(slider.transform, new Color(.13f, .34f, .32f));
            SetImage(slider.fillRect, Accent);
            SetImage(slider.handleRect, new Color(1f, .96f, .84f));
            SetColors(slider);
        }
        SetText(menu.fxVolumeLabel.transform, Ink);
        SetText(menu.musicVolumeLabel.transform, Ink);
        SetText(menu.settingsPanel.transform.Find("Saved Hint"), Ink);
        SetButton(menu.settingsPanel.transform, "Back", -343, Accent);
    }

    private static void SetButton(Transform parent, string name, float vertical, Color color)
    {
        var button = parent.Find(name);
        var image = button.GetComponent<Image>();
        image.color = color;
        button.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, vertical);
        SetColors(button.GetComponent<Button>());
        SetText(button.Find("Label"), Ink);
    }

    private static void SetImage(Transform target, Color color)
    {
        if (target && target.TryGetComponent(out Image image)) image.color = color;
    }

    private static void SetText(Transform target, Color color)
    {
        if (target && target.TryGetComponent(out Text text)) text.color = color;
    }

    private static void SetLabelText(Transform target, string value)
    {
        if (target && target.TryGetComponent(out Text text)) text.text = value;
    }

    private static Slider VolumeSlider(string name, Transform parent, float vertical, out Text label)
    {
        var row = Image(name + " Row", parent, new Vector2(680, 80), new Vector2(0, vertical), Surface);
        row.raycastTarget = false;
        label = Label("Label", row.transform, name + "  100%", new Vector2(620, 32), new Vector2(0, 22), 23, Ink, TextAnchor.MiddleLeft);
        var track = Image(name + " Slider", row.transform, new Vector2(640, 40), new Vector2(0, -15), new Color(.13f, .34f, .32f));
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
        Label("Label", image.transform, name, new Vector2(650, 70), Vector2.zero, 30, Ink);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static void SetColors(Selectable selectable)
    {
        var baseColor = selectable.targetGraphic ? selectable.targetGraphic.color : Color.white;
        var colors = selectable.colors;
        colors.normalColor = baseColor;
        colors.highlightedColor = baseColor;
        colors.pressedColor = baseColor;
        colors.selectedColor = baseColor;
        colors.disabledColor = baseColor;
        colors.colorMultiplier = 1f;
        selectable.colors = colors;
        var navigation = selectable.navigation;
        navigation.mode = Navigation.Mode.None;
        selectable.navigation = navigation;

        var existing = selectable.transform.Find("Hover White Overlay");
        RectTransform overlayRect;
        Image overlay;
        if (existing)
        {
            overlayRect = existing.GetComponent<RectTransform>();
            overlay = existing.GetComponent<Image>();
        }
        else
        {
            overlayRect = Rect("Hover White Overlay", selectable.transform, Vector2.zero, Vector2.zero);
            overlay = overlayRect.gameObject.AddComponent<Image>();
        }
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.pivot = new Vector2(.5f, .5f);
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlay.raycastTarget = false;
        overlay.color = new Color(1f, 1f, 1f, .1f);
        overlayRect.SetAsFirstSibling();
        overlay.gameObject.SetActive(false);
        var hover = selectable.GetComponent<UIWhiteHoverOverlay>();
        if (!hover) hover = selectable.gameObject.AddComponent<UIWhiteHoverOverlay>();
        hover.overlay = overlay;
    }
}
