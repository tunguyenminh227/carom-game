using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng danh sách bài học (task 26) trong scene Menu: nút Quay lại, tiêu đề, dòng "n/3 bài xong",
/// 3 thẻ bài, và dòng phụ "n/3 bài xong" trên nút "Bài học" của Menu chính. Kiểu nhìn theo màn
/// Chọn thế (<see cref="PuzzleSelectBuilder"/>): thấy phòng bida 3D qua lớp tối, thẻ gỗ, chữ vàng.
///
/// <see cref="MenuSceneBuilder"/> gọi <see cref="Attach"/> mỗi lần dựng lại scene Menu. Muốn thêm
/// vào scene Menu đang có mà không dựng lại từ đầu: menu Carom/Thêm danh sách bài học vào Menu,
/// hoặc -executeMethod LessonSelectBuilder.AddToMenuScene.
/// </summary>
public static class LessonSelectBuilder
{
    const string MenuScenePath = "Assets/App/Scenes/Menu.unity";
    const string PanelName = "LessonSelectPanel";
    const string DetailName = "LessonsDetail";

    const float CardWidth = 560f, CardHeight = 620f, CardGap = 40f;
    /// <summary>Tâm dọc hàng trên cùng, tính từ mép trên SafeArea, như màn Chọn thế.</summary>
    const float TopRowCenterY = -80f;

    static readonly Color RoomDim = new Color(0f, 0f, 0f, 0.55f);

    /// <summary>Dựng danh sách, dòng phụ trên nút Bài học, rồi nối vào MenuController.</summary>
    public static LessonSelectPanel Attach(Transform canvas, GameObject menuSafeArea, MenuController controller, RectTransform lessonsButton)
    {
        LessonSelectPanel panel = Build(canvas, menuSafeArea);
        TextMeshProUGUI detail = lessonsButton != null ? CreateLessonsDetail(lessonsButton) : null;

        var so = new SerializedObject(controller);
        so.FindProperty("lessonSelectPanel").objectReferenceValue = panel;
        so.FindProperty("lessonsDetail").objectReferenceValue = detail;
        so.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    [MenuItem("Carom/Thêm danh sách bài học vào Menu (task 26)")]
    static void AddToMenuSceneMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AddToMenuScene();
    }

    /// <summary>Sửa tại chỗ scene Menu: bỏ danh sách cũ (nếu có), dựng lại và lưu.</summary>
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

        Transform old = canvas.transform.Find(PanelName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var lessonsButton = safeArea.transform.Find("LessonsButton") as RectTransform;
        Transform oldDetail = lessonsButton != null ? lessonsButton.Find(DetailName) : null;
        if (oldDetail != null) Object.DestroyImmediate(oldDetail.gameObject);

        Attach(canvas.transform, safeArea, controller, lessonsButton);
        SaveUiScene(scene, MenuScenePath);
        Debug.Log("Đã thêm danh sách bài học vào " + MenuScenePath);
    }

