using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Hàm dựng UI dùng chung cho các Editor script dựng scene/lớp phủ theo docs/menu-ui.md
/// (tham chiếu 2400 x 1080, Canvas Scaler Scale With Screen Size, Expand). Dùng bởi
/// MenuSceneBuilder (scene Menu, Loading) và PauseOverlayBuilder (lớp phủ Tạm dừng trong
/// CaromTable) để không lặp lại code dựng nút, thanh kéo, toggle, lớp phủ Cài đặt...
/// </summary>
public static class EditorUiKit
{
    public const float RefWidth = 2400f, RefHeight = 1080f;

    public static readonly Color ButtonColor = new Color(0.55f, 0.42f, 0.20f, 1f);
    public static readonly Color BackgroundColor = new Color(0.08f, 0.09f, 0.08f, 1f);

    // Bảng màu và sprite thật (task 48), xem docs/menu-ui-style.md mục "Bảng màu và chữ".
    public const string ArtRoot = "Assets/App/Art/UI";

    public static readonly Color RoomBackground = new Color32(0x1C, 0x1B, 0x20, 0xFF);
    /// <summary>Lớp tối mỏng của màn Cài đặt: vẫn thấy scene, chữ vẫn dễ đọc.</summary>
    public static readonly Color SettingsDim = new Color(0f, 0f, 0f, 0.35f);
    public static readonly Color IvoryText = new Color32(0xEC, 0xE6, 0xDA, 0xFF);
    public static readonly Color BronzeText = new Color32(0xB0, 0x8D, 0x57, 0xFF);
    public static readonly Color BronzeBright = new Color32(0xD9, 0xB9, 0x8A, 0xFF);
    public static readonly Color GoldFill = new Color32(0xF0, 0xCF, 0x86, 0xFF);
    /// <summary>Màu tô icon đặt trên đồng xu đỏ rượu.</summary>
    public static readonly Color CreamOnWine = new Color32(0xF3, 0xD7, 0x9E, 0xFF);
    /// <summary>Màu tô icon đặt trên đồng xu vàng.</summary>
    public static readonly Color DarkOnGold = new Color32(0x3A, 0x21, 0x0F, 0xFF);

    /// <summary>Tâm mặt tấm cao hơn tâm sprite chừng này, vì mép dưới sprite có gờ và bóng đổ
    /// (docs/menu-ui-style.md). Icon và chữ trên tấm nhích lên theo để nằm đúng giữa.</summary>
    public const float PlateFaceOffsetY = 6f;

