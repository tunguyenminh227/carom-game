using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Hàm dựng UI dùng chung cho các Editor script dựng scene/lớp phủ theo docs/menu-ui.md
/// (tham chiếu 2400 x 1080, Canvas Scaler Scale With Screen Size, Match = 1). Dùng bởi
/// MenuSceneBuilder (scene Menu, Loading) và PauseOverlayBuilder (lớp phủ Tạm dừng trong
/// CaromTable) để không lặp lại code dựng nút, thanh kéo, toggle, lớp phủ Cài đặt...
/// </summary>
public static class EditorUiKit
{
    public const float RefWidth = 2400f, RefHeight = 1080f;

    public static readonly Color ButtonColor = new Color(0.55f, 0.42f, 0.20f, 1f);
    public static readonly Color BackgroundColor = new Color(0.08f, 0.09f, 0.08f, 1f);

    public static void CreateEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    public static void CreateCamera()
    {
        var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        var cam = go.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        go.tag = "MainCamera";
    }

    public static GameObject CreateCanvas(string name)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
        scaler.matchWidthOrHeight = 1f; // Match = 1, theo chiều cao
        return go;
    }

    public static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Quy đổi (x, y, rộng, cao) trong bảng docs/menu-ui.md (gốc trên-trái, y xuống) sang
    /// anchoredPosition kiểu Unity (gốc giữa Canvas, y lên) ở cùng đơn vị với refResolution.
    /// </summary>
    public static Vector2 ToAnchoredPos(float x, float y, float w, float h)
    {
        float cx = x + w / 2f;
        float cy = y + h / 2f;
        return new Vector2(cx - RefWidth / 2f, RefHeight / 2f - cy);
    }

    public static GameObject CreateImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
    }

    public static GameObject CreateText(Transform parent, string name, string text, int fontSize, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var go = new GameObject(name, typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.text = text;
        t.fontSize = fontSize;
        t.alignment = alignment;
        t.color = Color.white;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return go;
    }

    public static Button CreateButtonRaw(Transform parent, string name, string label, int fontSize, out RectTransform rect)
    {
        var go = new GameObject(name, typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        rect = go.GetComponent<RectTransform>();
        rect.pivot = new Vector2(0.5f, 0.5f);
        go.GetComponent<Image>().color = ButtonColor;

        var textGO = CreateText(go.transform, "Label", label, fontSize);
        StretchFull(textGO.GetComponent<RectTransform>());

        return go.GetComponent<Button>();
    }

    public static Button CreateButton(Transform parent, string name, string label, float x, float y, float w, float h, int fontSize)
    {
        var btn = CreateButtonRaw(parent, name, label, fontSize, out RectTransform rect);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = ToAnchoredPos(x, y, w, h);
        return btn;
    }

    public static GameObject CreateProgressSlider(Transform parent, out Slider slider)
    {
        var go = new GameObject("ProgressBar", typeof(Slider));
        go.transform.SetParent(parent, false);
        slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;

        var bgGO = CreateImage(go.transform, "Background", new Color(1f, 1f, 1f, 0.15f));
        StretchFull(bgGO.GetComponent<RectTransform>());

        var fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaGO.transform.SetParent(go.transform, false);
        StretchFull(fillAreaGO.GetComponent<RectTransform>());

        var fillGO = CreateImage(fillAreaGO.transform, "Fill", new Color(0.8f, 0.65f, 0.25f, 1f));
        var fillRect = fillGO.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        slider.fillRect = fillRect;
        slider.targetGraphic = fillGO.GetComponent<Image>();
        slider.direction = Slider.Direction.LeftToRight;

        return go;
    }

    public static GameObject CreateSettingsOverlay(Transform canvasParent, out SettingsOverlay overlay)
    {
        var rootGO = new GameObject("SettingsOverlay", typeof(SettingsOverlay));
        rootGO.transform.SetParent(canvasParent, false);
        overlay = rootGO.GetComponent<SettingsOverlay>();

        var panelGO = new GameObject("Panel", typeof(Image));
        panelGO.transform.SetParent(rootGO.transform, false);
        StretchFull(panelGO.GetComponent<RectTransform>());
        panelGO.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        var boxGO = CreateImage(panelGO.transform, "Box", new Color(0.15f, 0.15f, 0.15f, 1f));
        boxGO.AddComponent<SettingsPanel>();
        var boxRect = boxGO.GetComponent<RectTransform>();
        boxRect.anchorMin = boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.sizeDelta = new Vector2(1200, 600);
        boxRect.anchoredPosition = Vector2.zero;

        var titleGO = CreateText(boxGO.transform, "Title", "Cài đặt", 40);
        var titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(0, 100);
        titleRect.anchoredPosition = new Vector2(0, -20);

        Button closeBtn = CreateButtonRaw(boxGO.transform, "CloseButton", "Đóng", 32, out RectTransform closeRect);
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.sizeDelta = new Vector2(140, 140);
        closeRect.anchoredPosition = new Vector2(-20, -20);

        UnityEventTools.AddPersistentListener(closeBtn.onClick, overlay.Close);

        // Nội dung thật (task 51), theo docs/menu-ui.md mục "3. Cài đặt".
        var row1 = CreateSettingsRow(boxGO.transform, "BallVolumeRow", 150, 90);
        Slider ballVolumeSlider = CreateLabeledSlider(row1.transform, "Tiếng bi");
        ballVolumeSlider.value = 0.8f;

        var row2 = CreateSettingsRow(boxGO.transform, "MusicVolumeRow", 260, 90);
        Slider musicVolumeSlider = CreateLabeledSlider(row2.transform, "Nhạc nền");
        musicVolumeSlider.value = 0.4f;

        var row3 = CreateSettingsRow(boxGO.transform, "TrailRow", 370, 90);
        Toggle trailToggle = CreateLabeledToggle(row3.transform, "Vệt đường bi");
        trailToggle.isOn = true;

        var row4 = CreateSettingsRow(boxGO.transform, "LanguageRow", 480, 90);
        var languageGroup = row4.AddComponent<ToggleGroup>();
        var langLabelGO = CreateText(row4.transform, "Label", "Ngôn ngữ", 32, TextAnchor.MiddleLeft);
        var langLabelRect = langLabelGO.GetComponent<RectTransform>();
        langLabelRect.anchorMin = new Vector2(0f, 0f);
        langLabelRect.anchorMax = new Vector2(0.4f, 1f);
        langLabelRect.offsetMin = Vector2.zero;
        langLabelRect.offsetMax = Vector2.zero;

        Toggle vietnameseToggle = CreateRadioOption(row4.transform, "Tiếng Việt", languageGroup, new Vector2(0.42f, 0.5f));
        Toggle englishToggle = CreateRadioOption(row4.transform, "English", languageGroup, new Vector2(0.72f, 0.5f));
        vietnameseToggle.isOn = true;

        var panelSO = new SerializedObject(boxGO.GetComponent<SettingsPanel>());
        panelSO.FindProperty("ballVolumeSlider").objectReferenceValue = ballVolumeSlider;
        panelSO.FindProperty("musicVolumeSlider").objectReferenceValue = musicVolumeSlider;
        panelSO.FindProperty("trailToggle").objectReferenceValue = trailToggle;
        panelSO.FindProperty("vietnameseToggle").objectReferenceValue = vietnameseToggle;
        panelSO.FindProperty("englishToggle").objectReferenceValue = englishToggle;
        panelSO.ApplyModifiedProperties();
        var settingsPanel = boxGO.GetComponent<SettingsPanel>();

        UnityEventTools.AddPersistentListener(ballVolumeSlider.onValueChanged, settingsPanel.OnBallVolumeChanged);
        UnityEventTools.AddPersistentListener(musicVolumeSlider.onValueChanged, settingsPanel.OnMusicVolumeChanged);
        UnityEventTools.AddPersistentListener(trailToggle.onValueChanged, settingsPanel.OnTrailToggleChanged);
        UnityEventTools.AddPersistentListener(vietnameseToggle.onValueChanged, settingsPanel.OnVietnameseSelected);
        UnityEventTools.AddPersistentListener(englishToggle.onValueChanged, settingsPanel.OnEnglishSelected);

        var overlaySO = new SerializedObject(overlay);
        overlaySO.FindProperty("panel").objectReferenceValue = panelGO;
        overlaySO.ApplyModifiedProperties();

        // Ẩn sẵn lúc lưu scene, vì Awake() ẩn nó chỉ chạy khi Play, không chạy ở Edit mode.
        panelGO.SetActive(false);

        return rootGO;
    }

    /// <summary>Một hàng trong box Cài đặt: full chiều rộng box (trừ lề 60px), neo từ cạnh trên,
    /// cách cạnh trên của box đúng gapFromTop (đơn vị px, dương là xuống dưới).</summary>
    static GameObject CreateSettingsRow(Transform parent, string name, float gapFromTop, float height)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(60, 0);
        rect.offsetMax = new Vector2(-60, 0);
        rect.sizeDelta = new Vector2(0, height);
        rect.anchoredPosition = new Vector2(0, -gapFromTop);
        return go;
    }

    static GameObject CreateSlider(Transform parent, string name, out Slider slider)
    {
        var go = new GameObject(name, typeof(Slider));
        go.transform.SetParent(parent, false);
        slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.direction = Slider.Direction.LeftToRight;

        var bgGO = CreateImage(go.transform, "Background", new Color(1f, 1f, 1f, 0.15f));
        var bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.3f);
        bgRect.anchorMax = new Vector2(1f, 0.7f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        var fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaGO.transform.SetParent(go.transform, false);
        var fillAreaRect = fillAreaGO.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.3f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.7f);
        fillAreaRect.offsetMin = new Vector2(10, 0);
        fillAreaRect.offsetMax = new Vector2(-10, 0);

        var fillGO = CreateImage(fillAreaGO.transform, "Fill", new Color(0.8f, 0.65f, 0.25f, 1f));
        var fillRect = fillGO.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        var handleAreaGO = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleAreaGO.transform.SetParent(go.transform, false);
        var handleAreaRect = handleAreaGO.GetComponent<RectTransform>();
        StretchFull(handleAreaRect);
        handleAreaRect.offsetMin = new Vector2(15, 0);
        handleAreaRect.offsetMax = new Vector2(-15, 0);

        var handleGO = CreateImage(handleAreaGO.transform, "Handle", Color.white);
        var handleRect = handleGO.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(30, 60);
        handleRect.anchorMin = handleRect.anchorMax = new Vector2(0f, 0.5f);

        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleGO.GetComponent<Image>();

        return go;
    }

    static Slider CreateLabeledSlider(Transform rowParent, string label)
    {
        var labelGO = CreateText(rowParent, "Label", label, 32, TextAnchor.MiddleLeft);
        var labelRect = labelGO.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(0.4f, 1f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        GameObject sliderGO = CreateSlider(rowParent, "Slider", out Slider slider);
        var sliderRect = sliderGO.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.42f, 0f);
        sliderRect.anchorMax = new Vector2(1f, 1f);
        sliderRect.offsetMin = Vector2.zero;
        sliderRect.offsetMax = Vector2.zero;

        return slider;
    }

    static Toggle CreateToggle(Transform parent, out RectTransform rect)
    {
        var go = new GameObject("Toggle", typeof(Toggle));
        go.transform.SetParent(parent, false);
        rect = go.GetComponent<RectTransform>();
        var toggle = go.GetComponent<Toggle>();

        var bgGO = CreateImage(go.transform, "Background", new Color(1f, 1f, 1f, 0.15f));
        var bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = bgRect.anchorMax = new Vector2(0f, 0.5f);
        bgRect.pivot = new Vector2(0f, 0.5f);
        bgRect.sizeDelta = new Vector2(70, 70);
        bgRect.anchoredPosition = Vector2.zero;

        var checkGO = CreateImage(bgGO.transform, "Checkmark", new Color(0.8f, 0.65f, 0.25f, 1f));
        var checkRect = checkGO.GetComponent<RectTransform>();
        checkRect.anchorMin = Vector2.zero;
        checkRect.anchorMax = Vector2.one;
        checkRect.offsetMin = new Vector2(14, 14);
        checkRect.offsetMax = new Vector2(-14, -14);

        toggle.targetGraphic = bgGO.GetComponent<Image>();
        toggle.graphic = checkGO.GetComponent<Image>();

        return toggle;
    }

    /// <summary>Hàng có nhãn bên trái (40% rộng) và một toggle bật/tắt ở cạnh phải.</summary>
    static Toggle CreateLabeledToggle(Transform rowParent, string label)
    {
        var labelGO = CreateText(rowParent, "Label", label, 32, TextAnchor.MiddleLeft);
        var labelRect = labelGO.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(0.4f, 1f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        Toggle toggle = CreateToggle(rowParent, out RectTransform toggleRect);
        toggleRect.anchorMin = toggleRect.anchorMax = new Vector2(1f, 0.5f);
        toggleRect.pivot = new Vector2(1f, 0.5f);
        toggleRect.sizeDelta = new Vector2(70, 70);
        toggleRect.anchoredPosition = Vector2.zero;

        return toggle;
    }

    /// <summary>Một tuỳ chọn radio (toggle + nhãn) trong cùng ToggleGroup, ví dụ chọn ngôn ngữ.
    /// anchor01 là vị trí góc trên-trái của toggle theo tỉ lệ 0..1 trong hàng cha.</summary>
    static Toggle CreateRadioOption(Transform rowParent, string label, ToggleGroup group, Vector2 anchor01)
    {
        Toggle toggle = CreateToggle(rowParent, out RectTransform toggleRect);
        toggleRect.anchorMin = toggleRect.anchorMax = anchor01;
        toggleRect.pivot = new Vector2(0f, 0.5f);
        toggleRect.sizeDelta = new Vector2(44, 44);
        toggleRect.anchoredPosition = Vector2.zero;
        toggle.group = group;

        var labelGO = CreateText(rowParent, "Label_" + label, label, 28, TextAnchor.MiddleLeft);
        var labelRect = labelGO.GetComponent<RectTransform>();
        labelRect.anchorMin = labelRect.anchorMax = anchor01;
        labelRect.pivot = new Vector2(0f, 0.5f);
        labelRect.sizeDelta = new Vector2(200, 44);
        labelRect.anchoredPosition = new Vector2(55, 0);

        return toggle;
    }
}
