using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;
using static RankedUiBuilder;

/// <summary>
/// Dựng prefab Resources/NumberLesson của bài bộ số (task 72): thẻ phép tính, nút, mẫu số ở nút bàn. Theo
/// docs/menu-ui/prototype/bo-so. Không đụng scene nào.
/// Menu Carom/Bài học/Dựng màn bài bộ số, hoặc -executeMethod NumberLessonBuilder.BuildAll (dựng cả danh sách bài).
/// </summary>
public static class NumberLessonBuilder
{
    const string PrefabPath = "Assets/App/Resources/NumberLesson.prefab";
    const float CardHeight = 144f, ChoicesWidth = 480f;
    const int MaxTerms = 5, MaxChoices = 4;

    static readonly Color Cream = new Color32(0xF3, 0xE3, 0xC3, 0xFF), DotRing = new Color32(0xFF, 0xF3, 0xD2, 0xFF), DotFill = new Color32(0x1D, 0x10, 0x09, 0xFF);

    public static void BuildAll()
    {
        LessonSelectBuilder.BuildList();
        Build();
    }

    [MenuItem("Carom/Bài học/Dựng màn bài bộ số")]
    static void Build()
    {
        GameObject root = CreateCanvas("NumberLesson");
        root.GetComponent<Canvas>().sortingOrder = -1; // dưới Canvas của trận, để Tạm dừng phủ lên trên
        var screen = root.AddComponent<CanvasGroup>();
        var view = root.AddComponent<NumberLessonView>();
        var table = root.AddComponent<NumberLessonTable>();

        Transform labels = Full(root.transform, "Labels").transform;
        Image number = Pill(labels, "Number", 48, 1.6f);
        Center(number.transform, "Text", "50", 42);
        Image dot = Pill(labels, "Dot", 44, 1.2f);
        dot.color = DotRing;
        Image dotFill = Pill(dot.transform, "Fill", 37, 1.4f);
        dotFill.color = DotFill;
        TextMeshProUGUI dotText = Center(dot.transform, "Text", "1", 28);
        dotText.color = DotRing;

        Transform safe = Full(root.transform, "SafeArea", typeof(SafeArea)).transform;

        // Thẻ dài từ sau tên bài tới khung xem hai bi, như thẻ đề bài của màn giải thế.
        GameObject card = CreateSlicedImage(safe, "Card", LoadSprite("Plates/T_UI_Plate_Wood.png"));
        var cardRect = (RectTransform)card.transform;
        cardRect.anchorMin = new Vector2(0f, 1f);
        cardRect.anchorMax = cardRect.pivot = Vector2.one;
        cardRect.offsetMin = new Vector2(ShotHudBuilder.TopCardLeft, -CardHeight);
        cardRect.offsetMax = new Vector2(-ShotHudBuilder.TopCardRightReserve, 0);

        GameObject icon = CreateCoinBadge(card.transform, "Icon", LoadSprite("Coins/T_UI_Coin_Gold.png"), LoadSprite("Icons/T_UI_Icon_Check.png"), DarkOnGold, 96);
        At(icon, 26, 21, 96, 96);

        TextMeshProUGUI say = Line(card.transform, "Say", "", 0, 0, 100, 34, Face.Body, Cream, TextAlignmentOptions.Center);
        Row(say.rectTransform, 12, 48);
        Shrink(say, 26);
        TextMeshProUGUI detail = Line(card.transform, "Detail", "", 0, 0, 100, 32, Face.Body, BronzeBright, TextAlignmentOptions.Center);
        Row(detail.rectTransform, 72, 50);
        Shrink(detail, 26);

        GameObject terms = Node(card.transform, "Terms", typeof(HorizontalLayoutGroup));
        Row((RectTransform)terms.transform, 62, 66);
        Layout(terms, 10, TextAnchor.MiddleCenter);
        var so = new SerializedObject(view);
        SerializedProperty list = so.FindProperty("terms");
        list.arraySize = MaxTerms;
        for (int i = 0; i < MaxTerms; i++)
        {
            GameObject term = Node(terms.transform, "Term" + (i + 1), typeof(HorizontalLayoutGroup));
            Layout(term, 10, TextAnchor.MiddleCenter);
            TextMeshProUGUI op = Item(term.transform, "Op", "–", 42, Face.Bold);
            // Khung quanh tên và số của số hạng đang nói tới.
            GameObject box = Node(term.transform, "Box", typeof(HorizontalLayoutGroup));
            Layout(box, 12, TextAnchor.MiddleCenter).padding = new RectOffset(16, 16, 2, 4);
            Image frame = CreateSlicedImage(box.transform, "Frame", LoadSprite("Ranked/T_UI_RoundRect.png")).GetComponent<Image>();
            frame.pixelsPerUnitMultiplier = 2f;
            frame.raycastTarget = false;
            frame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            StretchFull(frame.rectTransform);
            // Lõi tối bên trong, để khung chỉ còn đường viền.
            Image inner = CreateSlicedImage(frame.transform, "Fill", LoadSprite("Ranked/T_UI_RoundRect.png")).GetComponent<Image>();
            inner.pixelsPerUnitMultiplier = 2f;
            inner.raycastTarget = false;
            inner.color = DotFill;
            StretchFull(inner.rectTransform);
            inner.rectTransform.offsetMin = Vector2.one * 4f;
            inner.rectTransform.offsetMax = Vector2.one * -4f;
            TextMeshProUGUI label = Item(box.transform, "Label", "", 32, Face.Body);
            TextMeshProUGUI value = Item(box.transform, "Value", "", 48, Face.Bold);

            SerializedProperty p = list.GetArrayElementAtIndex(i);
            p.FindPropertyRelative("root").objectReferenceValue = term;
            p.FindPropertyRelative("op").objectReferenceValue = op;
            p.FindPropertyRelative("label").objectReferenceValue = label;
            p.FindPropertyRelative("value").objectReferenceValue = value;
            p.FindPropertyRelative("frame").objectReferenceValue = frame;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject choiceRow = Node(card.transform, "Choices");
        var rowRect = (RectTransform)choiceRow.transform;
        rowRect.anchorMin = rowRect.anchorMax = rowRect.pivot = Vector2.one;
        rowRect.sizeDelta = new Vector2(ChoicesWidth, 114);
        rowRect.anchoredPosition = new Vector2(-20, -13);
        var choices = new Button[MaxChoices];
        for (int i = 0; i < MaxChoices; i++)
        {
            choices[i] = CreateActionButton(choiceRow.transform, "Choice" + (i + 1), ButtonKind.Secondary, "0", 46, out RectTransform rect);
            choices[i].GetComponentInChildren<TextMeshProUGUI>().font = BodyFontBold; // số của font tiêu đề là kiểu cổ, cao thấp khác nhau
            At(rect.gameObject, i * 122, 0, 114, 114);
        }

        Button next = SideButton(safe, "NextButton", ButtonKind.Primary, 168, 136, 46, out TextMeshProUGUI nextLabel);
        Button alt = SideButton(safe, "AltButton", ButtonKind.Secondary, 320, 112, 38, out TextMeshProUGUI altLabel);

        Wire(table, ("labels", labels), ("numberTemplate", number), ("dotTemplate", dot),
            ("lineMaterial", AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat")));
        Wire(view, ("table", table), ("screen", screen), ("card", cardRect), ("cardPlate", card.GetComponent<Image>()),
            ("woodPlate", LoadSprite("Plates/T_UI_Plate_Wood.png")), ("winePlate", LoadSprite("Plates/T_UI_Plate_WineSmall.png")),
            ("cardIcon", icon), ("cardIconImage", icon.transform.Find("Icon").GetComponent<Image>()),
            ("doneIcon", LoadSprite("Icons/T_UI_Icon_Check.png")), ("missIcon", LoadSprite("Icons/T_UI_Icon_Restart.png")),
            ("say", say), ("detail", detail), ("termRow", terms), ("choiceRow", choiceRow),
            ("nextButton", next), ("altButton", alt), ("nextLabel", nextLabel), ("altLabel", altLabel));
        WireArray(view, "choices", choices);
        SavePrefab(root, PrefabPath);
        AssetDatabase.SaveAssets();
        Debug.Log("Đã dựng " + PrefabPath);
    }

    static Image Pill(Transform parent, string name, float size, float corner)
    {
        Image image = CreateSlicedImage(parent, name, LoadSprite("Ranked/T_UI_RoundRect.png")).GetComponent<Image>();
        image.pixelsPerUnitMultiplier = corner;
        image.raycastTarget = false; // chạm lên số vẫn là ngắm
        image.rectTransform.sizeDelta = new Vector2(size, size);
        return image;
    }

    static TextMeshProUGUI Center(Transform parent, string name, string text, float size)
    {
        TextMeshProUGUI label = CreateTMPText(parent, name, text, BodyFontBold, size, Color.white);
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        StretchFull(label.rectTransform);
        return label;
    }

    static TextMeshProUGUI Item(Transform parent, string name, string text, float size, Face face)
    {
        TextMeshProUGUI label = Line(parent, name, text, 0, 0, 10, size, face, Cream, TextAlignmentOptions.Center);
        return label;
    }

    static HorizontalLayoutGroup Layout(GameObject go, float spacing, TextAnchor alignment)
    {
        var layout = go.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = alignment;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        return layout;
    }

    /// <summary>Dòng rộng theo thẻ, cách mép trên thẻ <paramref name="top"/>.</summary>
    static void Row(RectTransform rect, float top, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(18, -top - height);
        rect.offsetMax = new Vector2(-18, -top);
    }

    /// <summary>Nút ở mép phải, dưới hàng trên cùng.</summary>
    static Button SideButton(Transform safe, string name, ButtonKind kind, float top, float height, float size, out TextMeshProUGUI label)
    {
        Button button = CreateActionButton(safe, name, kind, "Tiếp", size, out RectTransform rect);
        label = rect.Find("Title").GetComponent<TextMeshProUGUI>();
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(264, height);
        FitText(label, size, 28); // hẹp để không chạm bàn ở máy 16:9
        rect.anchoredPosition = new Vector2(80, -top); // sát mép phải như cột nút lúc ngắm
        return button;
    }
}
