using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng giao diện Ranked (task 66) theo docs/menu-ui/prototype/pvp: prefab màn Ranked ở Menu, prefab trận đấu
/// (Resources, <see cref="RankedMatch"/> tự tạo lúc vào bàn), bộ ảnh huy hiệu, rồi gắn nút và màn vào scene Menu.
/// Toạ độ trong file là của prototype: gốc trên trái, khung 2400 × 1080.
///
/// Menu Carom/Ranked/Dựng giao diện Ranked, hoặc -executeMethod RankedUiBuilder.BuildAll.
/// <see cref="MenuSceneBuilder"/> gọi <see cref="Attach"/> mỗi lần dựng lại scene Menu.
/// </summary>
public static class RankedUiBuilder
{
    const string MenuScenePath = "Assets/App/Scenes/Menu.unity";
    const string ResourceFolder = "Assets/App/Resources/Ranked";
    const string MatchPrefabPath = ResourceFolder + "/RankedMatch.prefab";
    const string RankUpPrefabPath = ResourceFolder + "/RankUp.prefab", FlagMaterialPath = ArtRoot + "/Ranked/MAT_UI_RankFlag.mat";
    const string ArtPath = ResourceFolder + "/RankArt.asset";
    const string PanelPrefabPath = "Assets/App/Prefabs/RankedPanel.prefab";
    const string ButtonName = "RankedButton", PanelName = "RankedPanel", LayoutName = "MenuRankedLayout", PuzzlesDetailName = "PuzzlesDetail";

    static readonly Color RoomDim = new Color(0f, 0f, 0f, 0.62f), DialogDim = new Color(0.03f, 0.016f, 0.02f, 0.66f), ResultDim = new Color(0.03f, 0.016f, 0.02f, 0.8f);
    static readonly Color PaleGold = new Color32(0xFF, 0xE3, 0xA3, 0xFF), Cream = new Color32(0xF3, 0xE3, 0xC3, 0xFF), Sub = new Color32(0xD9, 0xB9, 0x8A, 0xFF);
    static readonly Color Ring = new Color32(0xC9, 0x9B, 0x4F, 0xFF), DarkInk = InkOnGold, DarkSub = new Color32(0x5A, 0x37, 0x14, 0xFF);

    /// <summary>Ảnh T_UI_PlateGlow rộng hơn tấm gỗ bao nhiêu mỗi bên.</summary>
    const float PlateGlow = 40f;
    /// <summary>Viền mảnh của khung tĩnh.</summary>
    static readonly Color PanelLine = new Color32(0x7E, 0x66, 0x42, 0xFF);

    internal enum Face { Title, Body, Bold }

