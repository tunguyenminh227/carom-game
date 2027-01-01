using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;
using static RankedUiBuilder;

/// <summary>
/// Dựng danh sách bài học theo chương (task 72) thành prefab Resources/LessonList, theo
/// docs/menu-ui/prototype/bo-so. <see cref="LessonSelectPanel"/> trong scene Menu tạo nó lúc mở.
/// Menu Carom/Bài học/Dựng danh sách bài, hoặc -executeMethod LessonSelectBuilder.BuildList.
///
/// <see cref="MenuSceneBuilder"/> gọi <see cref="Attach"/> mỗi lần dựng lại scene Menu.
/// </summary>
public static class LessonSelectBuilder
{
    const string PrefabPath = "Assets/App/Resources/LessonList.prefab";
    const string PanelName = "LessonSelectPanel";
    const string DetailName = "LessonsDetail";
    const float TopRow = 160f;

    static readonly Color RoomDim = new Color(0.03f, 0.016f, 0.02f, 0.8f);

    /// <summary>Thêm chỗ mở danh sách và dòng phụ trên nút Bài học, rồi nối vào MenuController.</summary>
    public static LessonSelectPanel Attach(Transform canvas, GameObject menuSafeArea, MenuController controller, RectTransform lessonsButton)
    {
        var go = new GameObject(PanelName, typeof(RectTransform), typeof(LessonSelectPanel));
        go.transform.SetParent(canvas, false);
        var panel = go.GetComponent<LessonSelectPanel>();
        WireArray(panel, "hideWhileOpen", new Object[] { menuSafeArea });
        TextMeshProUGUI detail = lessonsButton != null ? CreateLessonsDetail(lessonsButton) : null;

        var so = new SerializedObject(controller);
        so.FindProperty("lessonSelectPanel").objectReferenceValue = panel;
        so.FindProperty("lessonsDetail").objectReferenceValue = detail;
        so.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    [MenuItem("Carom/Bài học/Dựng danh sách bài")]
    public static void BuildList()
    {
        GameObject root = CreateCanvas("LessonList");
        root.GetComponent<Canvas>().sortingOrder = 5; // trên Canvas của Menu
        var view = root.AddComponent<LessonListView>();
        Full(root.transform, "Dim", typeof(Image)).GetComponent<Image>().color = RoomDim; // chặn chạm xuyên xuống Menu
        Transform safe = Full(root.transform, "SafeArea", typeof(SafeArea)).transform;

        GameObject back = CreateIconCircle(safe, "BackButton", "Icons/T_UI_Icon_Back.png", out Button backButton);
        At(back, 0, 0, IconCircleSize, IconCircleSize);
        UnityEventTools.AddPersistentListener(backButton.onClick, view.OnBackClicked);
        Line(safe, "Title", "Bài học", 160, 0, 620, 62, Face.Title, Color.white, gold: true);
        TextMeshProUGUI progress = Line(safe, "Progress", "0/3 done", 162, 80, 620, 34, Face.Bold, BronzeBright);

        RectTransform track = CreateSegmentedControl(safe, "Chapters", out Toggle[] toggles, ("Basic", "Basic"), ("Intermediate", "Intermediate"), ("Advanced", "Advanced"));
        track.anchorMin = track.anchorMax = track.pivot = Vector2.one;
        track.sizeDelta = new Vector2(1170, 112);
        track.anchoredPosition = new Vector2(0, -8);

        GameObject area = Full(safe, "Cards");
        ((RectTransform)area.transform).offsetMax = new Vector2(0, -TopRow - 20);
        LessonCardButton card = CreateCard(area.transform);

        Wire(view, ("progressText", progress), ("cardArea", area.transform), ("cardTemplate", card));
        WireArray(view, "chapterToggles", toggles);
        SavePrefab(root, PrefabPath);
        AssetDatabase.SaveAssets();
        Debug.Log("Đã dựng " + PrefabPath);
    }

    static LessonCardButton CreateCard(Transform parent)
    {
        Sprite wood = LoadSprite("Plates/T_UI_Plate_WoodCard.png");
        GameObject go = CreateSlicedImage(parent, "Card", wood);
        At(go, 0, 0, 700, 390);
        Button button = MakePressable(go, 0f);
        // Khoá thì thẻ đã mờ sẵn theo CanvasGroup, không tối thêm.
        ColorBlock colors = button.colors;
        colors.disabledColor = Color.white;
        button.colors = colors;
        var group = go.AddComponent<CanvasGroup>();
        var card = go.AddComponent<LessonCardButton>();

        GameObject coin = CreateCoinBadge(go.transform, "Coin", LoadSprite("Coins/T_UI_Coin_Gold.png"), LoadSprite("Icons/T_UI_Icon_Play.png"), DarkOnGold, 120);
        var coinRect = (RectTransform)coin.transform;
        coinRect.anchorMin = coinRect.anchorMax = coinRect.pivot = Vector2.one;
        coinRect.anchoredPosition = new Vector2(-46, -40);

        TextMeshProUGUI number = Text(go.transform, "Number", 30, Face.Bold, BronzeBright, 1f, -48, 40, 180);
        TextMeshProUGUI name = Text(go.transform, "Name", 54, Face.Title, IvoryText, 0.5f, 40, 130, 180);
        name.textWrappingMode = TextWrappingModes.Normal;
        FitText(name, 54, 38);
        name.alignment = TextAlignmentOptions.Left;
        TextMeshProUGUI steps = Text(go.transform, "Steps", 32, Face.Body, BronzeBright, 0f, 98, 44, 50);
        TextMeshProUGUI status = Text(go.transform, "Status", 34, Face.Bold, GoldFill, 0f, 50, 46, 50);

        Wire(card, ("plate", go.GetComponent<Image>()), ("plateSprite", wood), ("nextPlateSprite", LoadSprite("Plates/T_UI_Plate_WoodCardSelected.png")),
            ("coin", coin.GetComponent<Image>()), ("coinIcon", coin.transform.Find("Icon").GetComponent<Image>()),
            ("goldCoin", LoadSprite("Coins/T_UI_Coin_Gold.png")), ("wineCoin", LoadSprite("Coins/T_UI_Coin_Wine.png")),
            ("doneIcon", LoadSprite("Icons/T_UI_Icon_Check.png")), ("playIcon", LoadSprite("Icons/T_UI_Icon_Play.png")), ("lockIcon", LoadSprite("Icons/T_UI_Icon_Lock.png")),
            ("numberText", number), ("nameText", name), ("numberFont", BodyFontBold), ("stepsText", steps), ("statusText", status), ("group", group));
        UnityEventTools.AddPersistentListener(button.onClick, card.OnClicked);
        return card;
    }

    /// <summary>Một dòng chữ rộng theo thẻ, neo theo chiều dọc ở <paramref name="anchor"/> (1 trên, 0 dưới).</summary>
    static TextMeshProUGUI Text(Transform card, string name, float size, Face face, Color color, float anchor, float y, float height, float right)
    {
        TextMeshProUGUI label = Line(card, name, "", 0, 0, 100, size, face, color);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0f, anchor);
        rect.anchorMax = new Vector2(1f, anchor);
        rect.pivot = new Vector2(0f, anchor);
        rect.offsetMin = new Vector2(50, 0);
        rect.offsetMax = new Vector2(-right, 0);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
        rect.anchoredPosition = new Vector2(50, y);
        return Shrink(label, 26);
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
}
