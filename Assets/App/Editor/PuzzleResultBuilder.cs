using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Màn giải thế (task 21): thẻ kết quả ở dải dưới và cột nút sau cú đánh, theo docs/menu-ui.md
/// mục 5b và prototype TranSauCu. <see cref="ShotHudBuilder"/> gọi <see cref="Create"/> mỗi lần
/// dựng lại giao diện trong trận.
///
/// Menu Carom/Dựng màn giải thế chạy lần lượt: PuzzleLoader + PuzzleSession, lớp phủ Tạm dừng,
/// giao diện trong trận (hai cái sau trỏ tới PuzzleSession). Chạy lại nhiều lần an toàn.
/// </summary>
public static class PuzzleResultBuilder
{
    /// <summary>Bằng các đồng xu Tạm dừng, Âm thanh ở góc trái.</summary>
        // Cột nút: rộng 420, cách mép phải SafeArea 20 (x = 1840 ở khung 2400), căn giữa theo chiều dọc. Hai nút cùng cỡ.
    const float ButtonWidth = 420f, ButtonHeight = 160f, ButtonGap = 24f, ButtonRight = 20f;

    const float CardIconLeft = 58f, CardIconSize = 88f, CardTextLeft = CardIconLeft + CardIconSize + 24f;

    [MenuItem("Carom/Dựng màn giải thế (task 21)")]
    static void BuildPuzzleScreen()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildAll();
    }

    /// <summary>Cho chạy không mở cửa sổ: Unity -batchmode -executeMethod PuzzleResultBuilder.BuildAll</summary>
    public static void BuildAll()
    {
        // Tạm dừng phải dựng TRƯỚC giao diện trong trận: dựng lại Tạm dừng thì xoá PauseOverlay cũ,
        // nút bánh răng dựng trước đó sẽ trỏ vào object đã xoá và bấm không được.
        PuzzleSelectBuilder.BuildPuzzleLoader();
        PauseOverlayBuilder.BuildPauseOverlay();
        ShotHudBuilder.Build();
        Debug.Log("Đã dựng màn giải thế (task 21).");
    }

    internal static void Create(RectTransform safeArea, PuzzleSession session, ShotPlayer shotPlayer)
    {
        var root = new GameObject("PuzzleResult", typeof(RectTransform));
        root.transform.SetParent(safeArea, false);
        StretchFull(root.GetComponent<RectTransform>());
        var panel = root.AddComponent<PuzzleResultPanel>();

        // Thẻ ở hàng trên cùng, cạnh tên thế, kéo tới sát khung xem hai bi (người dùng chọn thay cho
        // dải dưới bàn trong docs/menu-ui.md 5b). Không nhận chạm, để không chặn ngắm.
        GameObject card = CreateSlicedImage(root.transform, "Card", LoadSprite("Plates/T_UI_Plate_Wood.png"));
        var cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0f, 1f);
        cardRect.anchorMax = Vector2.one;
        cardRect.pivot = new Vector2(0.5f, 1f);
        cardRect.offsetMin = new Vector2(ShotHudBuilder.TopCardLeft, -ShotHudBuilder.TopCardHeight);
        cardRect.offsetMax = new Vector2(-ShotHudBuilder.TopCardRightReserve, 0f);
        GameObject iconGO = CreateCoinBadge(card.transform, "Icon", LoadSprite("Coins/T_UI_Coin_Wine.png"),
            LoadSprite("Icons/T_UI_Icon_Puzzles.png"), CreamOnWine, CardIconSize);
        var iconRect = iconGO.GetComponent<RectTransform>();
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 0.5f);
        // Viền khắc trái của tấm rộng ~63 px (spriteBorder), đặt đồng xu lọt vào trong viền.
        iconRect.anchoredPosition = new Vector2(CardIconLeft, PlateFaceOffsetY);

        TextMeshProUGUI title = CreateDynamicText(card.transform, "Title", TitleFont, 36, TextAlignmentOptions.BottomLeft);
        title.enableAutoSizing = true;
        title.fontSizeMin = 26;
        title.fontSizeMax = 36;
        SetTextRect(title.rectTransform, new Vector2(0f, 0.5f), Vector2.one, new Vector2(CardTextLeft, 0), new Vector2(-56, -14));

        TextMeshProUGUI detail = CreateDynamicText(card.transform, "Detail", BodyFont, 26, TextAlignmentOptions.TopLeft);
        detail.enableAutoSizing = true;
        detail.fontSizeMin = 20;
        detail.fontSizeMax = 26;
        SetTextRect(detail.rectTransform, Vector2.zero, new Vector2(1f, 0.5f), new Vector2(CardTextLeft, 12), new Vector2(-56, -4));

        foreach (Graphic graphic in card.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;

        // Nút sau cú đánh (docs/menu-ui.md 5b): Gợi ý chỉ có icon ở góc trên phải (chỗ khung xem hai
        // bi lúc ngắm), Về danh sách và nút chính ở cột phải. Không có nút Xem lại.
        var actions = new GameObject("Actions", typeof(RectTransform));
        actions.transform.SetParent(root.transform, false);
        StretchFull(actions.GetComponent<RectTransform>());

        GameObject hintGO = CreateIconCircle(actions.transform, "HintButton", "Icons/T_UI_Icon_Hint.png", out Button hint);
        var hintRect = hintGO.GetComponent<RectTransform>();
        hintRect.anchorMin = hintRect.anchorMax = hintRect.pivot = Vector2.one;
        hintRect.anchoredPosition = Vector2.zero;
        // Cột phải căn giữa theo chiều dọc màn hình: Về danh sách ở trên, nút chính ở dưới; chỉ còn một nút thì
        // VerticalLayoutGroup tự đưa nó về giữa.
        RectTransform column = CreateButtonGroup(actions.transform, "Buttons", true, ButtonGap);
        column.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = false;
        column.anchorMin = column.anchorMax = column.pivot = new Vector2(1f, 0.5f);
        column.sizeDelta = new Vector2(ButtonWidth, 2f * ButtonHeight + ButtonGap);
        column.anchoredPosition = new Vector2(-ButtonRight, 0f);

        Button list = CreateMenuRowButton(column, "ListButton", ButtonKind.Secondary, "Icons/T_UI_Icon_Puzzles.png", 90, "", 40, out RectTransform listRect);
        TextMeshProUGUI listLabel = listRect.Find("Title").GetComponent<TextMeshProUGUI>();

        Button main = CreateActionButton(column, "MainButton", ButtonKind.Primary, "", 52, out RectTransform mainRect);
        TextMeshProUGUI mainTitle = mainRect.Find("Title").GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI mainDetail = CreateDynamicText(mainRect, "Detail", BodyFontBold, 28, TextAlignmentOptions.Center);
        mainDetail.color = InkOnGold;
        mainDetail.raycastTarget = false;
        SetTextRect(mainDetail.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(30, 26), new Vector2(-30, 64));
        foreach (Button button in new[] { list, main }) button.gameObject.AddComponent<LayoutElement>().preferredHeight = ButtonHeight;

        var so = new SerializedObject(panel);
        void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
        Set("session", session);
        Set("shotPlayer", shotPlayer);
        Set("card", card);
        Set("cardPlate", card.GetComponent<Image>());
        Set("cardIcon", iconGO.transform.Find("Icon").GetComponent<Image>());
        Set("cardTitle", title);
        Set("cardDetail", detail);
        Set("woodPlate", LoadSprite("Plates/T_UI_Plate_Wood.png"));
        Set("winePlate", LoadSprite("Plates/T_UI_Plate_Wine.png"));
        Set("briefIcon", LoadSprite("Icons/T_UI_Icon_Puzzles.png"));
        Set("missIcon", LoadSprite("Icons/T_UI_Icon_Close.png"));
        Set("solvedIcon", LoadSprite("Icons/T_UI_Icon_Check.png"));
        Set("hintIcon", LoadSprite("Icons/T_UI_Icon_Hint.png"));
        Set("actions", actions);
        Set("hintButton", hint);
        Set("mainButton", main);
        Set("mainTitle", mainTitle);
        Set("mainDetail", mainDetail);
        Set("listButton", list);
        Set("listLabel", listLabel);
        so.ApplyModifiedPropertiesWithoutUndo();

        // Ẩn sẵn lúc lưu scene; PuzzleResultPanel bật lên khi có thế.
        card.SetActive(false);
        actions.SetActive(false);
    }

    /// <summary>Chữ do PuzzleResultPanel điền lúc chạy theo ngôn ngữ, không gắn bản dịch cố định.</summary>
    static TextMeshProUGUI CreateDynamicText(Transform parent, string name, TMP_FontAsset font, float size, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = CreateTMPText(parent, name, "", font, size, CreamOnWine, alignment);
        RemoveTranslation(text.gameObject);
        return text;
    }

    static void RemoveTranslation(GameObject go)
    {
        if (go.TryGetComponent(out LocalizedText localized)) Object.DestroyImmediate(localized);
    }

    static void SetTextRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
