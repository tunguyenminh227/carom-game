using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng nút "Cây cơ" ở Menu chính và màn Cây cơ (task 61) trong scene Menu, theo prototype màn 8
/// (docs/menu-ui/prototype/anh/CueEn.webp, nguồn CueEn.dc.html). Toạ độ prototype 960 × 432 nhân
/// 2,5 ra khung 2400 × 1080: tấm xem trước đỏ rượu ở trên, hàng thẻ gỗ ở dưới. Nhiều hơn
/// 6 cây thì không vừa bề ngang nên hàng thẻ cuộn ngang.
///
/// <see cref="MenuSceneBuilder"/> gọi <see cref="Attach"/> mỗi lần dựng lại scene Menu. Muốn thêm vào
/// scene Menu đang có mà không dựng lại từ đầu: menu Carom/Cây cơ/Thêm màn Cây cơ vào Menu, hoặc
/// -executeMethod CueSelectBuilder.AddToMenuScene. Prefab và ảnh từng cây do <see cref="CueSkinBuilder"/> tạo.
/// </summary>
public static class CueSelectBuilder
{
    const string MenuScenePath = "Assets/App/Scenes/Menu.unity";
    const string PanelName = "CueSelectPanel";
    const string ButtonName = "CuesButton";
    const string DetailName = "CuesDetail";

    /// <summary>Nút Cây cơ ở Menu chính: dưới nút Bài học, chừa chỗ nút Cài đặt góc phải dưới
    /// (docs/menu-ui.md mục 1, #5).</summary>
    const float ButtonX = 1480f, ButtonY = 840f, ButtonW = 630f, ButtonH = 170f;

    /// <summary>Tâm dọc hàng trên cùng, tính từ mép trên SafeArea, như màn Chọn thế và Bài học.</summary>
    const float TopRowCenterY = -80f;
    static readonly Color PaleGold = new Color32(0xFF, 0xE3, 0xA3, 0xFF);
    /// <summary>Tấm xem trước: prototype top 74, cao 138 (× 2,5), trừ lề trên SafeArea 24.</summary>
    const float PreviewTop = -161f, PreviewHeight = 345f;
    /// <summary>Thẻ: prototype 136 × 186, cách 9,6, top 222 (× 2,5).</summary>
    const float CardWidth = 340f, CardHeight = 465f, CardGap = 24f, GridTop = -531f;

    static readonly Color RoomDim = new Color(0f, 0f, 0f, 0.55f);
    static readonly Color DescriptionColor = new Color32(0xEC, 0xD6, 0xB0, 0xFF);
    static readonly Color CardNameColor = new Color32(0xF3, 0xE3, 0xC3, 0xFF);

    /// <summary>Dựng nút Cây cơ ở Menu chính và màn Cây cơ, rồi nối vào MenuController.</summary>
    public static CueSelectPanel Attach(Transform canvas, GameObject menuSafeArea, MenuController controller)
    {
        Button button = CreateMenuButton((RectTransform)menuSafeArea.transform, out TextMeshProUGUI detail);
        CueSelectPanel panel = Build(canvas, menuSafeArea);

        var so = new SerializedObject(controller);
        so.FindProperty("cueSelectPanel").objectReferenceValue = panel;
        so.FindProperty("cuesDetail").objectReferenceValue = detail;
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(button.onClick, controller.OnCuesClicked);
        return panel;
    }

    /// <summary>Viên số mảnh cơ ở góc trên bên phải màn Cây cơ. <see cref="CueSelectPanel"/> tạo nó lúc chạy.</summary>
    [MenuItem("Carom/Cây cơ/Dựng lại prefab số mảnh cơ")]
    public static void BuildShardCounter()
    {
        GameObject pill = CreateSlicedImage(null, "ShardCounter", LoadSprite("Pills/T_UI_Pill_Wine.png"));
        pill.GetComponent<Image>().raycastTarget = false;
        var rect = pill.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, TopRowCenterY);
        rect.sizeDelta = new Vector2(230f, 96f);