    [MenuItem("Carom/Ranked/Dựng giao diện Ranked")]
    static void BuildAllMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildAll();
    }

    public static void BuildAll()
    {
        BuildRankedPrefabs();
        AddToMenuScene();
        AssetDatabase.SaveAssets();
        Debug.Log("Đã dựng giao diện Ranked.");
    }

    /// <summary>Chỉ dựng các prefab, không đụng scene Menu.</summary>
    public static void BuildRankedPrefabs()
    {
        SetUpSprites();
        BuildArt();
        SavePrefab(BuildMatch(), MatchPrefabPath);
        SavePrefab(BuildPanel(), PanelPrefabPath);
        SavePrefab(BuildRankUp(), RankUpPrefabPath);
    }

    /// <summary>Chỉ dựng lại màn thăng hạng (task 68), không đụng scene Menu và các prefab khác.</summary>
    [MenuItem("Carom/Ranked/Dựng màn thăng hạng")]
    public static void BuildRankUpOnly()
    {
        SavePrefab(BuildRankUp(), RankUpPrefabPath);
        AssetDatabase.SaveAssets();
        Debug.Log("Đã dựng " + RankUpPrefabPath);
    }

    internal static void SavePrefab(GameObject go, string path)
    {
        RecordOverrides(go);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    // ---------------------------------------------------------------- ảnh

    static void SetUpSprites()
    {
        foreach (string file in Directory.GetFiles(ArtRoot + "/Ranked", "*.png"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = true; // ảnh dùng ở nhiều cỡ, có cỡ rất nhỏ
            importer.alphaIsTransparency = true;
            if (file.EndsWith("RoundRect.png")) importer.spriteBorder = Vector4.one * 28f;
            // Viền của tấm gỗ (34, 39, 34, 34) cộng phần sáng toả ra ngoài.
            if (file.EndsWith("PlateGlow.png")) importer.spriteBorder = new Vector4(34f, 39f, 34f, 34f) + Vector4.one * PlateGlow;
            importer.SaveAndReimport();
        }
    }

    static void BuildArt()
    {
        var art = AssetDatabase.LoadAssetAtPath<RankArt>(ArtPath);
        if (art == null)
        {
            Directory.CreateDirectory(ResourceFolder);
            art = ScriptableObject.CreateInstance<RankArt>();
            AssetDatabase.CreateAsset(art, ArtPath);
        }
        art.badges = new Sprite[RankLadder.Count];
        art.banners = new Sprite[RankLadder.Count];
        art.rods = new Sprite[RankLadder.Count];
        for (int i = 0; i < RankLadder.Count; i++)
        {
            string key = "Ranks/T_UI_Rank_" + RankLadder.Key(i);
            art.badges[i] = LoadSprite(key + ".png");
            art.banners[i] = LoadSprite(key + "_Banner.png");
            art.rods[i] = LoadSprite("Ranks/T_UI_Rank_" + RankLadder.TierKey(i) + "_Rod.png");
        }
        EditorUtility.SetDirty(art);
    }

    // ---------------------------------------------------------------- mảnh dùng chung

    /// <summary>Đặt theo góc trên trái của cha, y xuống dưới như prototype.</summary>
    internal static RectTransform At(GameObject go, float x, float y, float w, float h)
    {
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, -y);
        return rect;
    }

    internal static GameObject Node(Transform parent, string name, params System.Type[] types)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        foreach (System.Type type in types) go.AddComponent(type);
        return go;
    }

    internal static GameObject Full(Transform parent, string name, params System.Type[] types)
    {
        GameObject go = Node(parent, name, types);
        StretchFull((RectTransform)go.transform);
        return go;
    }

    /// <summary>Khung 2400 × 1080 giữa màn hình, chứa phần không bám mép.</summary>
    internal static Transform Frame(Transform parent)
    {
        GameObject go = Node(parent, "Frame");
        PlaceAt((RectTransform)go.transform, 0, 0, RefWidth, RefHeight);
        return go.transform;
    }

    internal static GameObject Plate(Transform parent, string name, string plate, float x, float y, float w, float h)
    {
        GameObject go = CreateSlicedImage(parent, name, LoadSprite("Plates/T_UI_Plate_" + plate + ".png"));
        At(go, x, y, w, h);
        return go;
    }

    internal static Image Picture(Transform parent, string name, string sprite, float x, float y, float w, float h, Color? color = null)
    {
        var image = CreateImage(parent, name, color ?? Color.white).GetComponent<Image>();
        image.sprite = LoadSprite(sprite);
        image.raycastTarget = false;
        At(image.gameObject, x, y, w, h);
        return image;
    }

    /// <summary>Một dòng chữ, (x, y) là góc trên trái của dòng như CSS của prototype.</summary>
    internal static TextMeshProUGUI Line(Transform parent, string name, string text, float x, float y, float w, float size, Face face, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool gold = false)
    {
        TMP_FontAsset font = face == Face.Title ? TitleFont : face == Face.Bold ? BodyFontBold : BodyFont;
        TextMeshProUGUI label = CreateTMPText(parent, name, text, font, size, gold ? Color.white : color, alignment);
        if (gold) ApplyGoldGradient(label);
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        At(label.gameObject, x, y, w, size * (face == Face.Title ? 1.15f : 1.25f));
        return label;
    }

    internal static TextMeshProUGUI Shrink(TextMeshProUGUI label, float min)
    {
        FitText(label, label.fontSize, min);
        return label;
    }

    internal static Button ActionButton(Transform parent, string name, ButtonKind kind, string title, float size, float x, float y, float w, float h,
        UnityEngine.Events.UnityAction onClick)
    {
        Button button = CreateActionButton(parent, name, kind, title, size, out RectTransform rect);
        At(rect.gameObject, x, y, w, h);
        UnityEventTools.AddPersistentListener(button.onClick, onClick);
        return button;
    }

    /// <summary>Hai nút đi chung, bằng nhau: nút phụ bên trái, nút chính (hoặc nút nguy hiểm) bên phải theo thứ tự truyền vào.</summary>
    static void ButtonPair(Transform parent, float x, float y, float w, float h, float size, params (string name, ButtonKind kind, string title, UnityEngine.Events.UnityAction onClick)[] buttons)
    {
        RectTransform row = CreateButtonGroup(parent, "Buttons", false, 30f);
        At(row.gameObject, x, y, w, h);
        foreach (var b in buttons)
            UnityEventTools.AddPersistentListener(CreateActionButton(row, b.name, b.kind, b.title, size, out _).onClick, b.onClick);
    }

    /// <summary>Huy hiệu đung đưa, cao <paramref name="h"/>. Đầu dây nằm đúng mép trên của ảnh: đặt <paramref name="y"/> cho dây chạm
    /// mép trong của khung (tấm tĩnh 4, nút 13).</summary>
    static RankBadge Badge(Transform parent, float x, float y, float h)
    {
        float w = h * 248f / 304f;
        GameObject go = Node(parent, "Badge", typeof(RankBadge));
        At(go, x, y, w, h);
        Image banner = Picture(go.transform, "Banner", "Ranks/T_UI_Rank_Gold_III_Banner.png", 0, 0, w, h);
        // Cờ quay quanh chỗ buộc vào thanh cơ.
        var pivot = new Vector2(0.516f, 1f - 0.132f);
        banner.rectTransform.pivot = pivot;
        banner.rectTransform.anchoredPosition = new Vector2(w * pivot.x, -h * (1f - pivot.y));
        Image rod = Picture(go.transform, "Rod", "Ranks/T_UI_Rank_Gold_Rod.png", 0, 0, w, h);
        var badge = go.GetComponent<RankBadge>();
        Wire(badge, ("banner", banner), ("rod", rod));
        return badge;
    }

    internal static PlayerAvatar Avatar(Transform parent, float x, float y, float size)
    {
        GameObject go = Node(parent, "Avatar", typeof(PlayerAvatar));
        At(go, x, y, size, size);
        Image disc = Picture(go.transform, "Disc", "Ranked/T_UI_Disc.png", 0, 0, size, size);
        Picture(go.transform, "Ring", "Ranked/T_UI_Ring.png", 0, 0, size, size, Ring);
        TextMeshProUGUI initials = Line(go.transform, "Initials", "AB", 0, 0, size, Mathf.Max(24f, size * 0.36f), Face.Bold, Cream, TextAlignmentOptions.Center);
        StretchFull(initials.rectTransform);
        Wire(go.GetComponent<PlayerAvatar>(), ("disc", disc), ("initials", initials));
        return go.GetComponent<PlayerAvatar>();
    }

    static RectTransform Bar(Transform parent, float x, float y, float w, float h)
    {
        GameObject track = CreateSlicedImage(parent, "Progress", LoadSprite("Pills/T_UI_Bar_Track.png"));
        At(track, x, y, w, h);
        GameObject area = Full(track.transform, "Area");
        ((RectTransform)area.transform).offsetMin = Vector2.one * 5f;
        ((RectTransform)area.transform).offsetMax = Vector2.one * -5f;
        GameObject fill = CreateSlicedImage(area.transform, "Fill", LoadSprite("Pills/T_UI_Bar_Fill.png"));
        fill.GetComponent<Image>().color = GoldFill;
        StretchFull((RectTransform)fill.transform);
        return (RectTransform)fill.transform;
    }

    /// <summary>Cụm bậc và điểm hạng trên một tấm rộng <paramref name="w"/>.</summary>
    static RankedCard Card(GameObject plate, float w, float progressY)
    {
        Transform t = plate.transform;
        RankBadge badge = Badge(t, 62, 4, 339);
        TextMeshProUGUI rank = Shrink(Line(t, "Rank", "GOLD III", 45, 358, 310, 42, Face.Title, Color.white, TextAlignmentOptions.Center, true), 28);
        Line(t, "RatingLabel", "ĐIỂM HẠNG", 385, 58, 400, 32, Face.Bold, Sub).characterSpacing = 8;
        TextMeshProUGUI rating = Line(t, "Rating", "1 268", 385, 98, 420, 104, Face.Title, PaleGold);
        TextMeshProUGUI next = Line(t, "Next", "To Gold II", 385, progressY, 420, 34, Face.Body, Cream);
        TextMeshProUGUI points = Line(t, "Points", "88 / 100", w - 360, progressY, 300, 34, Face.Body, Cream, TextAlignmentOptions.Right);
        RectTransform fill = Bar(t, 385, progressY + 54, w - 445, 32);
        var card = plate.AddComponent<RankedCard>();
        Wire(card, ("badge", badge), ("rankName", rank), ("rating", rating), ("nextRank", next), ("progress", points), ("fill", fill));
        return card;
    }

    static GameObject Dialog(Transform parent, string name, float w, float h, string title, float titleY)
    {
        GameObject box = Plate(parent, name, "Wine", (RefWidth - w) / 2f, (RefHeight - h) / 2f + 60f, w, h);
        Line(box.transform, "Title", title, 60, titleY, w - 120, 68, Face.Title, Color.white, TextAlignmentOptions.Center, true);
        return box;
    }

    internal static void Wire(Object target, params (string field, Object value)[] values)
    {
        var so = new SerializedObject(target);
        foreach ((string field, Object value) in values)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null || value == null) Debug.LogError(target.GetType().Name + ": không nối được " + field);
            else p.objectReferenceValue = value;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void WireArray(Object target, string field, IReadOnlyList<Object> values)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        p.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetFloat(Object target, string field, float value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static RankedMotion Spin(GameObject go, float degreesPerSecond)
    {
        var motion = go.AddComponent<RankedMotion>();
        SetFloat(motion, "spin", degreesPerSecond);
        return motion;
    }

    static void PopOnEnable(GameObject go)
    {
        var so = new SerializedObject(go.AddComponent<RankedMotion>());
        so.FindProperty("popOnEnable").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- màn Ranked ở Menu

    static GameObject BuildPanel()
    {
        var root = new GameObject(PanelName, typeof(RectTransform), typeof(RankedPanel));
        StretchFull((RectTransform)root.transform);
        var script = root.GetComponent<RankedPanel>();
        GameObject panel = Full(root.transform, "Panel", typeof(Image));
        panel.GetComponent<Image>().color = RoomDim;

        GameObject home = BuildHome(panel.transform, script);
        GameObject search = BuildSearch(panel.transform, script);

        GameObject offline = Full(panel.transform, "Offline", typeof(Image));
        offline.GetComponent<Image>().color = DialogDim;
        GameObject box = Dialog(Frame(offline.transform), "Box", 1120, 500, "Không có mạng", 62);
        Line(box.transform, "Detail", "Kiểm tra mạng rồi thử lại.", 40, 166, 1040, 36, Face.Body, Cream, TextAlignmentOptions.Center);
        ButtonPair(box.transform, 80, 268, 960, 150, 50, ("CloseButton", ButtonKind.Secondary, "Đóng", script.OnCancelClicked),
            ("RetryButton", ButtonKind.Primary, "Thử lại", script.OnFindMatchClicked));

        Wire(script, ("panel", panel), ("homeView", home), ("searchView", search), ("offlineDialog", offline));
        search.SetActive(false);
        offline.SetActive(false);
        panel.SetActive(false);
        return root;
    }

    static GameObject BuildHome(Transform parent, RankedPanel script)
    {
        GameObject home = Full(parent, "Home");
        GameObject safe = Full(home.transform, "SafeArea", typeof(SafeArea));
        GameObject back = CreateIconCircle(safe.transform, "BackButton", "Icons/T_UI_Icon_Back.png", out Button backButton);
        At(back, 0, 6, IconCircleSize, IconCircleSize);
        UnityEventTools.AddPersistentListener(backButton.onClick, script.Close);
        Line(safe.transform, "Title", "Đấu hạng", 170, 4, 1200, 72, Face.Title, Color.white, TextAlignmentOptions.Left, true);
        Line(safe.transform, "Subtitle", "PVP · 1 VS 1", 172, 92, 1200, 32, Face.Bold, Sub).characterSpacing = 8;

        Transform frame = Frame(home.transform);
        const float x = 120, y = 200, w = 1050, right = x + w + 60;
        GameObject cardPlate = Plate(frame, "Card", "Wine", x, y, w, 480);
        RankedCard card = Card(cardPlate, w, 236);
        TextMeshProUGUI record = Line(cardPlate.transform, "Record", "34 wins", 385, 352, w - 435, 34, Face.Body, Cream);
        Shrink(record, 26);

        Button find = ActionButton(frame, "FindMatchButton", ButtonKind.Primary, "Tìm trận", 84, x, y + 515, w, 295, script.OnFindMatchClicked);
        ((RectTransform)find.transform.Find("Title")).anchoredPosition = new Vector2(0, 38);
        TextMeshProUGUI rules = Line(find.transform, "Rules", "First to 5 points", 60, 172, w - 120, 34, Face.Bold, DarkSub, TextAlignmentOptions.Center);

        GameObject board = Plate(frame, "Leaderboard", "Wood", right, y, w, 810);
        Line(board.transform, "Title", "Bảng xếp hạng", 56, 42, 640, 56, Face.Title, Color.white, TextAlignmentOptions.Left, true);
        Line(board.transform, "Note", "Cao nhất", w - 358, 60, 300, 32, Face.Bold, Sub, TextAlignmentOptions.Right);
        var rows = new LeaderboardRow[5];
        for (int i = 0; i < rows.Length; i++) rows[i] = Row(board.transform, i, w - 68, 130 + i * 102, 92, false);
        LeaderboardRow mine = Row(board.transform, 0, w - 68, 655, 98, true);

        Wire(script, ("card", card), ("record", record), ("rules", rules), ("myRow", mine));
        WireArray(script, "rows", rows);
        return home;
    }

    static LeaderboardRow Row(Transform board, int index, float w, float y, float h, bool me)
    {
        GameObject go = CreateSlicedImage(board, me ? "MyRow" : "Row" + (index + 1), LoadSprite("Ranked/T_UI_RoundRect.png"));
        At(go, 34, y, w, h);
        var background = go.GetComponent<Image>();
        background.raycastTarget = false;
        background.color = me ? PanelLine : index % 2 == 1 ? new Color(0f, 0f, 0f, 0.22f) : new Color(1f, 0.9f, 0.75f, 0.07f);
        if (me)
        {
            GameObject inner = CreateSlicedImage(go.transform, "Inner", LoadSprite("Ranked/T_UI_RoundRect.png"));
            At(inner, 2, 2, w - 4, h - 4);
            inner.GetComponent<Image>().color = new Color32(0x65, 0x1D, 0x29, 255);
            inner.GetComponent<Image>().raycastTarget = false;
        }

        Color[] medals = { new Color32(0xE8, 0xB9, 0x5C, 255), new Color32(0xC9, 0xCE, 0xD6, 255), new Color32(0xC9, 0x8A, 0x55, 255) };
        bool medal = !me && index < medals.Length;
        if (medal) Picture(go.transform, "Medal", "Ranked/T_UI_Disc.png", 18, (h - 60) / 2f, 60, 60, medals[index]);
        TextMeshProUGUI place = Shrink(Line(go.transform, "Place", (index + 1).ToString(), me ? 16 : 18, (h - 40) / 2f, me ? 110 : 60, 32, Face.Bold,
            medal ? DarkInk : Cream, TextAlignmentOptions.Center), 22);
        float x = me ? 140 : 96;
        PlayerAvatar avatar = Avatar(go.transform, x, (h - 62) / 2f, 62);
        TextMeshProUGUI player = Shrink(Line(go.transform, "Name", "Player", x + 80, (h - 45) / 2f, w - x - 80 - 480, 36, Face.Body, Cream), 26);
        TextMeshProUGUI rank = Line(go.transform, "Rank", "GOLD III", w - 470, (h - 40) / 2f, 310, 32, Face.Bold, Sub, TextAlignmentOptions.Right);
        TextMeshProUGUI rating = Line(go.transform, "Rating", "1 268", w - 146, (h - 45) / 2f, 120, 36, Face.Bold, Cream, TextAlignmentOptions.Right);

        var row = go.AddComponent<LeaderboardRow>();
        Wire(row, ("place", place), ("playerName", player), ("rankName", rank), ("rating", rating), ("avatar", avatar));
        return row;
    }

    static GameObject BuildSearch(Transform parent, RankedPanel script)
    {
        // Tối hơn màn Ranked, vì chữ nằm thẳng trên nền, không có tấm đỡ.
        GameObject search = Full(parent, "Search", typeof(Image));
        search.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        Transform frame = Frame(search.transform);
        const float cx = RefWidth / 2f, y = 170, w = 640, h = 560, left = cx - 250 - w, right = cx + 250;
        TextMeshProUGUI title = Line(frame, "Title", "Finding an opponent", 200, y - 126, 2000, 76, Face.Title, Color.white, TextAlignmentOptions.Center, true);

        GameObject mine = SearchCard(frame, "MyCard", left, y, w, h, out RankBadge myBadge, out TextMeshProUGUI myName, out TextMeshProUGUI myRank);
        GameObject opponent = SearchCard(frame, "OpponentCard", right, y, w, h, out RankBadge badge, out TextMeshProUGUI opponentName, out TextMeshProUGUI rank);
        PopOnEnable(Recenter(opponent));

        GameObject unknown = Plate(frame, "UnknownCard", "Wood", right, y, w, h);
        Picture(unknown.transform, "Dashes", "Ranked/T_UI_DashRing.png", (w - 220) / 2f, 90, 220, 220, BronzeText);
        Line(unknown.transform, "Question", "?", 0, 126, w, 130, Face.Title, Sub, TextAlignmentOptions.Center);
        Line(unknown.transform, "Searching", "Đang tìm…", 40, 354, w - 80, 52, Face.Title, Cream, TextAlignmentOptions.Center);
        TextMeshProUGUI range = Line(unknown.transform, "Range", "Near 1 268 rating", 40, 434, w - 80, 36, Face.Bold, Sub, TextAlignmentOptions.Center);

        GameObject waiting = Node(frame, "Waiting");
        At(waiting, cx - 250, y, 500, h);
        GameObject balls = Node(waiting.transform, "Balls");
        At(balls, 120, 90, 260, 260);
        Picture(balls.transform, "White", "Coins/T_UI_BallLarge_White.png", 89, 0, 82, 82);
        Picture(balls.transform, "Yellow", "Coins/T_UI_BallLarge_Yellow.png", 12, 136, 82, 82);
        Picture(balls.transform, "Red", "Coins/T_UI_BallLarge_Red.png", 166, 136, 82, 82);
        Spin(Recenter(balls), -140f);
        TextMeshProUGUI clock = Line(waiting.transform, "Clock", "0:12", 0, 380, 500, 68, Face.Title, PaleGold, TextAlignmentOptions.Center);

        TextMeshProUGUI versus = Line(frame, "Versus", "VS", cx - 250, y + 170, 500, 170, Face.Title, Color.white, TextAlignmentOptions.Center, true);
        PopOnEnable(Recenter(versus.gameObject));

        TextMeshProUGUI longWait = Line(frame, "LongWait", "", 200, y + h + 18, 2000, 36, Face.Body, Sub, TextAlignmentOptions.Center);
        Button cancel = ActionButton(frame, "CancelButton", ButtonKind.Secondary, "Huỷ", 50, cx - 230, y + h + 80, 460, 150, script.OnCancelClicked);

        GameObject info = Node(frame, "FoundInfo");
        At(info, 0, y + h, RefWidth, 200);
        TextMeshProUGUI first = Line(info.transform, "FirstShot", "You play white and go first", 200, 36, 2000, 42, Face.Body, Cream, TextAlignmentOptions.Center);
        TextMeshProUGUI countdown = Line(info.transform, "Countdown", "Match starts in 3", 200, 100, 2000, 48, Face.Title, Color.white, TextAlignmentOptions.Center, true);

        opponent.SetActive(false);
        versus.gameObject.SetActive(false);
        info.SetActive(false);
        Wire(script, ("searchTitle", title), ("myBadge", myBadge), ("myName", myName), ("myRank", myRank),
            ("unknownCard", unknown), ("opponentCard", opponent), ("searchRange", range),
            ("opponentBadge", badge), ("opponentName", opponentName), ("opponentRank", rank),
            ("waiting", waiting), ("versus", versus.gameObject), ("cancelButton", cancel.gameObject), ("foundInfo", info),
            ("clock", clock), ("longWaitNote", longWait), ("firstShot", first), ("countdown", countdown));
        return search;
    }

    /// <summary>Đổi pivot về giữa mà không xê dịch, để xoay và nảy quanh tâm.</summary>
    internal static GameObject Recenter(GameObject go)
    {
        var rect = (RectTransform)go.transform;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition += new Vector2(rect.sizeDelta.x / 2f, -rect.sizeDelta.y / 2f);
        return go;
    }

    static GameObject SearchCard(Transform parent, string name, float x, float y, float w, float h,
        out RankBadge badge, out TextMeshProUGUI player, out TextMeshProUGUI rank)
    {
        GameObject plate = Plate(parent, name, "Wine", x, y, w, h);
        badge = Badge(plate.transform, (w - 281) / 2f, 4, 344);
        player = Shrink(Line(plate.transform, "Name", "You", 40, 354, w - 80, 60, Face.Title, Color.white, TextAlignmentOptions.Center, true), 36);
        rank = Line(plate.transform, "Rank", "GOLD III · 1 268", 40, 434, w - 80, 36, Face.Bold, Sub, TextAlignmentOptions.Center);
        return plate;
    }

    // ---------------------------------------------------------------- trong trận

    static GameObject BuildMatch()
    {
        var root = new GameObject("RankedMatch", typeof(RankedMatch));

        // Trên giao diện trong trận (0), dưới lớp Cài đặt (10).
        GameObject hudCanvas = CreateCanvas("RankedHud");
        hudCanvas.transform.SetParent(root.transform, false);
        hudCanvas.GetComponent<Canvas>().sortingOrder = 5;
        var hud = hudCanvas.AddComponent<RankedMatchHud>();

        GameObject safe = Full(hudCanvas.transform, "SafeArea", typeof(SafeArea));
        GameObject gear = CreateIconCircle(safe.transform, "MenuButton", "Icons/T_UI_Icon_Menu.png", out Button gearButton);
        At(gear, 0, 0, IconCircleSize, IconCircleSize);
        UnityEventTools.AddPersistentListener(gearButton.onClick, hud.OnMenuClicked);

        GameObject board = Node(safe.transform, "Board");
        var boardRect = (RectTransform)board.transform;
        boardRect.anchorMin = boardRect.anchorMax = boardRect.pivot = new Vector2(0.5f, 1f);
        boardRect.sizeDelta = new Vector2(1680, 200);
        boardRect.anchoredPosition = Vector2.zero;
        PlayerPlate mine = PlayerSide(board.transform, "Mine", true, 0);
        PlayerPlate theirs = PlayerSide(board.transform, "Theirs", false, 1090);
        GameObject middle = Plate(board.transform, "Score", "WineSmall", 610, -6, 460, 162);
        TextMeshProUGUI myScore = Line(middle.transform, "MyScore", "0", 40, 18, 150, 56, Face.Title, PaleGold, TextAlignmentOptions.Right);
        TextMeshProUGUI colon = Line(middle.transform, "Colon", ":", 190, 12, 80, 56, Face.Title, PaleGold, TextAlignmentOptions.Center);
        TextMeshProUGUI theirScore = Line(middle.transform, "TheirScore", "0", 270, 18, 150, 56, Face.Title, PaleGold);
        Recenter(myScore.gameObject).AddComponent<RankedMotion>();
        Recenter(theirScore.gameObject).AddComponent<RankedMotion>();
        TextMeshProUGUI line = Shrink(Line(middle.transform, "Line", "First to 5 · Inning 1", 44, 82, 372, 32, Face.Body, Cream, TextAlignmentOptions.Center), 26);

        Transform frame = Frame(hudCanvas.transform);
        GameObject note = Plate(frame, "Note", "WineSmall", 770, 880, 860, 150);
        Image spinner = Picture(note.transform, "Spinner", "Ranked/T_UI_Spinner.png", 76, 38, 60, 60, GoldFill);
        Spin(Recenter(spinner.gameObject), -360f);
        TextMeshProUGUI noteTitle = Wide(Line(note.transform, "Title", "Hai Dang lost connection", 168, 24, 652, 38, Face.Title, Color.white, TextAlignmentOptions.Left, true));
        TextMeshProUGUI noteDetail = Wide(Line(note.transform, "Detail", "Waiting up to 30 s", 168, 71, 652, 32, Face.Body, Cream));
        Shrink(noteTitle, 28);
        Shrink(noteDetail, 26);

        GameObject dim = Full(hudCanvas.transform, "Dim", typeof(Image));
        dim.GetComponent<Image>().color = DialogDim;
        Transform dialogs = Frame(hudCanvas.transform);
        dialogs.name = "Dialogs";

        // Cùng hộp với màn Tạm dừng của Giải thế. Trận Ranked không dừng nên không có Chơi lại, và nói rõ đồng hồ vẫn chạy.
        GameObject menu = CreateMenuModal(dialogs, "MatchMenu");
        SetText(menu.transform.Find("Title").GetComponent<TextMeshProUGUI>(), "Menu trận");
        SetText(menu.transform.Find("Detail").GetComponent<TextMeshProUGUI>(), "Trận vẫn tiếp tục, đồng hồ vẫn chạy.");
        menu.transform.Find("RestartButton").gameObject.SetActive(false);
        Transform exit = menu.transform.Find("ExitButton");
        SetText(exit.Find("Title").GetComponent<TextMeshProUGUI>(), "Rời trận");
        exit.Find("Icon/Icon").GetComponent<Image>().sprite = LoadSprite("Icons/T_UI_Icon_Leave.png");
        UnityEventTools.AddPersistentListener(menu.transform.Find("ResumeButton").GetComponent<Button>().onClick, hud.OnBackToMatchClicked);
        UnityEventTools.AddPersistentListener(menu.transform.Find("SettingsButton").GetComponent<Button>().onClick, hud.OnSettingsClicked);
        UnityEventTools.AddPersistentListener(exit.GetComponent<Button>().onClick, hud.OnLeaveClicked);

        GameObject leave = Dialog(dialogs, "LeaveDialog", 1120, 500, "Rời trận này?", 62);
        Line(leave.transform, "Detail", "Tính là thua và bị trừ điểm hạng.", 40, 166, 1040, 36, Face.Body, Cream, TextAlignmentOptions.Center);
        ButtonPair(leave.transform, 80, 268, 960, 150, 50, ("StayButton", ButtonKind.Primary, "Ở lại", hud.OnBackToMatchClicked),
            ("LeaveButton", ButtonKind.Destructive, "Rời trận", hud.OnConfirmLeaveClicked));

        GameObject lost = Dialog(dialogs, "ReconnectDialog", 1120, 520, "Đang kết nối lại…", 176);
        Image wheel = Picture(lost.transform, "Spinner", "Ranked/T_UI_Spinner.png", 510, 60, 100, 100, GoldFill);
        Spin(Recenter(wheel.gameObject), -360f);
        TextMeshProUGUI lostDetail = Line(lost.transform, "Detail", "24 s left.", 40, 274, 1040, 36, Face.Body, Cream, TextAlignmentOptions.Center);
        ActionButton(lost.transform, "LeaveButton", ButtonKind.Secondary, "Rời trận", 44, 330, 340, 460, 140, hud.OnLeaveClicked);

        // Hai tấm này nằm sát bàn: không bắt chạm, để ngón tay kéo ngắm lướt qua không bị ngắt.
        middle.GetComponent<Image>().raycastTarget = note.GetComponent<Image>().raycastTarget = false;
        foreach (GameObject go in new[] { note, dim, menu, leave, lost }) go.SetActive(false);
        Wire(hud, ("canvas", hudCanvas.GetComponent<Canvas>()), ("topBar", safe), ("mine", mine), ("theirs", theirs),
            ("myScore", myScore), ("theirScore", theirScore), ("matchLine", line),
            ("note", note), ("noteSpinner", spinner.gameObject), ("noteTitle", noteTitle), ("noteDetail", noteDetail),
            ("dim", dim), ("menuDialog", menu), ("leaveDialog", leave), ("reconnectDialog", lost), ("reconnectDetail", lostDetail));

        RankedResultPanel result = BuildResult(root.transform);
        Wire(root.GetComponent<RankedMatch>(), ("hud", hud), ("result", result));
        return root;
    }

    /// <summary>Kéo dòng chữ theo bề rộng tấm, để code đổi lề trái bằng offsetMin.</summary>
    static TextMeshProUGUI Wide(TextMeshProUGUI label)
    {
        RectTransform rect = label.rectTransform;
        float y = rect.anchoredPosition.y, h = rect.sizeDelta.y, left = rect.anchoredPosition.x;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, y - h);
        rect.offsetMax = new Vector2(-40f, y);
        return label;
    }

    static PlayerPlate PlayerSide(Transform board, string name, bool left, float x)
    {
        const float w = 590;
        GameObject side = Node(board, name, typeof(PlayerPlate));
        At(side, x, 0, w, 200);
        GameObject plate = Node(side.transform, "Plate", typeof(CanvasGroup));
        At(plate, 0, 0, w, 150);
        GameObject glow = CreateSlicedImage(plate.transform, "Glow", LoadSprite("Ranked/T_UI_PlateGlow.png"));
        StretchFull((RectTransform)glow.transform);
        ((RectTransform)glow.transform).offsetMin = Vector2.one * -PlateGlow;
        ((RectTransform)glow.transform).offsetMax = Vector2.one * PlateGlow;
        GameObject wood = CreateSlicedImage(plate.transform, "Wood", LoadSprite("Plates/T_UI_Plate_Wood.png"));
        StretchFull((RectTransform)wood.transform);

        Transform t = plate.transform;
        PlayerAvatar avatar = Avatar(t, left ? 70 : w - 142, 31, 72);
        TextAlignmentOptions alignment = left ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
        // Người bên phải soi gương: ảnh ngoài cùng, chữ căn phải.
        Image ball = Picture(t, "Ball", "Coins/T_UI_BallLarge_White.png", left ? 158 : w - 194, 27, 36, 36);
        TextMeshProUGUI player = Shrink(Line(t, "Name", "Player", left ? 208 : 62, 24, 320, 36, Face.Title, Cream, alignment), 26);
        Image badge = Picture(t, "Rank", "Ranks/T_UI_Rank_Gold_III.png", left ? 160 : w - 191, 68, 31, 38);
        TextMeshProUGUI rank = Shrink(Line(t, "RankLine", "GOLD III · 1 268", left ? 208 : 62, 67, 320, 32, Face.Bold, Sub, alignment), 24);

        GameObject timer = Node(side.transform, "Timer");
        At(timer, 34, 150, w - 68, 40);
        GameObject track = CreateSlicedImage(timer.transform, "Track", LoadSprite("Pills/T_UI_Bar_Track.png"));
        track.GetComponent<Image>().pixelsPerUnitMultiplier = 1.8f;
        At(track, left ? 0 : 70, 11, w - 138, 18);
        GameObject area = Full(track.transform, "Area");
        ((RectTransform)area.transform).offsetMin = Vector2.one * 3f;
        ((RectTransform)area.transform).offsetMax = Vector2.one * -3f;
        GameObject fill = CreateSlicedImage(area.transform, "Fill", LoadSprite("Pills/T_UI_Bar_Fill.png"));
        fill.GetComponent<Image>().pixelsPerUnitMultiplier = 2.4f;
        fill.GetComponent<Image>().color = GoldFill;
        StretchFull((RectTransform)fill.transform);
        TextMeshProUGUI seconds = Line(timer.transform, "Seconds", "40", left ? w - 68 - 60 : 0, -1, 60, 34, Face.Bold, Cream, TextAlignmentOptions.Center);

        var script = side.GetComponent<PlayerPlate>();
        Wire(script, ("plate", plate.GetComponent<CanvasGroup>()), ("glow", glow.GetComponent<Image>()), ("avatar", avatar), ("playerName", player), ("rankLine", rank),
            ("ball", ball), ("badge", badge), ("whiteBall", LoadSprite("Coins/T_UI_BallLarge_White.png")),
            ("yellowBall", LoadSprite("Coins/T_UI_BallLarge_Yellow.png")), ("timer", timer), ("timerFill", (RectTransform)fill.transform), ("seconds", seconds));
        SetFloat(script, "emptyEdge", left ? 0f : 1f);
        foreach (Graphic graphic in side.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        return script;
    }

    static RankedResultPanel BuildResult(Transform root)
    {
        GameObject canvas = CreateCanvas("RankedResult");
        canvas.transform.SetParent(root, false);
        canvas.GetComponent<Canvas>().sortingOrder = 6;
        var script = canvas.AddComponent<RankedResultPanel>();
        GameObject panel = Full(canvas.transform, "Panel", typeof(Image));
        panel.GetComponent<Image>().color = ResultDim;
        Transform frame = Frame(panel.transform);

        const float x = 120, w = 1050, y = 250, right = x + w + 60;
        TextMeshProUGUI title = Line(frame, "Title", "Victory", 200, y - 222, 2000, 120, Face.Title, Color.white, TextAlignmentOptions.Center, true);
        PopOnEnable(Recenter(title.gameObject));
        TextMeshProUGUI subtitle = Line(frame, "Subtitle", "You reached 5 points first", 200, y - 72, 2000, 40, Face.Body, Cream, TextAlignmentOptions.Center);

        Transform left = Plate(frame, "Score", "Wine", x, y, w, 480).transform;
        PlayerAvatar myAvatar = Avatar(left, 125, 52, 130), theirAvatar = Avatar(left, w - 255, 52, 130);
        TextMeshProUGUI myName = Shrink(Line(left, "MyName", "You", 50, 196, 280, 42, Face.Title, Cream, TextAlignmentOptions.Center), 28);
        TextMeshProUGUI theirName = Shrink(Line(left, "TheirName", "Hai Dang", w - 330, 196, 280, 42, Face.Title, Cream, TextAlignmentOptions.Center), 28);
        TextMeshProUGUI score = Line(left, "Score", "5 : 3", 320, 62, w - 640, 120, Face.Title, PaleGold, TextAlignmentOptions.Center);
        GameObject divider = CreateImage(left, "Divider", new Color(Ring.r, Ring.g, Ring.b, 0.4f));
        At(divider, 70, 286, w - 140, 3);
        TextMeshProUGUI innings = Stat(left, 0, w, "Lượt cơ"), average = Stat(left, 1, w, "Trung bình"), best = Stat(left, 2, w, "Loạt dài nhất");

        GameObject rankPlate = Plate(frame, "Rank", "Wood", right, y, w, 480);
        RankedCard card = Card(rankPlate, w, 252);
        TextMeshProUGUI change = Line(rankPlate.transform, "Change", "+18", 700, 128, 250, 54, Face.Bold, Cream);

        ButtonPair(frame, RefWidth / 2f - 650, y + 525, 1300, 165, 52, ("BackButton", ButtonKind.Secondary, "Về Đấu hạng", script.OnBackClicked),
            ("NewMatchButton", ButtonKind.Primary, "Tìm trận mới", script.OnFindNewMatchClicked));

        Wire(script, ("panel", panel), ("title", title), ("subtitle", subtitle), ("goldGradient", GoldGradient),
            ("myAvatar", myAvatar), ("theirAvatar", theirAvatar), ("myName", myName), ("theirName", theirName), ("score", score),
            ("innings", innings), ("average", average), ("bestRun", best), ("card", card), ("change", change));
        panel.SetActive(false);
        return script;
    }

    static TextMeshProUGUI Stat(Transform parent, int column, float w, string label)
    {
        float x = 30 + column * (w - 380) / 2f;
        Line(parent, "Label" + column, label, x, 376, 320, 32, Face.Body, Sub, TextAlignmentOptions.Center);
        return Line(parent, "Stat" + column, "0", x, 310, 320, 56, Face.Title, PaleGold, TextAlignmentOptions.Center);
    }

    // ---------------------------------------------------------------- màn thăng hạng

    // Chữ, chùm sáng, nền. Vàng, Bạch Kim, Cao Thủ lấy ở prototype; ba hạng còn lại chọn theo màu lá cờ.
    static readonly (string tier, uint name, uint glow, uint backdrop)[] RankUpLooks =
    {
        ("Bronze", 0xF0B184, 0xD08A55, 0x24130A), ("Silver", 0xE2E8F0, 0xB4C2D4, 0x121A23), ("Gold", 0xFFCF6A, 0xF3C765, 0x2A1B07),
        ("Platinum", 0x8FE6C0, 0x4FCF9C, 0x07251A), ("Diamond", 0xA8ECFF, 0x5FA8F5, 0x081634), ("Master", 0xFFB37A, 0xFF5A2E, 0x2C0A07)
    };

    static Color Rgb(uint hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

    /// <summary><see cref="RankUpScreen"/> tự xếp chỗ theo từng kiểu lên bậc, ở đây chỉ tạo và nối.</summary>
    static GameObject BuildRankUp()
    {
        var root = new GameObject("RankUp", typeof(RankUpScreen));
        var script = root.GetComponent<RankUpScreen>();

        var rig = new GameObject("Rig").transform;
        rig.SetParent(root.transform, false);
        Camera view = CueRevealBuilder.AddCamera(rig);
        CueRevealBuilder.AddLightBurst(rig, out Renderer rays, out Renderer sparks);
        foreach (Transform t in rig.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CuePreview3D.PreviewLayer;

        GameObject canvas = CreateCanvas("Canvas");
        canvas.transform.SetParent(root.transform, false);
        canvas.GetComponent<Canvas>().sortingOrder = 100; // trên mọi màn khác, như màn mở cơ
        Image flash = Cover(canvas.transform, "Flash", new Color32(0xFF, 0xF6, 0xDC, 0));

        GameObject frame = Frame(canvas.transform).gameObject;
        TextMeshProUGUI[] title = Shadowed(frame.transform, "Title", "Rank up", true);
        RankBadge oldFlag = Flag(frame.transform, "OldFlag"), newFlag = Flag(frame.transform, "NewFlag");
        TextMeshProUGUI[] rankName = Shadowed(frame.transform, "RankName", "Gold II", false);

        GameObject details = Node(frame.transform, "Details", typeof(CanvasGroup));
        Center(details, 0, 2000, 45, 1f);
        TextMeshProUGUI rating = Line(details.transform, "Rating", "Rating 1 286", 0, 0, 100, 36, Face.Body, Cream);
        Image arrow = Picture(details.transform, "Arrow", "Icons/T_UI_Icon_Back.png", 0, 0, 38, 38, Cream);
        TextMeshProUGUI next = Line(details.transform, "NewRank", "Gold II", 0, 0, 100, 36, Face.Body, Cream);
        foreach (RectTransform part in new[] { rating.rectTransform, arrow.rectTransform, next.rectTransform })
        {
            part.anchorMin = part.anchorMax = new Vector2(0.5f, 0.5f);
            part.pivot = new Vector2(0f, 0.5f);
            part.anchoredPosition = Vector2.zero;
        }
        // Icon là mũi tên trái, quay lại quanh tâm thành mũi tên phải.
        arrow.rectTransform.pivot = Vector2.one * 0.5f;
        arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);

        GameObject reward = Plate(frame.transform, "Reward", "Wood", 0, 0, 940, 170);
        reward.AddComponent<CanvasGroup>();
        Center(reward, 0, 940, 170, 1f);
        TextMeshProUGUI rewardText = Shrink(Line(reward.transform, "Name", "New cue: Golden Era", 70, 27, 800, 38, Face.Title, Cream, TextAlignmentOptions.Center), 28);
        At(rewardText.gameObject, 70, 21, 800, 56); // cao hơn dòng chữ, để tự thu nhỏ chỉ khi tên quá dài
        Image cue = Picture(reward.transform, "Cue", "Icons/T_UI_Icon_Cues.png", 120, 84, 700, 44);

        TextMeshProUGUI hint = Line(frame.transform, "Hint", "Tap to continue", 200, 968, 2000, 34, Face.Body, Sub, TextAlignmentOptions.Center);

        Image fade = Cover(canvas.transform, "Fade", Color.clear);
        // Vùng chạm nằm trên cùng, phủ cả phần ngoài khung.
        GameObject tap = Full(canvas.transform, "TapArea", typeof(Image), typeof(Button));
        tap.GetComponent<Image>().color = Color.clear;
        tap.GetComponent<Button>().transition = Selectable.Transition.None;

        Wire(script, ("rig", rig), ("view", view), ("rays", rays), ("sparks", sparks), ("canvasRect", (RectTransform)canvas.transform),
            ("fade", fade), ("flash", flash), ("oldFlag", oldFlag), ("newFlag", newFlag), ("flagMaterial", FlagMaterial()),
            ("details", (RectTransform)details.transform), ("ratingText", rating), ("newRankText", next), ("arrow", arrow.rectTransform),
            ("reward", (RectTransform)reward.transform), ("rewardText", rewardText), ("rewardImage", cue), ("hint", hint),
            ("tapArea", tap.GetComponent<Button>()));
        WireArray(script, "title", title);
        WireArray(script, "rankName", rankName);

        var so = new SerializedObject(script);
        SerializedProperty looks = so.FindProperty("looks");
        looks.arraySize = RankUpLooks.Length;
        for (int i = 0; i < RankUpLooks.Length; i++)
        {
            SerializedProperty p = looks.GetArrayElementAtIndex(i);
            p.FindPropertyRelative("tier").stringValue = RankUpLooks[i].tier;
            p.FindPropertyRelative("name").colorValue = Rgb(RankUpLooks[i].name);
            p.FindPropertyRelative("glow").colorValue = Rgb(RankUpLooks[i].glow);
            p.FindPropertyRelative("backdrop").colorValue = Rgb(RankUpLooks[i].backdrop);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    static Image Cover(Transform parent, string name, Color color)
    {
        var image = Full(parent, name, typeof(Image)).GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>Neo giữa mép trên của khung. <paramref name="pivotY"/> 1 là mép trên, 0,5 là tâm.</summary>
    static void Center(GameObject go, float y, float w, float h, float pivotY)
    {
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, pivotY);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(0f, -y);
    }

    /// <summary>Lá cờ cao 330, gốc ở tâm để phóng to thu nhỏ.</summary>
    static RankBadge Flag(Transform parent, string name)
    {
        RankBadge badge = Badge(parent, 0, 0, 330);
        badge.name = name;
        badge.gameObject.AddComponent<CanvasGroup>();
        Center(badge.gameObject, 0, badge.GetComponent<RectTransform>().sizeDelta.x, 330, 0.5f);
        return badge;
    }

    /// <summary>Chữ tiêu đề có bóng cứng bên dưới như prototype. Trả về bóng rồi tới chữ.</summary>
    static TextMeshProUGUI[] Shadowed(Transform parent, string name, string text, bool gold)
    {
        GameObject group = Node(parent, name, typeof(CanvasGroup));
        Center(group, 0, 2000, 100, 0.5f);
        var labels = new TextMeshProUGUI[2];
        for (int i = 0; i < 2; i++)
        {
            labels[i] = Line(group.transform, i == 0 ? "Shadow" : "Text", text, 0, 0, 2000, 88, Face.Title, i == 0 ? (Color)new Color32(0x1A, 0x05, 0x08, 255) : Color.white,
                TextAlignmentOptions.Center, gold && i == 1);
            StretchFull(labels[i].rectTransform);
        }
        labels[0].rectTransform.anchoredPosition = new Vector2(0f, -5f);
        return labels;
    }

    static Material FlagMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(FlagMaterialPath);
        if (material != null) return material;
        material = new Material(Shader.Find("Carom/UI/RankFlag"));
        AssetDatabase.CreateAsset(material, FlagMaterialPath);
        return material;
    }

    // ---------------------------------------------------------------- scene Menu

    /// <summary>Sửa tại chỗ scene Menu: bỏ nút và màn Ranked cũ (nếu có), gắn lại và lưu.</summary>
    public static void AddToMenuScene()
    {
        var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        GameObject canvas = GameObject.Find("Canvas"), safeArea = GameObject.Find("Canvas/SafeArea");
        var controller = Object.FindAnyObjectByType<MenuController>();
        if (canvas == null || safeArea == null || controller == null)
        {
            Debug.LogError("Scene Menu thiếu Canvas, Canvas/SafeArea hoặc MenuController. Chạy Carom/Dựng scene Menu trước.");
            return;
        }
        Attach(canvas.transform, safeArea, controller);
        SaveUiScene(scene, MenuScenePath);
    }

    /// <summary>Gọi sau khi các nút khác của Menu đã có.</summary>
    public static void Attach(Transform canvas, GameObject menuSafeArea, MenuController controller)
    {
        Transform safe = menuSafeArea.transform;
        var daily = (RectTransform)safe.Find("DailyPuzzleButton");
        var solve = (RectTransform)safe.Find("SolvePuzzlesButton");
        var lessons = (RectTransform)safe.Find("LessonsButton");
        var cues = (RectTransform)safe.Find("CuesButton");
        foreach (Transform old in new[] { safe.Find(ButtonName), safe.Find(LayoutName), canvas.Find(PanelName), solve.Find(PuzzlesDetailName) })
            if (old != null) Object.DestroyImmediate(old.gameObject);

        // Màn Ranked, trước lớp Cài đặt để Cài đặt vẫn nằm trên.
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPrefabPath);
        var panelGO = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
        var panel = panelGO.GetComponent<RankedPanel>();
        WireArray(panel, "hideWhileOpen", new Object[] { menuSafeArea });
        Wire(controller, ("rankedPanel", panel));

        // Nút Ranked: tấm đỏ lớn nhất, trên cùng.
        Button click = CreateActionButton(safe, ButtonName, ButtonKind.Velvet, "", 64, out RectTransform buttonRect);
        GameObject button = buttonRect.gameObject;
        // Bố cục riêng (cờ rank, điểm) nên dùng dòng chữ của mình thay cho chữ giữa nút của prefab.
        buttonRect.Find("Title").gameObject.SetActive(false);
        PlaceAt((RectTransform)button.transform, 1480, 80, 800, 280);
        button.transform.SetSiblingIndex(daily.GetSiblingIndex());
        UnityEventTools.AddPersistentListener(click.onClick, controller.OnRankedClicked);
        At(CreateCoinBadge(button.transform, "Icon", LoadSprite("Coins/T_UI_Coin_White.png"), LoadSprite("Icons/T_UI_Icon_Ranked.png"), DarkOnGold, 140), 50, 62, 140, 140);
        Line(button.transform, "RankedTitle", "Đấu hạng", 220, 74, 380, 64, Face.Title, Color.white, TextAlignmentOptions.Left, true);
        Line(button.transform, "Detail", "PVP · 1 VS 1", 220, 156, 380, 34, Face.Bold, Sub);
        RankBadge badge = Badge(button.transform, 596, 13, 143);
        TextMeshProUGUI rankName = Shrink(Line(button.transform, "Rank", "GOLD III", 556, 155, 200, 30, Face.Bold, Cream, TextAlignmentOptions.Center), 24);
        TextMeshProUGUI rating = Line(button.transform, "Rating", "1 268", 556, 193, 200, 31, Face.Body, Sub, TextAlignmentOptions.Center);

        TextMeshProUGUI puzzlesDetail = CreateTMPText(solve, PuzzlesDetailName, "0 / 50", BodyFontBold, 30, BronzeBright, TextAlignmentOptions.CaplineLeft);
        puzzlesDetail.raycastTarget = false;
        puzzlesDetail.textWrappingMode = TextWrappingModes.NoWrap;

        GameObject layoutGO = Node(safe, LayoutName);
        var layout = layoutGO.AddComponent<MenuRankedLayout>();
        var dailyDetail = (RectTransform)daily.Find("Detail");
        var share = (RectTransform)daily.Find("ShareButton");
        var lessonsDetail = (RectTransform)lessons.Find("LessonsDetail");
        var cuesDetail = (RectTransform)cues.Find("CuesDetail");

        // Bố cục có nút Ranked. Ghi vào MenuRankedLayout, trong scene các nút vẫn ở chỗ cũ.
        var placements = new List<MenuRankedLayout.Placement>
        {
            RowButton(daily, 1480, 385, 800), RowButton(solve, 1480, 580, 390), RowButton(lessons, 1890, 580, 390), RowButton(cues, 1480, 775, 640),
            Icon(daily), Icon(solve), Icon(lessons), Icon(cues),
            TextLine((RectTransform)daily.Find("Title"), 160, 160, 27, 56), TextLine(dailyDetail, 160, 160, -30, 44),
            TextLine((RectTransform)solve.Find("Title"), 152, 30, 27, 56), TextLine((RectTransform)puzzlesDetail.transform, 152, 30, -30, 44),
            TextLine((RectTransform)lessons.Find("Title"), 152, 30, 27, 56), TextLine(lessonsDetail, 152, 30, -30, 44),
            TextLine((RectTransform)cues.Find("Title"), 160, 40, 27, 56), TextLine(cuesDetail, 160, 40, -30, 44),
            new MenuRankedLayout.Placement
            {
                rect = share, anchorMin = new Vector2(1f, 0.5f), anchorMax = new Vector2(1f, 0.5f), pivot = new Vector2(1f, 0.5f),
                position = new Vector2(-36f, PlateFaceOffsetY), size = share.sizeDelta
            },
            Moved((RectTransform)safe.Find("SettingsButton"), 2146, 796, IconCircleSize, IconCircleSize)
        };

        Wire(layout, ("rankedButton", button), ("badge", badge), ("rankName", rankName), ("rating", rating),
            ("dailyPlate", daily.GetComponent<Image>()), ("woodPlate", LoadSprite("Plates/T_UI_Button_Secondary.png")),
            ("dailyTitle", daily.Find("Title").GetComponent<TextMeshProUGUI>()), ("puzzlesDetail", puzzlesDetail),
            ("puzzles", Object.FindAnyObjectByType<PuzzleSelectPanel>(FindObjectsInactive.Include)));
        WireArray(layout, "smallDetails", new Object[] { lessonsDetail.GetComponent<TextMeshProUGUI>(), cuesDetail.GetComponent<TextMeshProUGUI>() });
        var so = new SerializedObject(layout);
        so.FindProperty("dailyTitleColor").colorValue = IvoryText;
        SerializedProperty list = so.FindProperty("placements");
        list.arraySize = placements.Count;
        for (int i = 0; i < placements.Count; i++)
        {
            SerializedProperty p = list.GetArrayElementAtIndex(i);
            p.FindPropertyRelative("rect").objectReferenceValue = placements[i].rect;
            p.FindPropertyRelative("anchorMin").vector2Value = placements[i].anchorMin;
            p.FindPropertyRelative("anchorMax").vector2Value = placements[i].anchorMax;
            p.FindPropertyRelative("pivot").vector2Value = placements[i].pivot;
            p.FindPropertyRelative("position").vector2Value = placements[i].position;
            p.FindPropertyRelative("size").vector2Value = placements[i].size;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        puzzlesDetail.gameObject.SetActive(false);
        button.SetActive(false);
    }

    static MenuRankedLayout.Placement RowButton(RectTransform rect, float x, float y, float w) => Moved(rect, x, y, w, 170);

    static MenuRankedLayout.Placement Moved(RectTransform rect, float x, float y, float w, float h) => new MenuRankedLayout.Placement
    {
        rect = rect, anchorMin = Vector2.one * 0.5f, anchorMax = Vector2.one * 0.5f, pivot = rect.pivot,
        position = ToAnchoredPos(x, y, w, h), size = new Vector2(w, h)
    };

    static MenuRankedLayout.Placement Icon(RectTransform button) => new MenuRankedLayout.Placement
    {
        rect = (RectTransform)button.Find("Icon"), anchorMin = new Vector2(0f, 0.5f), anchorMax = new Vector2(0f, 0.5f), pivot = new Vector2(0f, 0.5f),
        position = new Vector2(44f, PlateFaceOffsetY), size = Vector2.one * 90f
    };

    /// <summary>Dòng chữ trong nút: lề trái, lề phải, tâm dòng cách tâm mặt tấm <paramref name="y"/>.</summary>
    static MenuRankedLayout.Placement TextLine(RectTransform rect, float left, float right, float y, float h) => new MenuRankedLayout.Placement
    {
        rect = rect, anchorMin = new Vector2(0f, 0.5f), anchorMax = new Vector2(1f, 0.5f), pivot = Vector2.one * 0.5f,
        position = new Vector2((left - right) / 2f, PlateFaceOffsetY + y), size = new Vector2(-left - right, h)
    };
}
