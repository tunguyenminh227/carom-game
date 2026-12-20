using System.Collections.Generic;
using System.IO;
using Carom.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng màn Chọn thế (task 50) theo docs/menu-ui.md mục "2. Chọn thế": nút Quay lại, 3 nút
/// lọc, lưới thẻ thế bi (đọc từ Assets/Puzzles/*.json lúc dựng, vẽ chấm vị trí 3 bi làm hình
/// nhỏ), nút "Thế kế tiếp". Màu, tấm gỗ, icon theo prototype task 48
/// (docs/menu-ui-style.md, docs/menu-ui/prototype/anh/ChonTheEn.webp). <see cref="Build"/>
/// được gọi từ MenuSceneBuilder, vì scene Menu được dựng lại từ đầu mỗi lần chạy
/// "Carom/Dựng scene Menu" — không tách thành menu item riêng để tránh bị ghi đè mất.
///
/// Phần PuzzleLoader bên scene CaromTable (đặt bi đúng thế đã chọn) chạy riêng từ menu
/// Carom/Dựng PuzzleLoader (CaromTable), vì scene đó không bị dựng lại từ đầu.
/// </summary>
public static class PuzzleSelectBuilder
{
    const string PuzzlesFolder = "Assets/Puzzles";
    const string TableScenePath = "Assets/App/Scenes/CaromTable.unity";

    const float CardWidth = 330f, CardHeight = 370f, CardGap = 30f;
    /// <summary>Số cột lưới khi dựng scene; lúc chạy tính lại theo bề rộng màn hình.</summary>
    const int EditorColumns = 6;

    /// <summary>Dựng panel Chọn thế bên trong canvasParent (Canvas của scene Menu). Gọi từ
    /// MenuSceneBuilder.BuildMenuScene ngay sau khi dựng SettingsOverlay.</summary>
    public static PuzzleSelectPanel Build(Transform canvasParent, params GameObject[] hideWhileOpen)
    {
        string[] files = SortedPuzzleFiles();

        var rootGO = new GameObject("PuzzleSelectPanel", typeof(RectTransform), typeof(PuzzleSelectPanel));
        rootGO.transform.SetParent(canvasParent, false);
        StretchFull(rootGO.GetComponent<RectTransform>()); // thiếu thì nền Panel có kích thước 0, lộ menu phía sau
        var panelScript = rootGO.GetComponent<PuzzleSelectPanel>();

        var panelGO = new GameObject("Panel", typeof(Image));
        panelGO.transform.SetParent(rootGO.transform, false);
        StretchFull(panelGO.GetComponent<RectTransform>());

        var safeAreaGO = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaGO.transform.SetParent(panelGO.transform, false);
        var safeAreaRect = safeAreaGO.GetComponent<RectTransform>();
        StretchFull(safeAreaRect);
        safeAreaGO.AddComponent<SafeArea>();

        GameObject backGO = CreateCoinButton(safeAreaRect, "BackButton", LoadSprite("Coins/T_UI_Coin_Wine.png"),
            LoadSprite("Icons/T_UI_Icon_Back.png"), CreamOnWine, 140, out Button back);
        // Vị trí hàng trên cùng (Quay lại, tiêu đề, tiến độ, ba nút lọc), lưới và Thế kế tiếp đặt ở LayoutPanel.

        var titleGO = CreateTMPText(safeAreaRect, "Title", "Chọn thế", TitleFont, 52, Color.white, TextAlignmentOptions.TopLeft);
        ApplyGoldGradient(titleGO);
        var titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.sizeDelta = new Vector2(980, 60);

        var progressGO = CreateTMPText(safeAreaRect, "Progress", "0/0 solved", BodyFontBold, 28, BronzeText, TextAlignmentOptions.TopLeft);
        var progressRect = progressGO.GetComponent<RectTransform>();
        progressRect.anchorMin = progressRect.anchorMax = new Vector2(0f, 1f);
        progressRect.pivot = new Vector2(0f, 1f);
        progressRect.sizeDelta = new Vector2(980, 40);

        var filterGroup = safeAreaGO.AddComponent<ToggleGroup>();

        Toggle filterAll = CreatePillToggle(safeAreaRect, "FilterAllToggle", LoadSprite("Pills/T_UI_Pill_On.png"),
            LoadSprite("Pills/T_UI_Pill_Off.png"), "Tất cả", "", "", out RectTransform filterAllRect);
        filterAll.group = filterGroup;
        filterAll.isOn = true;

        Toggle filterUnsolved = CreatePillToggle(safeAreaRect, "FilterUnsolvedToggle", LoadSprite("Pills/T_UI_Pill_On.png"),
            LoadSprite("Pills/T_UI_Pill_Off.png"), "Chưa giải", "", "", out RectTransform filterUnsolvedRect);
        filterUnsolved.group = filterGroup;

        Toggle filterSolved = CreatePillToggle(safeAreaRect, "FilterSolvedToggle", LoadSprite("Pills/T_UI_Pill_On.png"),
            LoadSprite("Pills/T_UI_Pill_Off.png"), "Đã giải", "", "", out RectTransform filterSolvedRect);
        filterSolved.group = filterGroup;

        List<PuzzleCardButton> cards = BuildGrid(safeAreaRect, files);

        Button nextPuzzle = CreatePlateButton(safeAreaRect, "NextPuzzleButton", LoadSprite("Plates/T_UI_Plate_Gold.png"),
            "Thế kế tiếp", DarkOnGold, 36, out RectTransform nextPuzzleRect);

        var panelSO = new SerializedObject(panelScript);
        panelSO.FindProperty("panel").objectReferenceValue = panelGO;
        panelSO.FindProperty("progressText").objectReferenceValue = progressGO;
        var cardsProp = panelSO.FindProperty("cards");
        cardsProp.arraySize = cards.Count;
        for (int i = 0; i < cards.Count; i++) cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
        panelSO.ApplyModifiedProperties();
        ApplyRoomBackground(panelScript, hideWhileOpen);

        UnityEventTools.AddPersistentListener(back.onClick, panelScript.Close);
        UnityEventTools.AddPersistentListener(filterAll.onValueChanged, panelScript.OnFilterAllChanged);
        UnityEventTools.AddPersistentListener(filterUnsolved.onValueChanged, panelScript.OnFilterUnsolvedChanged);
        UnityEventTools.AddPersistentListener(filterSolved.onValueChanged, panelScript.OnFilterSolvedChanged);
        UnityEventTools.AddPersistentListener(nextPuzzle.onClick, panelScript.OnNextPuzzleClicked);

        // Ẩn sẵn lúc lưu scene, vì Awake() ẩn nó chỉ chạy khi Play, không chạy ở Edit mode.
        panelGO.SetActive(false);

        return panelScript;
    }

