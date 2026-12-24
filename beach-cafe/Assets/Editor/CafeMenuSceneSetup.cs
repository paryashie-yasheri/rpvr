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
    private const string RegularFontPath = "Assets/BeachRestaurant/Fonts/FiraSans-Regular.ttf";
    private static readonly Color Background = new Color(.99f, .965f, .90f, .99f);
    private static readonly Color Surface = new Color(.84f, .92f, .88f);
    private static readonly Color Accent = new Color(.68f, .12f, .08f);
    private static readonly Color Ink = new Color(.045f, .15f, .18f);
    private static readonly Color Paper = new Color(1f, .975f, .91f);

    [MenuItem("Beach Restaurant/Setup World Space Menus")]
    public static void Setup()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
        var existing = GameObject.Find("Cafe Menus");
        var existingMenu = existing ? existing.GetComponent<CafeMenuController>() : null;
        var boardMenuAnchor = existingMenu ? existingMenu.boardMenuAnchor : null;
        if (existing) Object.DestroyImmediate(existing);
        var root = new GameObject("Cafe Menus");
        var graphics = root.AddComponent<CafeGraphicsSettings>();
        graphics.visuals = Object.FindAnyObjectByType<CafeVisualOptions>();
        if (!graphics.visuals) throw new System.InvalidOperationException("Cafe visual options are missing.");
        var menu = root.AddComponent<CafeMenuController>();
        menu.graphics = graphics;
        menu.audioSettings = root.AddComponent<CafeAudioSettings>();
        menu.viewer = Camera.main;
        menu.pauseDimShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BeachRestaurant/Shaders/PauseWorldDim.shader");
        menu.buttonClick = AssetDatabase.LoadAssetAtPath<AudioClip>(
            "Assets/Samples/XR Interaction Toolkit/3.4.1/Starter Assets/DemoAssets/Audio/Button Pop.wav");
        menu.boardMenuAnchor = boardMenuAnchor;
        var canvasRect = Rect("World Space Menu", root.transform, new Vector2(800, 920), Vector2.zero);
        var canvas = canvasRect.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        canvas.sortingOrder = 100;
        canvasRect.localScale = Vector3.one * .0008f;
        canvasRect.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
        menu.menuCanvas = canvas;
        menu.showMainMenuOnStart = true;
        menu.menuVerticalOffset = 0f;
        Image("Backdrop", canvasRect, new Vector2(800, 920), Vector2.zero, Background);
        Image("Accent", canvasRect, new Vector2(680, 5), new Vector2(0, 395), Accent);
        Label("Brand", canvasRect, "BEACH CAFE", new Vector2(680, 60), new Vector2(0, 428), 38, Ink);
        menu.mainPanel = Panel("Main Menu", canvasRect);
        Label("Title", menu.mainPanel.transform, "Ready to serve?", new Vector2(680, 90), new Vector2(0, 205), 54, Ink);
        Button("Start Shift", menu.mainPanel.transform, 45, menu.StartGame, CafeMenuIconGraphic.IconKind.Play, true);
        Button("Settings", menu.mainPanel.transform, -55, menu.OpenSettings, CafeMenuIconGraphic.IconKind.Gear);
        Button("Quit", menu.mainPanel.transform, -155, menu.QuitGame, CafeMenuIconGraphic.IconKind.Exit);
        menu.pausePanel = Panel("Pause Menu", canvasRect);
        Label("Title", menu.pausePanel.transform, "Shift paused", new Vector2(680, 90), new Vector2(0, 215), 54, Ink);
        Button("Resume", menu.pausePanel.transform, 85, menu.ResumeGame, CafeMenuIconGraphic.IconKind.Play, true);
        Button("Settings", menu.pausePanel.transform, -10, menu.OpenSettings, CafeMenuIconGraphic.IconKind.Gear);
        Button("Main Menu", menu.pausePanel.transform, -105, menu.ReturnToMainMenu, CafeMenuIconGraphic.IconKind.Home);
        Button("Quit", menu.pausePanel.transform, -200, menu.QuitGame, CafeMenuIconGraphic.IconKind.Exit);
        menu.settingsPanel = Panel("Settings Menu", canvasRect);
        Label("Title", menu.settingsPanel.transform, "Settings", new Vector2(680, 70), new Vector2(0, 345), 48, Ink);
        var toggles = new List<Toggle>();
        string[] names = { "Warm lighting", "Material finishes", "Beach horizon", "Hot summer sun", "Surface textures", "Canopy shade" };
        var toggleIcons = new[]
        {
            CafeMenuIconGraphic.IconKind.Light, CafeMenuIconGraphic.IconKind.Finish,
            CafeMenuIconGraphic.IconKind.Horizon, CafeMenuIconGraphic.IconKind.Sun,
            CafeMenuIconGraphic.IconKind.Texture, CafeMenuIconGraphic.IconKind.Shade
        };
        for (int index = 0; index < names.Length; index++)
        {
            var row = Image(names[index], menu.settingsPanel.transform, new Vector2(680, 48), new Vector2(0, 270 - index * 54), Surface);
            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = row;
            var box = Image("Checkbox", row.transform, new Vector2(38, 38), new Vector2(295, 0), new Color(.13f, .34f, .32f));
            var check = Image("Enabled", box.transform, new Vector2(26, 26), Vector2.zero, Accent);
            toggle.graphic = check;
            box.raycastTarget = false;
            check.raycastTarget = false;
            toggle.isOn = graphics.Get((CafeGraphicsSettings.Option)index);
            AddIcon(row.transform, "Option Icon", toggleIcons[index], new Vector2(36, 36), new Vector2(-300, 0), Accent);
            Label("Label", row.transform, names[index], new Vector2(500, 46), new Vector2(-20, 0), 30, Ink, TextAnchor.MiddleLeft);
            SetColors(toggle);
            toggles.Add(toggle);
        }
        menu.graphicsToggles = toggles.ToArray();
        menu.fxVolumeSlider = VolumeSlider("FX volume", menu.settingsPanel.transform, -95, out menu.fxVolumeLabel);
        menu.musicVolumeSlider = VolumeSlider("BG music volume", menu.settingsPanel.transform, -195, out menu.musicVolumeLabel);
        Label("Saved Hint", menu.settingsPanel.transform, "Graphics and volume preferences are saved.", new Vector2(680, 38), new Vector2(0, -269), 24, Ink);
        Button("Back", menu.settingsPanel.transform, -343, menu.Back, CafeMenuIconGraphic.IconKind.Back, true);
        EnsureResultsPanel(menu, canvasRect);
        menu.pausePanel.SetActive(false);
        menu.settingsPanel.SetActive(false);
        menu.resultsPanel.SetActive(false);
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
        EnsureResultsPanel(menu, menu.menuCanvas.transform as RectTransform);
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

        SetText(menu.resultsPanel.transform.Find("Title"), Ink);
        SetText(menu.resultsCashLabel.transform, Accent);
        SetText(menu.resultsSummaryLabel.transform, Ink);
        SetButton(menu.resultsPanel.transform, "Main Menu", -80, Accent);
        SetButton(menu.resultsPanel.transform, "Quit", -180, Surface);
    }

    private static void EnsureResultsPanel(CafeMenuController menu, RectTransform canvas)
    {
        if (!menu || !canvas) return;
        var panelTransform = canvas.Find("Results Panel");
        if (!panelTransform)
        {
            var panel = Panel("Results Panel", canvas);
            Label("Title", panel.transform, "Shift complete", new Vector2(680, 90), new Vector2(0, 205), 54, Ink);
            Label("Earnings Caption", panel.transform, "FINAL CASH", new Vector2(680, 42), new Vector2(0, 104), 30, Ink);
            Label("Final Cash", panel.transform, "$0", new Vector2(680, 110), new Vector2(0, 27), 88, Ink);
            Label("Orders Served", panel.transform, "Orders served: 0", new Vector2(680, 42), new Vector2(0, -42), 30, Ink);
            Button("Main Menu", panel.transform, -80, menu.ReturnToMainMenu, CafeMenuIconGraphic.IconKind.Home, true);
            Button("Quit", panel.transform, -180, menu.QuitGame, CafeMenuIconGraphic.IconKind.Exit);
            panel.SetActive(false);
            panelTransform = panel.transform;
        }
        menu.resultsPanel = panelTransform.gameObject;
        menu.resultsCashLabel = panelTransform.Find("Final Cash").GetComponent<Text>();
        menu.resultsSummaryLabel = panelTransform.Find("Orders Served").GetComponent<Text>();
        menu.resultsPanel.SetActive(false);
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
        var icon = name == "FX volume" ? CafeMenuIconGraphic.IconKind.Sound : CafeMenuIconGraphic.IconKind.Music;
        AddIcon(row.transform, "Volume Icon", icon, new Vector2(34, 34), new Vector2(-300, 22), Accent);
        label = Label("Label", row.transform, name == "FX volume" ? "SFX  100%" : "MUSIC  100%",
            new Vector2(500, 36), new Vector2(-15, 22), 30, Ink, TextAnchor.MiddleLeft);
        var track = Image(name + " Slider", row.transform, new Vector2(640, 40), new Vector2(0, -15), Ink);
        var slider = track.gameObject.AddComponent<Slider>();
        var fillArea = Rect("Fill Area", track.transform, new Vector2(600, 10), Vector2.zero);
        var fill = Image("Fill", fillArea, new Vector2(600, 10), Vector2.zero, Accent);
        fill.raycastTarget = false;
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
        var handleArea = Rect("Handle Area", track.transform, new Vector2(600, 40), Vector2.zero);
        var handle = Image("Handle", handleArea, new Vector2(34, 38), Vector2.zero, Paper);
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
        text.font = AssetDatabase.LoadAssetAtPath<Font>(RegularFontPath);
        if (!text.font) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static void Button(string name, Transform parent, float vertical, UnityAction action,
        CafeMenuIconGraphic.IconKind icon, bool primary = false)
    {
        var image = Image(name, parent, new Vector2(680, 86), new Vector2(0, vertical), primary ? Accent : Surface);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        SetColors(button);
        Color foreground = primary ? Paper : Ink;
        AddIcon(image.transform, "Icon", icon, new Vector2(46, 46), new Vector2(-286, 0), foreground);
        var label = Label("Label", image.transform, name == "Quit" ? "EXIT" : name,
            new Vector2(560, 78), new Vector2(24, 0), 36, foreground);
        label.fontStyle = FontStyle.Bold;
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static CafeMenuIconGraphic AddIcon(Transform parent, string name, CafeMenuIconGraphic.IconKind icon,
        Vector2 size, Vector2 position, Color color)
    {
        var iconObject = Rect(name, parent, size, position).gameObject;
        if (!iconObject.GetComponent<CanvasRenderer>()) iconObject.AddComponent<CanvasRenderer>();
        var graphic = iconObject.AddComponent<CafeMenuIconGraphic>();
        graphic.icon = icon;
        graphic.color = color;
        graphic.raycastTarget = false;
        return graphic;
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