    static LessonSelectPanel Build(Transform canvasParent, params GameObject[] hideWhileOpen)
    {
        var rootGO = new GameObject(PanelName, typeof(RectTransform), typeof(LessonSelectPanel));
        rootGO.transform.SetParent(canvasParent, false);
        StretchFull(rootGO.GetComponent<RectTransform>());
        var panelScript = rootGO.GetComponent<LessonSelectPanel>();

        var panelGO = new GameObject("Panel", typeof(Image));
        panelGO.transform.SetParent(rootGO.transform, false);
        StretchFull(panelGO.GetComponent<RectTransform>());
        panelGO.GetComponent<Image>().color = RoomDim;

        var safeAreaGO = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaGO.transform.SetParent(panelGO.transform, false);
        var safeAreaRect = safeAreaGO.GetComponent<RectTransform>();
        StretchFull(safeAreaRect);
        safeAreaGO.AddComponent<SafeArea>();

        GameObject backGO = CreateIconCircle(safeAreaRect, "BackButton", "Icons/T_UI_Icon_Back.png", out Button back);
        PlaceTopLeft(backGO.GetComponent<RectTransform>(), 10f, TopRowCenterY, IconCircleSize, IconCircleSize, 0.5f);

        TextMeshProUGUI title = CreateTMPText(safeAreaRect, "Title", "Bài học", TitleFont, 52, Color.white, TextAlignmentOptions.TopLeft);
        ApplyGoldGradient(title);
        PlaceTopLeft(title.rectTransform, 300f, TopRowCenterY + 52f, 980, 60, 1f);

        TextMeshProUGUI progress = CreateTMPText(safeAreaRect, "Progress", "0/3 done", BodyFontBold, 28, BronzeText, TextAlignmentOptions.TopLeft);
        PlaceTopLeft(progress.rectTransform, 300f, TopRowCenterY - 10f, 980, 40, 1f);

        var row = new GameObject("Cards", typeof(RectTransform));
        row.transform.SetParent(safeAreaRect, false);
        var rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = rowRect.anchorMax = rowRect.pivot = new Vector2(0.5f, 0.5f);
        rowRect.sizeDelta = new Vector2(3 * CardWidth + 2 * CardGap, CardHeight);
        rowRect.anchoredPosition = new Vector2(0f, -60f);

        var cards = new LessonCardButton[LessonProgress.Count];
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i] = CreateCard(rowRect, i + 1);
            var rect = (RectTransform)cards[i].transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(CardWidth, CardHeight);
            rect.anchoredPosition = new Vector2((i - (cards.Length - 1) / 2f) * (CardWidth + CardGap), 0f);
        }

        var so = new SerializedObject(panelScript);
        so.FindProperty("panel").objectReferenceValue = panelGO;
        so.FindProperty("progressText").objectReferenceValue = progress;
        SerializedProperty cardsProp = so.FindProperty("cards");
        cardsProp.arraySize = cards.Length;
        for (int i = 0; i < cards.Length; i++) cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
        SerializedProperty hide = so.FindProperty("hideWhileOpen");
        hide.arraySize = hideWhileOpen.Length;
        for (int i = 0; i < hideWhileOpen.Length; i++) hide.GetArrayElementAtIndex(i).objectReferenceValue = hideWhileOpen[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(back.onClick, panelScript.Close);

        // Ẩn sẵn lúc lưu scene, vì Awake() ẩn nó chỉ chạy khi Play.
        panelGO.SetActive(false);
        return panelScript;
    }

    static LessonCardButton CreateCard(Transform parent, int lessonIndex)
    {
        Sprite plateSprite = LoadSprite("Plates/T_UI_Plate_WoodCard.png");
        GameObject cardGO = CreateSlicedImage(parent, "LessonCard_" + lessonIndex, plateSprite);
        var plate = cardGO.GetComponent<Image>();
        MakePressable(cardGO, 0f);
        var group = cardGO.AddComponent<CanvasGroup>();
        var card = cardGO.AddComponent<LessonCardButton>();

        GameObject coinGO = CreateCoinBadge(cardGO.transform, "Coin", LoadSprite("Coins/T_UI_Coin_Gold.png"),
            LoadSprite("Icons/T_UI_Icon_Play.png"), DarkOnGold, 150);
        PlaceInCard(coinGO.GetComponent<RectTransform>(), -40f, 150f, 150f);

        TextMeshProUGUI number = CreateTMPText(cardGO.transform, "Number", "LESSON " + lessonIndex, BodyFontBold, 26, BronzeText);
        PlaceInCard(number.rectTransform, -215f, CardWidth - 60f, 40f);

        TextMeshProUGUI name = CreateTMPText(cardGO.transform, "Name", "Lesson", TitleFont, 50, IvoryText);
        name.enableAutoSizing = true;
        name.fontSizeMin = 32;
        name.fontSizeMax = 50;
        PlaceInCard(name.rectTransform, -262f, CardWidth - 60f, 70f);

        TextMeshProUGUI steps = CreateTMPText(cardGO.transform, "Steps", "", BodyFont, 30, BronzeBright);
        PlaceInCard(steps.rectTransform, -350f, CardWidth - 60f, 50f);

        TextMeshProUGUI status = CreateTMPText(cardGO.transform, "Status", "Start", BodyFontBold, 30, GoldFill);
        var statusRect = status.rectTransform;
        statusRect.anchorMin = new Vector2(0f, 0f);
        statusRect.anchorMax = new Vector2(1f, 0f);
        statusRect.pivot = new Vector2(0.5f, 0f);
        statusRect.sizeDelta = new Vector2(-60f, 50f);
        statusRect.anchoredPosition = new Vector2(0f, 50f);

        // Bài mở mà chưa xong: nút Bắt đầu thay cho dòng chữ. Bấm chỗ khác trên thẻ vẫn vào bài.
        Button start = CreateActionButton(cardGO.transform, "StartButton", ButtonKind.Primary, "Bắt đầu", 44, out RectTransform startRect);
        startRect.anchorMin = startRect.anchorMax = startRect.pivot = new Vector2(0.5f, 0f);
        startRect.sizeDelta = new Vector2(380f, 116f);
        startRect.anchoredPosition = new Vector2(0f, 52f);
        UnityEventTools.AddPersistentListener(start.onClick, card.OnClicked);

        var so = new SerializedObject(card);
        so.FindProperty("startButton").objectReferenceValue = start.gameObject;
        so.FindProperty("lessonIndex").intValue = lessonIndex;
        so.FindProperty("plate").objectReferenceValue = plate;
        so.FindProperty("plateSprite").objectReferenceValue = plateSprite;
        so.FindProperty("nextPlateSprite").objectReferenceValue = LoadSprite("Plates/T_UI_Plate_WoodCardSelected.png");
        so.FindProperty("coin").objectReferenceValue = coinGO.GetComponent<Image>();
        so.FindProperty("coinIcon").objectReferenceValue = coinGO.transform.Find("Icon").GetComponent<Image>();
        so.FindProperty("goldCoin").objectReferenceValue = LoadSprite("Coins/T_UI_Coin_Gold.png");
        so.FindProperty("wineCoin").objectReferenceValue = LoadSprite("Coins/T_UI_Coin_Wine.png");
        so.FindProperty("doneIcon").objectReferenceValue = LoadSprite("Icons/T_UI_Icon_Check.png");
        so.FindProperty("playIcon").objectReferenceValue = LoadSprite("Icons/T_UI_Icon_Play.png");
        so.FindProperty("lockIcon").objectReferenceValue = LoadSprite("Icons/T_UI_Icon_Lock.png");
        so.FindProperty("numberText").objectReferenceValue = number;
        so.FindProperty("nameText").objectReferenceValue = name;
        so.FindProperty("stepsText").objectReferenceValue = steps;
        so.FindProperty("statusText").objectReferenceValue = status;
        so.FindProperty("group").objectReferenceValue = group;
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(cardGO.GetComponent<Button>().onClick, card.OnClicked);
        return card;
    }

    /// <summary>Dòng phụ "n/3 bài xong" bên phải nút Bài học (docs/menu-ui.md mục 1, #3).</summary>
    static TextMeshProUGUI CreateLessonsDetail(RectTransform lessonsButton)
    {
        TextMeshProUGUI detail = CreateTMPText(lessonsButton, DetailName, "0/3 done", BodyFontBold, 30, BronzeBright, TextAlignmentOptions.MidlineRight);
        RectTransform rect = detail.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(400f, PlateFaceOffsetY);
        rect.offsetMax = new Vector2(-70f, PlateFaceOffsetY);
        detail.raycastTarget = false;
        return detail;
    }

    /// <summary>Đặt theo mép trên giữa thẻ: <paramref name="top"/> là khoảng từ mép trên (âm là đi xuống).</summary>
    static void PlaceInCard(RectTransform rect, float top, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(0f, top);
    }

    /// <summary>Neo góc trên trái SafeArea; <paramref name="pivotY"/> 0.5 là đặt theo tâm dọc, 1 theo mép trên.</summary>
    static void PlaceTopLeft(RectTransform rect, float x, float y, float w, float h, float pivotY)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, pivotY);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
    }
}