    public static Sprite LoadSprite(string relativePath) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "/" + relativePath);

    public static TMP_FontAsset LoadFont(string fileName) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ArtRoot + "/Fonts/" + fileName);

    public static TMP_ColorGradient LoadGradient(string fileName) => AssetDatabase.LoadAssetAtPath<TMP_ColorGradient>(ArtRoot + "/Fonts/" + fileName);

    public static TMP_FontAsset TitleFont => LoadFont("PlayfairDisplay-Black SDF.asset");
    public static TMP_FontAsset BodyFont => LoadFont("BeVietnamPro-SemiBold SDF.asset");
    public static TMP_FontAsset BodyFontBold => LoadFont("BeVietnamPro-ExtraBold SDF.asset");
    public static TMP_ColorGradient GoldGradient => LoadGradient("TMP_Gold.asset");

    public static TextMeshProUGUI CreateTMPText(Transform parent, string name, string text, TMP_FontAsset font, float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var go = new GameObject(name, typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        UiTranslations.Attach(go, text);
        return tmp;
    }

    /// <summary>Chữ vàng đúc (tiêu đề), theo preset Fonts/TMP_Gold.</summary>
    public static void ApplyGoldGradient(TextMeshProUGUI tmp)
    {
        tmp.colorGradientPreset = GoldGradient;
        tmp.enableVertexGradient = true;
    }

    public static GameObject CreateSlicedImage(Transform parent, string name, Sprite sprite)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        return go;
    }

    /// <summary>Icon tròn kiểu đồng xu, không bấm được (chỉ trang trí một dòng cài đặt).</summary>
    public static GameObject CreateCoinBadge(Transform parent, string name, Sprite coinSprite, Sprite iconSprite, Color iconColor, float size)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        var coinImg = go.GetComponent<Image>();
        coinImg.sprite = coinSprite;

        var iconGO = new GameObject("Icon", typeof(Image));
        iconGO.transform.SetParent(go.transform, false);
        var iconRect = iconGO.GetComponent<RectTransform>();
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        float iconSize = size * 0.55f;
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        var iconImg = iconGO.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.color = iconColor;

        return go;
    }

    /// <summary>Nút tròn kiểu đồng xu, bấm được (đóng, quay lại...).</summary>
    public static GameObject CreateCoinButton(Transform parent, string name, Sprite coinSprite, Sprite iconSprite, Color iconColor, float size, out Button button)
    {
        GameObject go = CreateCoinBadge(parent, name, coinSprite, iconSprite, iconColor, size);
        button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        return go;
    }

    /// <summary>Toggle hình viên thuốc: nền đổi onSprite/offSprite theo trạng thái qua
    /// PillToggleVisual. labelText rỗng thì không có chữ trên viên thuốc (chỉ đổi màu nền).</summary>
    public static Toggle CreatePillToggle(Transform parent, string name, Sprite onSprite, Sprite offSprite,
        string labelText, string onText, string offText, out RectTransform rect)
    {
        var go = new GameObject(name, typeof(Image), typeof(Toggle));
        go.transform.SetParent(parent, false);
        rect = go.GetComponent<RectTransform>();
        rect.pivot = new Vector2(0.5f, 0.5f);

        var bg = go.GetComponent<Image>();
        bg.sprite = offSprite;
        bg.type = Image.Type.Sliced;

        var toggle = go.GetComponent<Toggle>();
        toggle.targetGraphic = bg;
        toggle.transition = Selectable.Transition.None; // PillToggleVisual tự vẽ theo trạng thái

        TextMeshProUGUI labelTmp = null;
        if (!string.IsNullOrEmpty(labelText))
        {
            labelTmp = CreateTMPText(go.transform, "Label", labelText, BodyFontBold, 32, IvoryText);
            StretchFull(labelTmp.GetComponent<RectTransform>());
        }

        var visual = go.AddComponent<PillToggleVisual>();
        var visualSO = new SerializedObject(visual);
        visualSO.FindProperty("background").objectReferenceValue = bg;
        visualSO.FindProperty("onSprite").objectReferenceValue = onSprite;
        visualSO.FindProperty("offSprite").objectReferenceValue = offSprite;
        if (labelTmp != null)
        {
            visualSO.FindProperty("label").objectReferenceValue = labelTmp;
            visualSO.FindProperty("onText").stringValue = onText ?? "";
            visualSO.FindProperty("offText").stringValue = offText ?? "";
        }
        visualSO.FindProperty("onTextColor").colorValue = DarkOnGold;
        visualSO.FindProperty("offTextColor").colorValue = CreamOnWine;
        visualSO.ApplyModifiedProperties();

        return toggle;
    }

    /// <summary>Nút lớn kiểu tấm (Wine/Wood) cho Menu chính: tấm 9-slice, coin badge icon bên
    /// trái, tiêu đề Playfair Display căn trái. Vị trí/kích thước do caller đặt trên rect trả về.</summary>
    public static Button CreateMenuRowButton(Transform parent, string name, Sprite plateSprite,
        Sprite coinSprite, Sprite iconSprite, Color iconColor, float iconSize,
        string title, Color titleColor, bool goldTitle, float titleFontSize, out RectTransform rect)
    {
        GameObject go = CreateSlicedImage(parent, name, plateSprite);
        rect = go.GetComponent<RectTransform>();
        var button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();

        CreateCoinBadge(go.transform, "Icon", coinSprite, iconSprite, iconColor, iconSize);

        // CaplineLeft: canh giữa theo chiều cao chữ hoa. Left thường canh theo cả chỗ chừa cho dấu
        // và đuôi chữ của font, nên chữ bị thấp hơn icon.
        TextMeshProUGUI titleTmp = CreateTMPText(go.transform, "Title", title, TitleFont, titleFontSize, titleColor, TextAlignmentOptions.CaplineLeft);
        if (goldTitle) ApplyGoldGradient(titleTmp);

        LayoutRowButton(rect);
        return button;
    }

    /// <summary>Đồng xu lọt vào trong viền khắc bên trái tấm (viền lấy từ spriteBorder của tấm),
    /// chữ ngay sau đồng xu. Bỏ qua nếu không phải nút tấm có con "Icon" và "Title".</summary>
    public static bool LayoutRowButton(RectTransform button)
    {
        var plate = button.GetComponent<Image>();
        var iconRect = button.Find("Icon") as RectTransform;
        var titleRect = button.Find("Title") as RectTransform;
        if (plate == null || plate.sprite == null || plate.type != Image.Type.Sliced || iconRect == null || titleRect == null) return false;

        float iconLeft = plate.sprite.border.x / plate.pixelsPerUnitMultiplier - RowIconInset;
        float iconSize = iconRect.sizeDelta.x;
        bool menuRow = System.Array.IndexOf(MenuRows, button.name) >= 0;
        if (menuRow) iconLeft = MenuRowIconCenterX - iconSize / 2f;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(iconLeft, PlateFaceOffsetY);

        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = new Vector2(menuRow ? MenuRowTextLeft : iconLeft + iconSize + 28, PlateFaceOffsetY);
        titleRect.offsetMax = new Vector2(-plate.sprite.border.z / plate.pixelsPerUnitMultiplier, PlateFaceOffsetY);
        return true;
    }

    /// <summary>Bốn nút xếp dọc ở Menu chính và ở màn Tạm dừng: icon to nhỏ khác nhau nhưng tâm icon chung một trục, chữ chung một lề.</summary>
    static readonly string[] MenuRows = { "DailyPuzzleButton", "SolvePuzzlesButton", "LessonsButton", "CuesButton",
        "ResumeButton", "ReplayPuzzleButton", "SettingsButton", "BackToMenuButton" };
    public const float MenuRowIconCenterX = 120f, MenuRowTextLeft = 213f;

    /// <summary>Đồng xu ăn vào phần trong của viền chừng này px (viền có mép ngoài trong suốt).</summary>
    const float RowIconInset = 4f;

    /// <summary>
    /// Sửa tại chỗ scene Menu và CaromTable, không phải dựng lại cả scene (bản dựng mới đã có sẵn):
    /// căn đồng xu và chữ của mọi nút tấm theo <see cref="LayoutRowButton"/>, và nền màn Chọn thế
    /// giống Menu chính (<see cref="PuzzleSelectBuilder.ApplyRoomBackground"/>).
    /// </summary>
    [MenuItem("Carom/Cập nhật giao diện (Menu, CaromTable)")]
    static void LayoutRowButtonsInScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        foreach (string path in new[] { "Assets/App/Scenes/Menu.unity", "Assets/App/Scenes/CaromTable.unity" })
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int count = 0;
            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (LayoutRowButton((RectTransform)button.transform))
                {
                    EditorUtility.SetDirty(button.transform);
                    foreach (Transform child in button.transform) EditorUtility.SetDirty(child);
                    count++;
                }
            }
            PuzzleSelectPanel select = Object.FindAnyObjectByType<PuzzleSelectPanel>(FindObjectsInactive.Include);
            GameObject menuSafeArea = GameObject.Find("Canvas/SafeArea");
            if (select != null && menuSafeArea != null)
            {
                PuzzleSelectBuilder.ApplyRoomBackground(select, new[] { menuSafeArea });
                count++;
            }
            if (count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("Căn icon cho " + count + " nút tấm trong " + path);
        }
    }

    /// <summary>Nút tấm đơn giản: sprite 9-slice + chữ giữa tấm, không icon. Dùng cho nút hành
    /// động chính kiểu tấm vàng (Thế kế tiếp, Resume...). Vị trí/kích thước do caller đặt trên
    /// rect trả về.</summary>
    public static Button CreatePlateButton(Transform parent, string name, Sprite plateSprite,
        string title, Color titleColor, float titleFontSize, out RectTransform rect)
    {
        GameObject go = CreateSlicedImage(parent, name, plateSprite);
        rect = go.GetComponent<RectTransform>();
        var button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();

        TextMeshProUGUI titleTmp = CreateTMPText(go.transform, "Title", title, TitleFont, titleFontSize, titleColor, TextAlignmentOptions.Center);
        var titleRect = titleTmp.GetComponent<RectTransform>();
        StretchFull(titleRect);
        titleRect.anchoredPosition = new Vector2(0, PlateFaceOffsetY);

        return button;
    }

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
        // Expand: màn 20:9 trở lên vẫn theo chiều cao như Match = 1; màn hẹp hơn (16:9, tablet)
        // thì theo chiều rộng, nên khung 2400 x 1080 luôn nằm trọn, không bị cắt hai bên.
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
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

    /// <summary>Đặt rect vào đúng (x, y, rộng, cao) của docs/menu-ui.md bằng neo điểm giữa.</summary>
    public static void PlaceAt(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = ToAnchoredPos(x, y, w, h);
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
        UiTranslations.Attach(go, text);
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

    /// <summary>Lớp phủ Cài đặt (task 51), theo prototype docs/menu-ui/prototype/anh/CaiDat.webp:
    /// tiêu đề vàng đúc + phụ đề góc trên-trái, đồng xu Đóng góc trên-phải, tấm đỏ Wine chứa
    /// các dòng (icon đồng xu vàng, slider, viên thuốc). Nền trong suốt để thấy scene phía sau;
    /// hideWhileOpen là UI nằm dưới cần ẩn khi Cài đặt mở để không lộ qua nền.</summary>
    public static GameObject CreateSettingsOverlay(Transform canvasParent, out SettingsOverlay overlay, params GameObject[] hideWhileOpen)
    {
        var rootGO = new GameObject("SettingsOverlay", typeof(RectTransform), typeof(SettingsOverlay));
        rootGO.transform.SetParent(canvasParent, false);
        StretchFull(rootGO.GetComponent<RectTransform>());
        overlay = rootGO.GetComponent<SettingsOverlay>();

        var panelGO = new GameObject("Panel", typeof(Image));
        panelGO.transform.SetParent(rootGO.transform, false);
        StretchFull(panelGO.GetComponent<RectTransform>());
        panelGO.GetComponent<Image>().color = SettingsDim;

        var safeAreaGO = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaGO.transform.SetParent(panelGO.transform, false);
        var safeAreaRect = safeAreaGO.GetComponent<RectTransform>();
        StretchFull(safeAreaRect);
        safeAreaGO.AddComponent<SafeArea>();

        var titleGO = CreateTMPText(safeAreaRect, "Title", "Cài đặt", TitleFont, 64, Color.white, TextAlignmentOptions.TopLeft);
        ApplyGoldGradient(titleGO);
        var titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.sizeDelta = new Vector2(900, 90);
        titleRect.anchoredPosition = new Vector2(120, -30);

        var subtitleGO = CreateTMPText(safeAreaRect, "Subtitle", "ÂM THANH · HIỂN THỊ · ĐIỀU KHIỂN", BodyFontBold, 28, BronzeText, TextAlignmentOptions.TopLeft);
        var subtitleRect = subtitleGO.GetComponent<RectTransform>();
        subtitleRect.anchorMin = subtitleRect.anchorMax = new Vector2(0f, 1f);
        subtitleRect.pivot = new Vector2(0f, 1f);
        subtitleRect.sizeDelta = new Vector2(900, 45);
        subtitleRect.anchoredPosition = new Vector2(120, -130);

        GameObject closeGO = CreateCoinButton(safeAreaRect, "CloseButton", LoadSprite("Coins/T_UI_Coin_Wine.png"),
            LoadSprite("Icons/T_UI_Icon_Close.png"), CreamOnWine, 140, out Button closeBtn);
        var closeRect = closeGO.GetComponent<RectTransform>();
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-120, -30);

        UnityEventTools.AddPersistentListener(closeBtn.onClick, overlay.Close);

        // Tấm đỏ chứa các dòng, nằm ngay dưới phụ đề, rộng hết trừ lề 120px hai bên.
        GameObject boxGO = CreateSlicedImage(safeAreaRect, "Box", LoadSprite("Plates/T_UI_Plate_Wine.png"));
        boxGO.AddComponent<SettingsPanel>();
        var boxRect = boxGO.GetComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0f, 1f);
        boxRect.anchorMax = new Vector2(1f, 1f);
        boxRect.pivot = new Vector2(0.5f, 1f);
        boxRect.offsetMin = new Vector2(120, -780);
        boxRect.offsetMax = new Vector2(-120, -210);

        // Nội dung thật (task 51), theo docs/menu-ui.md mục "3. Cài đặt".
        var row1 = CreateSettingsRow(boxGO.transform, "BallVolumeRow", 30, 140);
        (Slider ballVolumeSlider, TextMeshProUGUI ballVolumeLabel) = CreateVolumeRow(row1.transform, "Icons/T_UI_Icon_Sound.png", "Tiếng bi", 0.8f);

        var row2 = CreateSettingsRow(boxGO.transform, "MusicVolumeRow", 210, 140);
        (Slider musicVolumeSlider, TextMeshProUGUI musicVolumeLabel) = CreateVolumeRow(row2.transform, "Icons/T_UI_Icon_Music.png", "Nhạc nền", 0.4f);

        var row3 = CreateSettingsRow(boxGO.transform, "LanguageRow", 390, 140);
        CreateRowIcon(row3.transform, "Icons/T_UI_Icon_Language.png");
        CreateRowLabel(row3.transform, "Ngôn ngữ");
        var languageGroup = row3.AddComponent<ToggleGroup>();

        Toggle englishToggle = CreatePillToggle(row3.transform, "EnglishPill", LoadSprite("Pills/T_UI_Pill_On.png"), LoadSprite("Pills/T_UI_Pill_Wine.png"),
            "English", "", "", out RectTransform englishRect);
        englishRect.anchorMin = englishRect.anchorMax = new Vector2(1f, 0.5f);
        englishRect.pivot = new Vector2(1f, 0.5f);
        englishRect.sizeDelta = new Vector2(260, 110);
        englishRect.anchoredPosition = Vector2.zero;
        englishToggle.group = languageGroup;
        englishToggle.isOn = true; // ngôn ngữ mặc định

        Toggle vietnameseToggle = CreatePillToggle(row3.transform, "VietnamesePill", LoadSprite("Pills/T_UI_Pill_On.png"), LoadSprite("Pills/T_UI_Pill_Wine.png"),
            "Tiếng Việt", "", "", out RectTransform vietnameseRect);
        vietnameseRect.anchorMin = vietnameseRect.anchorMax = new Vector2(1f, 0.5f);
        vietnameseRect.pivot = new Vector2(1f, 0.5f);
        vietnameseRect.sizeDelta = new Vector2(260, 110);
        vietnameseRect.anchoredPosition = new Vector2(-280, 0);
        vietnameseToggle.group = languageGroup;

        var panelSO = new SerializedObject(boxGO.GetComponent<SettingsPanel>());
        panelSO.FindProperty("ballVolumeSlider").objectReferenceValue = ballVolumeSlider;
        panelSO.FindProperty("ballVolumeLabel").objectReferenceValue = ballVolumeLabel;
        panelSO.FindProperty("musicVolumeSlider").objectReferenceValue = musicVolumeSlider;
        panelSO.FindProperty("musicVolumeLabel").objectReferenceValue = musicVolumeLabel;
        panelSO.FindProperty("vietnameseToggle").objectReferenceValue = vietnameseToggle;
        panelSO.FindProperty("englishToggle").objectReferenceValue = englishToggle;
        panelSO.ApplyModifiedProperties();
        var settingsPanel = boxGO.GetComponent<SettingsPanel>();

        UnityEventTools.AddPersistentListener(ballVolumeSlider.onValueChanged, settingsPanel.OnBallVolumeChanged);
        UnityEventTools.AddPersistentListener(musicVolumeSlider.onValueChanged, settingsPanel.OnMusicVolumeChanged);
        UnityEventTools.AddPersistentListener(vietnameseToggle.onValueChanged, settingsPanel.OnVietnameseSelected);
        UnityEventTools.AddPersistentListener(englishToggle.onValueChanged, settingsPanel.OnEnglishSelected);

        var overlaySO = new SerializedObject(overlay);
        overlaySO.FindProperty("panel").objectReferenceValue = panelGO;
        var hideProp = overlaySO.FindProperty("hideWhileOpen");
        hideProp.arraySize = hideWhileOpen.Length;
        for (int i = 0; i < hideWhileOpen.Length; i++) hideProp.GetArrayElementAtIndex(i).objectReferenceValue = hideWhileOpen[i];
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
        rect.offsetMin = new Vector2(60, -gapFromTop - height);
        rect.offsetMax = new Vector2(-60, -gapFromTop);
        return go;
    }

    /// <summary>Đồng xu vàng + icon ở đầu một dòng cài đặt, neo cạnh trái.</summary>
    static void CreateRowIcon(Transform rowParent, string iconPath)
    {
        GameObject iconGO = CreateCoinBadge(rowParent, "Icon", LoadSprite("Coins/T_UI_Coin_Gold.png"), LoadSprite(iconPath), DarkOnGold, 110);
        var rect = iconGO.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
    }

    /// <summary>Nhãn chữ của một dòng cài đặt, sau đồng xu, chiếm tới khoảng giữa hàng.</summary>
    static TextMeshProUGUI CreateRowLabel(Transform rowParent, string text)
    {
        TextMeshProUGUI label = CreateTMPText(rowParent, "Label", text, BodyFontBold, 32, IvoryText, TextAlignmentOptions.Left);
        var rect = label.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0.45f, 1f);
        rect.offsetMin = new Vector2(150, 0);
        rect.offsetMax = Vector2.zero;
        return label;
    }

    /// <summary>Một dòng icon + nhãn + slider (kéo được) + nhãn %, dùng cho Tiếng bi/Nhạc nền.</summary>
    static (Slider, TextMeshProUGUI) CreateVolumeRow(Transform rowParent, string iconPath, string label, float defaultValue)
    {
        CreateRowIcon(rowParent, iconPath);
        CreateRowLabel(rowParent, label);

        TextMeshProUGUI percentLabel = CreateTMPText(rowParent, "Percent", Mathf.RoundToInt(defaultValue * 100f) + "%", BodyFontBold, 32, GoldFill, TextAlignmentOptions.Right);
        var percentRect = percentLabel.GetComponent<RectTransform>();
        percentRect.anchorMin = new Vector2(1f, 0f);
        percentRect.anchorMax = new Vector2(1f, 1f);
        percentRect.pivot = new Vector2(1f, 0.5f);
        percentRect.sizeDelta = new Vector2(140, 0);
        percentRect.anchoredPosition = Vector2.zero;

        Slider slider = CreateVolumeSlider(rowParent);
        var sliderRect = slider.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.45f, 0.5f);
        sliderRect.anchorMax = new Vector2(1f, 0.5f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.offsetMin = new Vector2(0, -15);
        sliderRect.offsetMax = new Vector2(-160, 15);
        slider.value = defaultValue;

        return (slider, percentLabel);
    }

    const float VolumeBallSize = 64f;

    /// <summary>Slider nền Bar_Track/Bar_Fill (tô vàng), tay cầm là viên bi trắng.</summary>
    static Slider CreateVolumeSlider(Transform parent)
    {
        var go = new GameObject("Slider", typeof(Slider));
        go.transform.SetParent(parent, false);
        var slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.direction = Slider.Direction.LeftToRight;

        GameObject bgGO = CreateSlicedImage(go.transform, "Background", LoadSprite("Pills/T_UI_Bar_Track.png"));
        var bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.5f);
        bgRect.anchorMax = new Vector2(1f, 0.5f);
        bgRect.pivot = new Vector2(0.5f, 0.5f);
        bgRect.sizeDelta = new Vector2(0, 30);
        bgRect.anchoredPosition = Vector2.zero;

        var fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaGO.transform.SetParent(go.transform, false);
        var fillAreaRect = fillAreaGO.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
        fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
        fillAreaRect.sizeDelta = new Vector2(0, 30);
        fillAreaRect.anchoredPosition = Vector2.zero;

        GameObject fillGO = CreateSlicedImage(fillAreaGO.transform, "Fill", LoadSprite("Pills/T_UI_Bar_Fill.png"));
        fillGO.GetComponent<Image>().color = GoldFill;
        var fillRect = fillGO.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        var handleAreaGO = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleAreaGO.transform.SetParent(go.transform, false);
        var handleAreaRect = handleAreaGO.GetComponent<RectTransform>();
        StretchFull(handleAreaRect);

        GameObject handleGO = CreateImage(handleAreaGO.transform, "Handle", Color.white);
        handleGO.GetComponent<Image>().sprite = LoadSprite("Coins/T_UI_Ball_White.png");
        handleGO.GetComponent<Image>().preserveAspect = true;
        var handleRect = handleGO.GetComponent<RectTransform>();
        handleRect.anchorMin = handleRect.anchorMax = new Vector2(0f, 0.5f);
        // Slider tự kéo tay cầm cao bằng thanh (30), nên chiều cao ở đây chỉ là phần cộng thêm.
        handleRect.sizeDelta = new Vector2(VolumeBallSize, VolumeBallSize - 30);

        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleGO.GetComponent<Image>();

        return slider;
    }
}