    /// <summary>Tâm dọc hàng trên cùng, tính từ mép trên SafeArea (âm là đi xuống).</summary>
    const float TopRowCenterY = -80f;

    /// <summary>
    /// Bố cục màn Chọn thế. Hàng trên cùng: Quay lại, tiêu đề + tiến độ, ba nút lọc cùng neo theo mép
    /// trên SafeArea và cùng tâm dọc, để màn tỉ lệ nào cũng thẳng hàng. Lưới thẻ ở giữa, Thế kế tiếp
    /// dưới cùng giữa màn hình. Tìm theo tên nên dùng được cho scene đã dựng.
    /// </summary>
    static void LayoutPanel(Transform safeArea)
    {
        void Place(string name, float anchorX, float edgeX, float w, float h)
        {
            if (safeArea.Find(name) is RectTransform rect) PlaceTopRow(rect, anchorX, edgeX, w, h);
        }
        void PlaceText(string name, float top, float h)
        {
            if (!(safeArea.Find(name) is RectTransform rect)) return;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(980, h);
            rect.anchoredPosition = new Vector2(300, TopRowCenterY + top);
        }

        Place("BackButton", 0f, 10f, 140, 140);
        PlaceText("Title", 52f, 60);
        PlaceText("Progress", -10f, 40);
        Place("FilterAllToggle", 1f, -(20 + 2 * 330), 300, 140);
        Place("FilterUnsolvedToggle", 1f, -(20 + 330), 300, 140);
        Place("FilterSolvedToggle", 1f, -20, 300, 140);

        // Lưới thẻ nằm giữa hàng trên và nút Thế kế tiếp, cuộn dọc; thu nhỏ thẻ để thấy trọn hai hàng.
        if (safeArea.Find("PuzzleGrid") is RectTransform grid)
        {
            grid.anchorMin = Vector2.zero;
            grid.anchorMax = Vector2.one;
            grid.pivot = new Vector2(0.5f, 0.5f);
            grid.offsetMin = new Vector2(0f, NextButtonBottom + NextButtonHeight + 20f);
            grid.offsetMax = new Vector2(0f, TopRowCenterY - 70f - 20f);
            if (grid.Find("Content") is RectTransform content) content.localScale = new Vector3(GridScale, GridScale, 1f);
        }

        // Thế kế tiếp: dưới cùng, giữa màn hình.
        if (safeArea.Find("NextPuzzleButton") is RectTransform next)
        {
            next.anchorMin = next.anchorMax = next.pivot = new Vector2(0.5f, 0f);
            next.sizeDelta = new Vector2(400f, NextButtonHeight);
            next.anchoredPosition = new Vector2(0f, NextButtonBottom);
        }
    }

