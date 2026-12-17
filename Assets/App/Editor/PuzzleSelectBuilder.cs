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

    /// <summary>Dựng panel Chọn thế bên trong canvasParent (Canvas của scene Menu). Gọi từ
    /// MenuSceneBuilder.BuildMenuScene ngay sau khi dựng SettingsOverlay.</summary>
    public static PuzzleSelectPanel Build(Transform canvasParent)
    {
        string[] files = SortedPuzzleFiles();

        var rootGO = new GameObject("PuzzleSelectPanel", typeof(RectTransform), typeof(PuzzleSelectPanel));
        rootGO.transform.SetParent(canvasParent, false);
        StretchFull(rootGO.GetComponent<RectTransform>()); // thiếu thì nền Panel có kích thước 0, lộ menu phía sau
        var panelScript = rootGO.GetComponent<PuzzleSelectPanel>();

        var panelGO = new GameObject("Panel", typeof(Image));
        panelGO.transform.SetParent(rootGO.transform, false);
        StretchFull(panelGO.GetComponent<RectTransform>());
        panelGO.GetComponent<Image>().color = RoomBackground;

        var safeAreaGO = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaGO.transform.SetParent(panelGO.transform, false);
        var safeAreaRect = safeAreaGO.GetComponent<RectTransform>();
        StretchFull(safeAreaRect);
        safeAreaGO.AddComponent<SafeArea>();

        GameObject backGO = CreateCoinButton(safeAreaRect, "BackButton", LoadSprite("Coins/T_UI_Coin_Wine.png"),
            LoadSprite("Icons/T_UI_Icon_Back.png"), CreamOnWine, 140, out Button back);
        backGO.GetComponent<RectTransform>().anchoredPosition = ToAnchoredPos(130, 30, 140, 140);

        var titleGO = CreateTMPText(safeAreaRect, "Title", "Chọn thế", TitleFont, 52, Color.white, TextAlignmentOptions.TopLeft);
        ApplyGoldGradient(titleGO);
        var titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.sizeDelta = new Vector2(980, 60);
        titleRect.anchoredPosition = new Vector2(300, -35);

        var progressGO = CreateTMPText(safeAreaRect, "Progress", "0/0 solved", BodyFontBold, 28, BronzeText, TextAlignmentOptions.TopLeft);
        var progressRect = progressGO.GetComponent<RectTransform>();
        progressRect.anchorMin = progressRect.anchorMax = new Vector2(0f, 1f);
        progressRect.pivot = new Vector2(0f, 1f);
        progressRect.sizeDelta = new Vector2(980, 40);
        progressRect.anchoredPosition = new Vector2(300, -100);

        var filterGroup = safeAreaGO.AddComponent<ToggleGroup>();

        Toggle filterAll = CreatePillToggle(safeAreaRect, "FilterAllToggle", LoadSprite("Pills/T_UI_Pill_On.png"),
            LoadSprite("Pills/T_UI_Pill_Off.png"), "Tất cả", "", "", out RectTransform filterAllRect);
        PlaceAt(filterAllRect, 1300, 30, 300, 140);
        filterAll.group = filterGroup;
        filterAll.isOn = true;

        Toggle filterUnsolved = CreatePillToggle(safeAreaRect, "FilterUnsolvedToggle", LoadSprite("Pills/T_UI_Pill_On.png"),
            LoadSprite("Pills/T_UI_Pill_Off.png"), "Chưa giải", "", "", out RectTransform filterUnsolvedRect);
        PlaceAt(filterUnsolvedRect, 1630, 30, 300, 140);
        filterUnsolved.group = filterGroup;

        Toggle filterSolved = CreatePillToggle(safeAreaRect, "FilterSolvedToggle", LoadSprite("Pills/T_UI_Pill_On.png"),
            LoadSprite("Pills/T_UI_Pill_Off.png"), "Đã giải", "", "", out RectTransform filterSolvedRect);
        PlaceAt(filterSolvedRect, 1960, 30, 300, 140);
        filterSolved.group = filterGroup;

        List<PuzzleCardButton> cards = BuildGrid(safeAreaRect, files);

        Button nextPuzzle = CreatePlateButton(safeAreaRect, "NextPuzzleButton", LoadSprite("Plates/T_UI_Plate_Gold.png"),
            "Thế kế tiếp", DarkOnGold, 36, out RectTransform nextPuzzleRect);
        PlaceAt(nextPuzzleRect, 1880, 840, 400, 160);

        var panelSO = new SerializedObject(panelScript);
        panelSO.FindProperty("panel").objectReferenceValue = panelGO;
        panelSO.FindProperty("progressText").objectReferenceValue = progressGO;
        var cardsProp = panelSO.FindProperty("cards");
        cardsProp.arraySize = cards.Count;
        for (int i = 0; i < cards.Count; i++) cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
        panelSO.ApplyModifiedProperties();

        UnityEventTools.AddPersistentListener(back.onClick, panelScript.Close);
        UnityEventTools.AddPersistentListener(filterAll.onValueChanged, panelScript.OnFilterAllChanged);
        UnityEventTools.AddPersistentListener(filterUnsolved.onValueChanged, panelScript.OnFilterUnsolvedChanged);
        UnityEventTools.AddPersistentListener(filterSolved.onValueChanged, panelScript.OnFilterSolvedChanged);
        UnityEventTools.AddPersistentListener(nextPuzzle.onClick, panelScript.OnNextPuzzleClicked);

        // Ẩn sẵn lúc lưu scene, vì Awake() ẩn nó chỉ chạy khi Play, không chạy ở Edit mode.
        panelGO.SetActive(false);

        return panelScript;
    }

    static List<PuzzleCardButton> BuildGrid(Transform safeAreaRect, string[] files)
    {
        var viewportGO = new GameObject("PuzzleGrid", typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
        viewportGO.transform.SetParent(safeAreaRect, false);
        var viewportRect = viewportGO.GetComponent<RectTransform>();
        viewportRect.anchorMin = viewportRect.anchorMax = new Vector2(0.5f, 0.5f);
        viewportRect.pivot = new Vector2(0.5f, 0.5f);
        viewportRect.sizeDelta = new Vector2(2160, 830);
        viewportRect.anchoredPosition = ToAnchoredPos(120, 200, 2160, 830);
        viewportGO.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.02f); // gần như trong suốt, chỉ để Mask hoạt động

        const int rows = 2;
        int columns = Mathf.CeilToInt(files.Length / (float)rows);
        float contentWidth = columns * (CardWidth + CardGap) - CardGap;
        float contentHeight = rows * (CardHeight + CardGap) - CardGap;

        var contentGO = new GameObject("Content", typeof(RectTransform));
        contentGO.transform.SetParent(viewportGO.transform, false);
        var contentRect = contentGO.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(0f, 1f);
        contentRect.pivot = new Vector2(0f, 1f);
        contentRect.sizeDelta = new Vector2(contentWidth, contentHeight);
        contentRect.anchoredPosition = Vector2.zero;

        var scrollRect = viewportGO.GetComponent<ScrollRect>();
        scrollRect.content = contentRect;
        scrollRect.horizontal = true;
        scrollRect.vertical = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        var cards = new List<PuzzleCardButton>();
        for (int i = 0; i < files.Length; i++)
        {
            // Đọc từ trên xuống rồi sang phải: cột = i / rows, hàng = i % rows.
            int col = i / rows;
            int row = i % rows;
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
    static void BuildPuzzleLoader()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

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

        var loaderGO = new GameObject("PuzzleLoader", typeof(PuzzleLoader));
        var loaderSO = new SerializedObject(loaderGO.GetComponent<PuzzleLoader>());
        var arr = loaderSO.FindProperty("puzzleFiles");
        arr.arraySize = textAssets.Length;
        for (int i = 0; i < textAssets.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = textAssets[i];
        loaderSO.FindProperty("whiteBall").objectReferenceValue = whiteBall;
        loaderSO.FindProperty("yellowBall").objectReferenceValue = yellowBall;
        loaderSO.FindProperty("redBall").objectReferenceValue = redBall;
        loaderSO.FindProperty("aimController").objectReferenceValue = aimController;
        loaderSO.ApplyModifiedProperties();

        EditorSceneManager.SaveScene(scene, TableScenePath);
        Debug.Log("Đã dựng PuzzleLoader trong " + TableScenePath + " với " + textAssets.Length + " thế bi.");
    }

    static string[] SortedPuzzleFiles()
    {
        string[] files = Directory.GetFiles(PuzzlesFolder, "*.json");
        System.Array.Sort(files, System.StringComparer.Ordinal);
        for (int i = 0; i < files.Length; i++) files[i] = files[i].Replace('\\', '/');
        return files;
    }
}