        // Viên dài ra theo số.
        var layout = pill.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(28, 42, 0, 0);
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        pill.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        var icon = new GameObject("Icon", typeof(Image), typeof(LayoutElement));
        icon.transform.SetParent(pill.transform, false);
        icon.GetComponent<Image>().sprite = LoadSprite("Icons/T_UI_Icon_CueShard.png");
        icon.GetComponent<Image>().raycastTarget = false;
        var iconSize = icon.GetComponent<LayoutElement>();
        iconSize.preferredWidth = iconSize.preferredHeight = 76f;

        TextMeshProUGUI count = CreateTMPText(pill.transform, "Count", "80", BodyFontBold, 42, PaleGold, TextAlignmentOptions.Midline);
        count.textWrappingMode = TextWrappingModes.NoWrap;
        count.raycastTarget = false;

        PrefabUtility.SaveAsPrefabAsset(pill, "Assets/App/Resources/Cues/ShardCounter.prefab");
        Object.DestroyImmediate(pill);
    }

    [MenuItem("Carom/Cây cơ/Thêm màn Cây cơ vào Menu (task 61)")]
    static void AddToMenuSceneMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AddToMenuScene();
    }

    /// <summary>Sửa tại chỗ scene Menu: bỏ nút và màn Cây cơ cũ (nếu có), dựng lại và lưu.</summary>
    public static void AddToMenuScene()
    {
        var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        GameObject canvas = GameObject.Find("Canvas");
        GameObject safeArea = GameObject.Find("Canvas/SafeArea");
        var controller = Object.FindAnyObjectByType<MenuController>();
        if (canvas == null || safeArea == null || controller == null)
        {
            Debug.LogError("Scene Menu thiếu Canvas, Canvas/SafeArea hoặc MenuController. Chạy Carom/Dựng scene Menu trước.");
            return;
        }

        Transform oldPanel = canvas.transform.Find(PanelName);
        if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);
        Transform oldButton = safeArea.transform.Find(ButtonName);
        if (oldButton != null) Object.DestroyImmediate(oldButton.gameObject);

        Attach(canvas.transform, safeArea, controller);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Đã thêm màn Cây cơ vào " + MenuScenePath);
    }

    static Button CreateMenuButton(RectTransform safeArea, out TextMeshProUGUI detail)
    {
        Button button = CreateMenuRowButton(safeArea, ButtonName, LoadSprite("Plates/T_UI_Plate_Wood.png"),
            LoadSprite("Coins/T_UI_Coin_White.png"), LoadSprite("Icons/T_UI_Icon_Cues.png"), DarkOnGold, 90,
            "Cây cơ", IvoryText, false, 38, out RectTransform rect);
        PlaceAt(rect, ButtonX, ButtonY, ButtonW, ButtonH);
        // Đứng ngay sau nút Bài học để thứ tự Tab/vẽ theo thứ tự trên màn hình.
        Transform lessons = safeArea.Find("LessonsButton");
        if (lessons != null) rect.SetSiblingIndex(lessons.GetSiblingIndex() + 1);

        // Tên cây đang dùng, bên phải nút như dòng "n/3 bài xong" của nút Bài học. MenuController ghi lúc chạy.
        detail = CreateTMPText(rect, DetailName, CueCatalog.Find(CueCatalog.DefaultId).NameEn, BodyFontBold, 30, BronzeBright, TextAlignmentOptions.MidlineRight);
        RectTransform detailRect = detail.rectTransform;
        detailRect.anchorMin = Vector2.zero;
        detailRect.anchorMax = Vector2.one;
        detailRect.offsetMin = new Vector2(MenuRowTextLeft + 145f, PlateFaceOffsetY);
        detailRect.offsetMax = new Vector2(-60f, PlateFaceOffsetY);
        detail.textWrappingMode = TextWrappingModes.NoWrap;
        detail.enableAutoSizing = true;
        detail.fontSizeMin = 20;
        detail.fontSizeMax = 30;
        detail.raycastTarget = false;
        return button;
    }

    static CueSelectPanel Build(Transform canvasParent, params GameObject[] hideWhileOpen)
    {
        var rootGO = new GameObject(PanelName, typeof(RectTransform), typeof(CueSelectPanel));
        rootGO.transform.SetParent(canvasParent, false);
        StretchFull(rootGO.GetComponent<RectTransform>());
        var panelScript = rootGO.GetComponent<CueSelectPanel>();

        var panelGO = new GameObject("Panel", typeof(Image));
        panelGO.transform.SetParent(rootGO.transform, false);
        StretchFull(panelGO.GetComponent<RectTransform>());
        panelGO.GetComponent<Image>().color = RoomDim;

        var safeAreaGO = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaGO.transform.SetParent(panelGO.transform, false);
        var safeArea = safeAreaGO.GetComponent<RectTransform>();
        StretchFull(safeArea);
        safeAreaGO.AddComponent<SafeArea>();

        // Hàng trên: Quay lại, tiêu đề. Prototype còn số coin ở góc phải: game chưa có coin nên bỏ.
        GameObject backGO = CreateCoinButton(safeArea, "BackButton", LoadSprite("Coins/T_UI_Coin_Wine.png"),
            LoadSprite("Icons/T_UI_Icon_Back.png"), CreamOnWine, 140, out Button back);
        PlaceTopLeft(backGO.GetComponent<RectTransform>(), 10f, TopRowCenterY, 140, 140, 0.5f);

        TextMeshProUGUI title = CreateTMPText(safeArea, "Title", "Cây cơ", TitleFont, 64, Color.white, TextAlignmentOptions.CaplineLeft);
        ApplyGoldGradient(title);
        PlaceTopLeft(title.rectTransform, 200f, TopRowCenterY, 980, 80, 0.5f);

        // Tấm xem trước.
        GameObject previewGO = CreateSlicedImage(safeArea, "Preview", LoadSprite("Plates/T_UI_Plate_Wine.png"));
        previewGO.GetComponent<Image>().raycastTarget = false;
        var preview = previewGO.GetComponent<RectTransform>();
        preview.anchorMin = new Vector2(0f, 1f);
        preview.anchorMax = new Vector2(1f, 1f);
        preview.pivot = new Vector2(0.5f, 1f);
        preview.offsetMin = new Vector2(0f, PreviewTop - PreviewHeight);
        preview.offsetMax = new Vector2(0f, PreviewTop);

        // Tên + viên độ hiếm trên một hàng, viên đứng ngay sau tên.
        var headerGO = new GameObject("Header", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        headerGO.transform.SetParent(preview, false);
        var header = headerGO.GetComponent<RectTransform>();
        PlaceTopLeft(header, 60f, -38f, 1500, 80, 1f);
        var headerLayout = headerGO.GetComponent<HorizontalLayoutGroup>();
        headerLayout.childAlignment = TextAnchor.MiddleLeft;
        headerLayout.spacing = 30f;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = false;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;

        TextMeshProUGUI cueName = CreateTMPText(header, "Name", "Walnut Classic", TitleFont, 64, Color.white, TextAlignmentOptions.MidlineLeft);
        ApplyGoldGradient(cueName);
        cueName.rectTransform.sizeDelta = new Vector2(0f, 80f);
        cueName.textWrappingMode = TextWrappingModes.NoWrap;

        var pillGO = new GameObject("Rarity", typeof(Image), typeof(HorizontalLayoutGroup));
        pillGO.transform.SetParent(header, false);
        var pill = pillGO.GetComponent<Image>();
        pill.sprite = LoadSprite("Pills/T_UI_Bar_Fill.png");
        pill.type = Image.Type.Sliced;
        pill.raycastTarget = false;
        ((RectTransform)pillGO.transform).sizeDelta = new Vector2(0f, 54f);
        var pillLayout = pillGO.GetComponent<HorizontalLayoutGroup>();
        pillLayout.padding = new RectOffset(24, 24, 0, 0);
        pillLayout.childAlignment = TextAnchor.MiddleCenter;
        pillLayout.childControlWidth = true;
        pillLayout.childControlHeight = true;
        pillLayout.childForceExpandWidth = false;
        pillLayout.childForceExpandHeight = true;
        TextMeshProUGUI rarity = CreateTMPText(pillGO.transform, "Label", "COMMON", BodyFontBold, 26, IvoryText);
        rarity.characterSpacing = 14;
        rarity.textWrappingMode = TextWrappingModes.NoWrap;
        rarity.raycastTarget = false;

        TextMeshProUGUI description = CreateTMPText(preview, "Description", "", BodyFont, 32, DescriptionColor, TextAlignmentOptions.TopLeft);
        PlaceTopLeft(description.rectTransform, 60f, -128f, 1500, 50, 1f);

        // Cây cơ nằm ngang, đầu cơ bên phải, model 3D tự xoay (CuePreview3D). Prototype: trái 22, rộng 720
        // (× 2,5). Ảnh vẽ đúng tỉ lệ thật (dài gấp 48 lần đường kính) nên giãn dọc cho cây dày như prototype.
        var cueImageGO = new GameObject("CueImage", typeof(RawImage), typeof(CuePreview3D));
        cueImageGO.transform.SetParent(preview, false);
        var cueImage = cueImageGO.GetComponent<RawImage>();
        cueImage.raycastTarget = false;
        var cueImageRect = cueImage.rectTransform;
        cueImageRect.anchorMin = new Vector2(0f, 1f);
        cueImageRect.anchorMax = new Vector2(1f, 1f);
        cueImageRect.pivot = new Vector2(0.5f, 1f);
        cueImageRect.offsetMin = new Vector2(55f, -330f);
        cueImageRect.offsetMax = new Vector2(-300f, -180f);

        // Nút Dùng góc trên phải tấm.
        var equipGO = new GameObject("EquipButton", typeof(Image), typeof(Button));
        equipGO.transform.SetParent(preview, false);
        var equipPlate = equipGO.GetComponent<Image>();
        equipPlate.sprite = LoadSprite("Pills/T_UI_Pill_Off.png");
        equipPlate.type = Image.Type.Sliced;
        var equipButton = equipGO.GetComponent<Button>();
        equipButton.targetGraphic = equipPlate;
        var equipRect = (RectTransform)equipGO.transform;
        equipRect.anchorMin = equipRect.anchorMax = equipRect.pivot = new Vector2(1f, 1f);
        equipRect.sizeDelta = new Vector2(420f, 125f);
        equipRect.anchoredPosition = new Vector2(-55f, -40f);

        TextMeshProUGUI equipText = CreateTMPText(equipRect, "Label", "Equipped", BodyFontBold, 40, IvoryText);
        StretchFull(equipText.rectTransform);
        equipText.textWrappingMode = TextWrappingModes.NoWrap;
        equipText.raycastTarget = false;
        var equipIconGO = new GameObject("Icon", typeof(Image));
        equipIconGO.transform.SetParent(equipRect, false);
        var equipIcon = equipIconGO.GetComponent<Image>();
        equipIcon.raycastTarget = false;
        var equipIconRect = equipIcon.rectTransform;
        equipIconRect.anchorMin = equipIconRect.anchorMax = new Vector2(0.5f, 0.5f);
        equipIconRect.sizeDelta = new Vector2(44f, 44f);

        // Hàng thẻ cuộn ngang, rộng hết khung. Ảnh trong suốt để vuốt được cả ở khe giữa hai thẻ.
        var viewportGO = new GameObject("CardRow", typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
        viewportGO.transform.SetParent(safeArea, false);
        var viewport = viewportGO.GetComponent<RectTransform>();
        viewport.anchorMin = new Vector2(0f, 1f);
        viewport.anchorMax = new Vector2(1f, 1f);
        viewport.pivot = new Vector2(0.5f, 1f);
        viewport.offsetMin = new Vector2(0f, GridTop - CardHeight);
        viewport.offsetMax = new Vector2(0f, GridTop);
        viewportGO.GetComponent<Image>().color = Color.clear;

        var gridGO = new GameObject("Cards", typeof(RectTransform));
        gridGO.transform.SetParent(viewport, false);
        var grid = gridGO.GetComponent<RectTransform>();
        int count = CueCatalog.All.Length;
        grid.anchorMin = grid.anchorMax = grid.pivot = new Vector2(0f, 1f);
        grid.sizeDelta = new Vector2(count * CardWidth + (count - 1) * CardGap, CardHeight);
        grid.anchoredPosition = Vector2.zero;

        var cardScroll = viewportGO.GetComponent<ScrollRect>();
        cardScroll.content = grid;
        cardScroll.viewport = viewport;
        cardScroll.horizontal = true;
        cardScroll.vertical = false;
        cardScroll.movementType = ScrollRect.MovementType.Elastic;

        var cards = new CueCardButton[count];
        for (int i = 0; i < count; i++)
        {
            cards[i] = CreateCard(grid, CueCatalog.All[i], panelScript);
            var rect = (RectTransform)cards[i].transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(CardWidth, CardHeight);
            rect.anchoredPosition = new Vector2(i * (CardWidth + CardGap), 0f);
        }

        var so = new SerializedObject(panelScript);
        so.FindProperty("panel").objectReferenceValue = panelGO;
        SerializedProperty cardsProp = so.FindProperty("cards");
        cardsProp.arraySize = cards.Length;
        for (int i = 0; i < cards.Length; i++) cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
        so.FindProperty("cardScroll").objectReferenceValue = cardScroll;
        SerializedProperty hide = so.FindProperty("hideWhileOpen");
        hide.arraySize = hideWhileOpen.Length;
        for (int i = 0; i < hideWhileOpen.Length; i++) hide.GetArrayElementAtIndex(i).objectReferenceValue = hideWhileOpen[i];
        so.FindProperty("nameText").objectReferenceValue = cueName;
        so.FindProperty("descriptionText").objectReferenceValue = description;
        so.FindProperty("rarityPill").objectReferenceValue = pill;
        so.FindProperty("rarityText").objectReferenceValue = rarity;
        so.FindProperty("preview3D").objectReferenceValue = cueImageGO.GetComponent<CuePreview3D>();
        so.FindProperty("equipButton").objectReferenceValue = equipButton;
        so.FindProperty("equipPlate").objectReferenceValue = equipPlate;
        so.FindProperty("equipText").objectReferenceValue = equipText;
        so.FindProperty("equipIcon").objectReferenceValue = equipIcon;
        so.FindProperty("goldPlate").objectReferenceValue = LoadSprite("Pills/T_UI_Pill_On.png");
        so.FindProperty("dimPlate").objectReferenceValue = LoadSprite("Pills/T_UI_Pill_Off.png");
        so.FindProperty("checkIcon").objectReferenceValue = LoadSprite("Icons/T_UI_Icon_Check.png");
        so.FindProperty("lockIcon").objectReferenceValue = LoadSprite("Icons/T_UI_Icon_Lock.png");
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(back.onClick, panelScript.Close);
        UnityEventTools.AddPersistentListener(equipButton.onClick, panelScript.OnEquipClicked);

        // Ẩn sẵn lúc lưu scene, vì Awake() ẩn nó chỉ chạy khi Play.
        panelGO.SetActive(false);
        return panelScript;
    }

    static CueCardButton CreateCard(Transform parent, CueCatalog.Cue cue, CueSelectPanel panelScript)
    {
        Sprite plateSprite = LoadSprite("Plates/T_UI_Plate_WoodCard.png");
        GameObject cardGO = CreateSlicedImage(parent, "CueCard_" + cue.Asset, plateSprite);
        var plate = cardGO.GetComponent<Image>();
        cardGO.AddComponent<Button>().targetGraphic = plate;
        var card = cardGO.AddComponent<CueCardButton>();

        // Ảnh cây đứng dọc, đầu cơ ở trên: cùng ảnh ngang của tấm xem trước, xoay 90°.
        // Prototype: cây dài 110, giữa thẻ, đáy ở y = 128 (× 2,5).
        var cueImageGO = new GameObject("CueImage", typeof(Image));
        cueImageGO.transform.SetParent(cardGO.transform, false);
        var cueImage = cueImageGO.GetComponent<Image>();
        cueImage.sprite = CueCatalog.LoadPreview(cue);
        cueImage.preserveAspect = false; // giãn ngang cho cây dày như prototype
        cueImage.raycastTarget = false;
        var cueRect = cueImage.rectTransform;
        cueRect.anchorMin = cueRect.anchorMax = new Vector2(0.5f, 1f);
        cueRect.pivot = new Vector2(0.5f, 0.5f);
        const float cueLength = 290f;
        cueRect.sizeDelta = new Vector2(cueLength, 48f);
        cueRect.anchoredPosition = new Vector2(0f, -(30f + cueLength / 2f));
        cueRect.localEulerAngles = new Vector3(0f, 0f, 90f);

        TextMeshProUGUI name = CreateTMPText(cardGO.transform, "Name", cue.NameEn, BodyFontBold, 31, CardNameColor);
        name.enableAutoSizing = true;
        name.fontSizeMin = 24;
        name.fontSizeMax = 31;
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.raycastTarget = false;
        PlaceInCard(name.rectTransform, -335f, CardWidth - 40f, 50f);

        TextMeshProUGUI status = CreateTMPText(cardGO.transform, "Status", "", BodyFontBold, 29, BronzeBright);
        status.textWrappingMode = TextWrappingModes.NoWrap;
        status.raycastTarget = false;
        PlaceInCard(status.rectTransform, -388f, CardWidth - 40f, 46f);

        var statusIconGO = new GameObject("StatusIcon", typeof(Image));
        statusIconGO.transform.SetParent(cardGO.transform, false);
        var statusIcon = statusIconGO.GetComponent<Image>();
        statusIcon.raycastTarget = false;
        PlaceInCard(statusIcon.rectTransform, -388f - 7f, 32f, 32f);
        statusIconGO.SetActive(false);

        // Dấu ✓ góc trên phải: đồng xu vàng nhỏ.
        GameObject badge = CreateCoinBadge(cardGO.transform, "EquippedBadge", LoadSprite("Coins/T_UI_Coin_Gold.png"),
            LoadSprite("Icons/T_UI_Icon_Check.png"), DarkOnGold, 62);
        var badgeRect = (RectTransform)badge.transform;
        badgeRect.anchorMin = badgeRect.anchorMax = badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.anchoredPosition = new Vector2(-44f, -48f); // trong khung, không đè viền góc thẻ
        badge.GetComponent<Image>().raycastTarget = false;
        badge.SetActive(false);

        var so = new SerializedObject(card);
        so.FindProperty("cueId").stringValue = cue.Id;
        so.FindProperty("panel").objectReferenceValue = panelScript;
        so.FindProperty("plate").objectReferenceValue = plate;
        so.FindProperty("plateSprite").objectReferenceValue = plateSprite;
        so.FindProperty("selectedPlateSprite").objectReferenceValue = LoadSprite("Plates/T_UI_Plate_WoodCardSelected.png");
        so.FindProperty("cueImage").objectReferenceValue = cueImage;
        so.FindProperty("nameText").objectReferenceValue = name;
        so.FindProperty("statusText").objectReferenceValue = status;
        so.FindProperty("statusIcon").objectReferenceValue = statusIcon;
        so.FindProperty("lockIcon").objectReferenceValue = LoadSprite("Icons/T_UI_Icon_Lock.png");
        so.FindProperty("coinIcon").objectReferenceValue = LoadSprite("Coins/T_UI_Coin_Money.png");
        so.FindProperty("equippedBadge").objectReferenceValue = badge;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(cardGO.GetComponent<Button>().onClick, card.OnClicked);
        return card;
    }

    /// <summary>Đặt theo mép trên giữa thẻ: <paramref name="top"/> là toạ độ tâm tính từ mép trên (âm là đi xuống).</summary>
    static void PlaceInCard(RectTransform rect, float top, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(0f, top);
    }

    /// <summary>Neo góc trên trái; <paramref name="pivotY"/> 0.5 là đặt theo tâm dọc, 1 theo mép trên.</summary>
    static void PlaceTopLeft(RectTransform rect, float x, float y, float w, float h, float pivotY)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, pivotY);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
    }
}