    const float NextButtonBottom = 10f, NextButtonHeight = 130f;
    /// <summary>Hai hàng thẻ cao 770 phải lọt khoảng ~676 còn lại ở màn 20:9 (SafeArea cao 1006).</summary>
    const float GridScale = 0.86f;

    /// <summary>Đặt phần tử hàng trên: neo mép trên, neo ngang trái (0) hoặc phải (1);
    /// <paramref name="edgeX"/> là khoảng từ mép neo tới cạnh gần của phần tử (âm khi neo phải).</summary>
    static void PlaceTopRow(RectTransform rect, float anchorX, float edgeX, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(anchorX, 1f);
        rect.pivot = new Vector2(anchorX, 0.5f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(edgeX, TopRowCenterY);
    }

    /// <summary>Lớp tối phủ lên phòng bida 3D phía sau, đủ để đọc thẻ.</summary>
    static readonly Color RoomDim = new Color(0f, 0f, 0f, 0.55f);

    /// <summary>
    /// Nền giống Menu chính: thấy phòng bida 3D phía sau qua lớp tối <see cref="RoomDim"/>, khung lưới
    /// trong suốt, hàng trên thẳng hàng. Nút Menu chính (<paramref name="hideWhileOpen"/>) ẩn khi panel mở.
    /// </summary>
    internal static void ApplyRoomBackground(PuzzleSelectPanel panelScript, GameObject[] hideWhileOpen)
    {
        var so = new SerializedObject(panelScript);
        var panelGO = so.FindProperty("panel").objectReferenceValue as GameObject;
        if (panelGO != null)
        {
            panelGO.GetComponent<Image>().color = RoomDim;
            Transform grid = panelGO.transform.Find("SafeArea/PuzzleGrid");
            if (grid != null) grid.GetComponent<Image>().color = Color.clear;
            Transform safeArea = panelGO.transform.Find("SafeArea");
            if (safeArea != null)
            {
                LayoutPanel(safeArea);
                foreach (Transform child in safeArea) EditorUtility.SetDirty(child);
            }
        }

        if (panelGO != null && panelGO.transform.Find("SafeArea/PuzzleGrid") is Transform gridTransform)
        {
            so.FindProperty("scroll").objectReferenceValue = gridTransform.GetComponent<ScrollRect>();
            so.FindProperty("cardWidth").floatValue = CardWidth;
            so.FindProperty("cardHeight").floatValue = CardHeight;
            so.FindProperty("cardGap").floatValue = CardGap;
        }

        SerializedProperty hide = so.FindProperty("hideWhileOpen");
        hide.arraySize = hideWhileOpen.Length;
        for (int i = 0; i < hideWhileOpen.Length; i++) hide.GetArrayElementAtIndex(i).objectReferenceValue = hideWhileOpen[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static List<PuzzleCardButton> BuildGrid(Transform safeAreaRect, string[] files)
    {
        var viewportGO = new GameObject("PuzzleGrid", typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
        viewportGO.transform.SetParent(safeAreaRect, false);
        var viewportRect = viewportGO.GetComponent<RectTransform>();
        // Vị trí, cỡ khung lưới và tỉ lệ thẻ đặt ở LayoutPanel.
        viewportGO.GetComponent<Image>().color = Color.clear; // trong suốt, chỉ để nhận vuốt cuộn

        // Cuộn dọc, đọc từ trái sang phải rồi xuống hàng. Số cột ở đây chỉ để scene trông đúng khi mở
        // trong Editor; lúc chạy PuzzleSelectPanel tính lại số cột theo bề rộng màn hình.
        const int columns = EditorColumns;
        int rows = Mathf.Max(1, Mathf.CeilToInt(files.Length / (float)columns));
        float contentWidth = columns * (CardWidth + CardGap) - CardGap;
        float contentHeight = rows * (CardHeight + CardGap) - CardGap;

        var contentGO = new GameObject("Content", typeof(RectTransform));
        contentGO.transform.SetParent(viewportGO.transform, false);
        var contentRect = contentGO.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0.5f, 1f);
        contentRect.anchorMax = new Vector2(0.5f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.sizeDelta = new Vector2(contentWidth, contentHeight);
        contentRect.anchoredPosition = Vector2.zero;

        var scrollRect = viewportGO.GetComponent<ScrollRect>();
        scrollRect.content = contentRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        var cards = new List<PuzzleCardButton>();
        for (int i = 0; i < files.Length; i++)
        {
            // Từ trái sang phải rồi xuống hàng: hàng = i / columns, cột = i % columns.
            int row = i / columns;
            int col = i % columns;
            float localX = col * (CardWidth + CardGap);
            float localY = -(row * (CardHeight + CardGap));

            PuzzleCardButton card = CreateCard(contentRect, i + 1, files[i]);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0f, 1f);
            cardRect.anchorMax = new Vector2(0f, 1f);
            cardRect.pivot = new Vector2(0f, 1f);
            cardRect.sizeDelta = new Vector2(CardWidth, CardHeight);
            cardRect.anchoredPosition = new Vector2(localX, localY);

            cards.Add(card);
        }

        return cards;
    }

    static PuzzleCardButton CreateCard(Transform parent, int displayIndex, string filePath)
    {
        TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(filePath);
        Puzzle puzzle = asset != null ? JsonUtility.FromJson<Puzzle>(asset.text) : null;
        string name = puzzle != null && !string.IsNullOrEmpty(puzzle.nameVi) ? puzzle.nameVi : ("Thế " + displayIndex);
        double difficulty = puzzle != null ? (puzzle.difficultyOverride > 0 ? puzzle.difficultyOverride : puzzle.difficulty) : 0;
        int dots = Mathf.Clamp(Mathf.RoundToInt((float)difficulty / 2f), 1, 5);

        GameObject cardGO = CreateSlicedImage(parent, "PuzzleCard_" + displayIndex, LoadSprite("Plates/T_UI_Plate_WoodCard.png"));
        cardGO.AddComponent<Button>().targetGraphic = cardGO.GetComponent<Image>();
        cardGO.AddComponent<PuzzleCardButton>();
        cardGO.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

        var thumbGO = new GameObject("Thumb", typeof(Image));
        thumbGO.transform.SetParent(cardGO.transform, false);
        thumbGO.GetComponent<Image>().sprite = LoadSprite("Coins/T_UI_Mini_Table.png");
        var thumbRect = thumbGO.GetComponent<RectTransform>();
        thumbRect.anchorMin = thumbRect.anchorMax = new Vector2(0f, 1f);
        thumbRect.pivot = new Vector2(0f, 1f);
        thumbRect.sizeDelta = new Vector2(CardWidth - 40, 124);
        thumbRect.anchoredPosition = new Vector2(20, -24);

        if (puzzle != null) PlaceBallDots(thumbRect, puzzle.layout);

        TextMeshProUGUI nameTmp = CreateTMPText(cardGO.transform, "Name", name, BodyFontBold, 26, IvoryText, TextAlignmentOptions.Center);
        var nameRect = nameTmp.GetComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0f, 1f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.pivot = new Vector2(0.5f, 1f);
        nameRect.sizeDelta = new Vector2(0, 44);
        nameRect.anchoredPosition = new Vector2(0, -158);

        var diffRow = new GameObject("DifficultyRow", typeof(RectTransform));
        diffRow.transform.SetParent(cardGO.transform, false);
        var diffRect = diffRow.GetComponent<RectTransform>();
        diffRect.anchorMin = diffRect.anchorMax = new Vector2(0.5f, 1f);
        diffRect.pivot = new Vector2(0.5f, 1f);
        diffRect.sizeDelta = new Vector2(200, 30);
        diffRect.anchoredPosition = new Vector2(0, -208);
        const float diamondSize = 22f, diamondStep = 30f;
        float firstX = -(5 - 1) * diamondStep / 2f;
        for (int d = 0; d < 5; d++)
        {
            var dot = new GameObject("Diamond" + d, typeof(Image));
            dot.transform.SetParent(diffRow.transform, false);
            dot.GetComponent<Image>().sprite = LoadSprite(d < dots ? "Icons/T_UI_Icon_Diamond.png" : "Icons/T_UI_Icon_DiamondEmpty.png");
            dot.GetComponent<Image>().color = d < dots ? GoldFill : new Color(0.45f, 0.38f, 0.28f, 0.6f);
            var dotRect = dot.GetComponent<RectTransform>();
            dotRect.anchorMin = dotRect.anchorMax = new Vector2(0.5f, 0.5f);
            dotRect.sizeDelta = new Vector2(diamondSize, diamondSize);
            dotRect.anchoredPosition = new Vector2(firstX + d * diamondStep, 0);
        }

        TextMeshProUGUI statusTmp = CreateTMPText(cardGO.transform, "Status", "Not tried", BodyFontBold, 22, BronzeText, TextAlignmentOptions.Center);
        var statusRect = statusTmp.GetComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0f, 0f);
        statusRect.anchorMax = new Vector2(1f, 0f);
        statusRect.pivot = new Vector2(0.5f, 0f);
        statusRect.sizeDelta = new Vector2(0, 40);
        statusRect.anchoredPosition = new Vector2(0, 24);

        var cardScript = cardGO.GetComponent<PuzzleCardButton>();
        var cardSO = new SerializedObject(cardScript);
        cardSO.FindProperty("puzzleIndex").intValue = displayIndex;
        cardSO.FindProperty("puzzleId").stringValue = puzzle != null ? puzzle.id : Path.GetFileNameWithoutExtension(filePath);
        cardSO.FindProperty("statusText").objectReferenceValue = statusTmp;
        cardSO.ApplyModifiedProperties();

        UnityEventTools.AddPersistentListener(cardGO.GetComponent<Button>().onClick, cardScript.OnClicked);

        return cardScript;
    }

    static void PlaceBallDots(RectTransform thumbRect, BallLayout layout)
    {
        PlaceDot(thumbRect, "White", layout.white, "Coins/T_UI_Ball_White.png");
        PlaceDot(thumbRect, "Yellow", layout.yellow, "Coins/T_UI_Ball_Yellow.png");
        PlaceDot(thumbRect, "Red", layout.red, "Coins/T_UI_Ball_Red.png");
    }

    static void PlaceDot(Transform parent, string dotName, Vec3 position, string ballSpritePath)
    {
        var dot = new GameObject(dotName, typeof(Image));
        dot.transform.SetParent(parent, false);
        dot.GetComponent<Image>().sprite = LoadSprite(ballSpritePath);
        var rect = dot.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(18, 18);

        // Toạ độ bàn x trong [-Length/2, Length/2], z trong [-Width/2, Width/2]. Thu nhỏ vào
        // vùng Thumb — chỉ là hình minh hoạ vị trí tương đối, không cần đúng tỉ lệ bàn thật.
        float nx = (float)(position.x / (TableSpec.Length / 2));
        float nz = (float)(position.z / (TableSpec.Width / 2));
        rect.anchoredPosition = new Vector2(nx * 110f, nz * 45f);
    }

    [MenuItem("Carom/Dựng PuzzleLoader (CaromTable)")]
    static void BuildPuzzleLoaderMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildPuzzleLoader();
    }

    /// <summary>Dựng lại PuzzleLoader + PuzzleSession. Sau đó phải dựng lại giao diện trong trận và
    /// lớp phủ Tạm dừng vì chúng trỏ tới PuzzleSession (xem PuzzleScreenBuilder).</summary>
    internal static void BuildPuzzleLoader()
    {
        var scene = EditorSceneManager.OpenScene(TableScenePath, OpenSceneMode.Single);

        GameObject existing = GameObject.Find("PuzzleLoader");
        if (existing != null) Object.DestroyImmediate(existing);

        GameObject gameControllerGO = GameObject.Find("GameController");
        if (gameControllerGO == null)
        {
            Debug.LogError("Không thấy GameObject \"GameController\" trong " + TableScenePath);
            return;
        }

        var shotPlayer = gameControllerGO.GetComponent<ShotPlayer>();
        var aimController = gameControllerGO.GetComponent<AimController>();
        if (shotPlayer == null || aimController == null)
        {
            Debug.LogError("GameController thiếu ShotPlayer hoặc AimController.");
            return;
        }

        var shotPlayerSO = new SerializedObject(shotPlayer);
        Transform whiteBall = shotPlayerSO.FindProperty("whiteBall").objectReferenceValue as Transform;
        Transform yellowBall = shotPlayerSO.FindProperty("yellowBall").objectReferenceValue as Transform;
        Transform redBall = shotPlayerSO.FindProperty("redBall").objectReferenceValue as Transform;

        string[] files = SortedPuzzleFiles();
        var textAssets = new TextAsset[files.Length];
        for (int i = 0; i < files.Length; i++) textAssets[i] = AssetDatabase.LoadAssetAtPath<TextAsset>(files[i]);

        // Cùng GameObject: PuzzleLoader đọc file thế, PuzzleSession đặt bi và đếm lượt (task 21).
        var loaderGO = new GameObject("PuzzleLoader", typeof(PuzzleLoader), typeof(PuzzleSession));
        var sessionSO = new SerializedObject(loaderGO.GetComponent<PuzzleSession>());
        sessionSO.FindProperty("shotPlayer").objectReferenceValue = shotPlayer;
        sessionSO.FindProperty("aimController").objectReferenceValue = aimController;
        sessionSO.FindProperty("whiteBall").objectReferenceValue = whiteBall;
        sessionSO.FindProperty("yellowBall").objectReferenceValue = yellowBall;
        sessionSO.FindProperty("redBall").objectReferenceValue = redBall;
        sessionSO.ApplyModifiedProperties();

        var loaderSO = new SerializedObject(loaderGO.GetComponent<PuzzleLoader>());
        var arr = loaderSO.FindProperty("puzzleFiles");
        arr.arraySize = textAssets.Length;
        for (int i = 0; i < textAssets.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = textAssets[i];
        loaderSO.FindProperty("session").objectReferenceValue = loaderGO.GetComponent<PuzzleSession>();
        loaderSO.ApplyModifiedProperties();

        EditorSceneManager.SaveScene(scene, TableScenePath);
        Debug.Log("Đã dựng PuzzleLoader trong " + TableScenePath + " với " + textAssets.Length + " thế bi.");
    }

    /// <summary>
    /// Thứ tự hiển thị ở màn Chọn thế và trong PuzzleLoader: từ dễ tới khó theo độ khó hiện cho người
    /// chơi (<c>difficultyOverride</c> nếu có, không thì <c>difficulty</c>), bằng nhau thì theo id.
    /// Tiến độ lưu theo id nên đổi thứ tự không mất kết quả đã giải.
    /// </summary>
    static string[] SortedPuzzleFiles()
    {
        string[] files = Directory.GetFiles(PuzzlesFolder, "*.json");
        var difficulty = new Dictionary<string, double>();
        for (int i = 0; i < files.Length; i++)
        {
            files[i] = files[i].Replace('\\', '/');
            Puzzle puzzle = JsonUtility.FromJson<Puzzle>(File.ReadAllText(files[i]));
            difficulty[files[i]] = puzzle == null ? 0 : (puzzle.difficultyOverride > 0 ? puzzle.difficultyOverride : puzzle.difficulty);
        }

        System.Array.Sort(files, (a, b) =>
        {
            int byDifficulty = difficulty[a].CompareTo(difficulty[b]);
            return byDifficulty != 0 ? byDifficulty : System.StringComparer.Ordinal.Compare(a, b);
        });
        return files;
    }
}
