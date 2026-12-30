using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng giao diện trong trận (task 53) vào Canvas có sẵn của scene CaromTable, theo
/// docs/menu-ui.md mục 5 và prototype docs/menu-ui/prototype/anh/TranNgam.webp. Giữ nguyên
/// GameObject Canvas (lớp phủ Cài đặt đang trỏ tới nó), chỉ thay toàn bộ nội dung bên trong.
///
/// Chạy từ menu Carom/Dựng giao diện trong trận. Chạy lại nhiều lần an toàn.
/// </summary>
public static class ShotHudBuilder
{
    const string TableScenePath = "Assets/App/Scenes/CaromTable.unity";

    // Cột điều khiển: neo mép phải, căn giữa theo chiều dọc, màn thấp thì ControlColumnPlacement đẩy xuống.
    const float ColumnWidth = 200f, ColumnHeight = PowerBarHeight + SpinBallGap + SpinBallRestSize;
    const float PowerBarWidth = 115f, PowerBarHeight = 690f, PowerCueTop = 62f, PowerTravel = 480f;
    /// <summary>Lề phải tối thiểu của cột, nhỏ hơn lề chung 120. Máy báo tai thỏ thì vẫn né.</summary>
    const float ColumnRightMargin = 40f;
    // Quả bi chọn điểm chạm rộng bằng thanh lực. Đang giữ tay thì phóng to, vừa đủ để không
    // tràn khỏi mép phải màn hình.
    const float SpinBallSize = 265f, SpinBallRestSize = PowerBarWidth, SpinBallGap = 40f;
    const float SpinBallPressedSize = PowerBarWidth + 2f * ColumnRightMargin - 5f;
    // Hai bi xem trước: nhô lên trên khung cột 30 để mép trên cách màn hình 20.
    const float PreviewBallSize = 150f, PreviewRise = 30f, PreviewGap = 15f;

    // Hàng trên cùng (trong SafeArea, gốc trái trên): Tạm dừng, Âm thanh, tên thế, rồi thẻ đề bài
    // / kết quả của task 21 kéo dài tới sát khung xem hai bi.
    const float PuzzleInfoLeft = 2 * (CoinSize + CoinGap) + 20f, PuzzleInfoWidth = 380f;
    /// <summary>Mép trái thẻ đề bài / kết quả (task 21), tính từ mép trái SafeArea.</summary>
    internal const float TopCardLeft = PuzzleInfoLeft + PuzzleInfoWidth + 20f;
    /// <summary>Chừa bên phải thẻ cho khung xem hai bi: khung rộng 2 bi, lệch 80 so với lề SafeArea, cách 40.</summary>
    internal const float TopCardRightReserve = 2f * PreviewBallSize - 80f + 40f;
    internal const float TopCardHeight = CoinSize;
    const float CoinSize = 140f, CoinGap = 20f;
    /// <summary>Dòng số lượt dưới tên thế (task 21).</summary>
    const float TriesLineHeight = 50f;
    /// <summary>Tâm quả bi chọn điểm chạm và thanh lực, tính từ mép phải cột.</summary>
    const float ColumnCenterFromRight = PowerBarWidth / 2f;

    const string CameraAreaName = "CameraSafeArea";

    [MenuItem("Carom/Dựng giao diện trong trận")]
    static void BuildShotHud()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    /// <summary>Chỉ dựng lại nút đổi góc camera và nút xoay cơ chậm, không đụng phần còn lại của giao diện.</summary>
    [MenuItem("Carom/Dựng nút camera và xoay cơ chậm")]
    static void BuildCameraButton()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(TableScenePath, OpenSceneMode.Single);
        Transform canvas = GameObject.Find("Canvas").transform;
        Transform old = canvas.Find(CameraAreaName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        SetReferences(canvas.GetComponent<ShotHud>(), ("cameraControls", CreateCameraButton(canvas, out CanvasGroup slowAim)), ("slowAimControl", slowAim));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, TableScenePath);
    }

    /// <summary>Nút đổi góc camera dưới nút Tạm dừng, rồi tới nút xoay cơ chậm. Khung riêng vì trận Ranked ẩn hàng nút trên cùng.</summary>
    static CanvasGroup CreateCameraButton(Transform canvas, out CanvasGroup slowAim)
    {
        var area = new GameObject(CameraAreaName, typeof(RectTransform), typeof(SafeArea), typeof(CanvasGroup));
        area.transform.SetParent(canvas, false);
        // Ngay trên SafeArea, dưới cột điều khiển và chữ khen.
        area.transform.SetSiblingIndex(1);
        StretchFull(area.GetComponent<RectTransform>());

        GameObject go = CreateCoinButton(area.transform, "CameraButton", LoadSprite("Coins/T_UI_Coin_Wine.png"),
            LoadSprite("Icons/T_UI_Icon_ViewTop.png"), CreamOnWine, CoinSize, out Button button);
        PlaceTopLeft(go, 0);
        go.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -(CoinSize + CoinGap));
        var shotCamera = Object.FindAnyObjectByType<ShotCamera>();
        var view = go.AddComponent<CameraViewButton>();
        SetReferences(view, ("shotCamera", shotCamera), ("icon", go.transform.Find("Icon").GetComponent<Image>()),
            ("topIcon", LoadSprite("Icons/T_UI_Icon_ViewTop.png")), ("tiltedIcon", LoadSprite("Icons/T_UI_Icon_ViewTilted.png")));
        UnityEventTools.AddPersistentListener(button.onClick, shotCamera.ToggleView);
        slowAim = CreateSlowAimButton(area.transform);
        return area.GetComponent<CanvasGroup>();
    }

    // Cách nút camera xa hơn CoinGap để không bấm nhầm, nhưng chưa thấp tới chỗ góc bàn loe ra ở góc nghiêng.
    const float SlowAimTop = 2 * (CoinSize + CoinGap) + 50f;

    static CanvasGroup CreateSlowAimButton(Transform area)
    {
        var root = new GameObject("SlowAim", typeof(RectTransform), typeof(CanvasGroup));
        root.transform.SetParent(area, false);
        PlaceTopLeft(root, 0);
        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(CoinSize, CoinSize);
        rect.anchoredPosition = new Vector2(0f, -SlowAimTop);

        var halo = new GameObject("Halo", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        halo.transform.SetParent(root.transform, false);
        StretchFull(halo.rectTransform);
        halo.sprite = LoadSprite("Coins/T_UI_Coin_Gold.png");
        halo.raycastTarget = false;
        halo.enabled = false;

        Sprite wine = LoadSprite("Coins/T_UI_Coin_Wine.png");
        GameObject go = CreateCoinButton(root.transform, "SlowAimButton", wine, LoadSprite("Icons/T_UI_Icon_SlowAim.png"),
            CreamOnWine, CoinSize, out Button button);
        PlaceTopLeft(go, 0);
        var view = go.AddComponent<SlowAimButton>();
        SetReferences(view, ("aim", Object.FindAnyObjectByType<AimController>()), ("coin", go.GetComponent<Image>()),
            ("icon", go.transform.Find("Icon").GetComponent<Image>()), ("halo", halo),
            ("offCoin", wine), ("onCoin", LoadSprite("Coins/T_UI_Coin_Gold.png")));
        var so = new SerializedObject(view);
        so.FindProperty("offIconColor").colorValue = CreamOnWine;
        so.FindProperty("onIconColor").colorValue = DarkOnGold;
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddPersistentListener(button.onClick, view.Toggle);
        return root.GetComponent<CanvasGroup>();
    }

    internal static void Build()
    {
        var scene = EditorSceneManager.OpenScene(TableScenePath, OpenSceneMode.Single);

        GameObject canvasGO = GameObject.Find("Canvas");
        var aim = Object.FindAnyObjectByType<AimController>();
        var shotPlayer = Object.FindAnyObjectByType<ShotPlayer>();
        var collisionSound = Object.FindAnyObjectByType<CollisionSoundPlayer>();
        var pauseOverlay = Object.FindAnyObjectByType<PauseOverlay>();
        var cameraFit = Object.FindAnyObjectByType<TableCameraFit>();
        var session = Object.FindAnyObjectByType<PuzzleSession>();

        for (int i = canvasGO.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(canvasGO.transform.GetChild(i).gameObject);
        SetUpCanvasScaler(canvasGO.GetComponent<CanvasScaler>());

        var safeAreaGO = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeArea));
        safeAreaGO.transform.SetParent(canvasGO.transform, false);
        var safeArea = safeAreaGO.GetComponent<RectTransform>();
        StretchFull(safeArea);
        var topBar = safeAreaGO.AddComponent<CanvasGroup>();

        // Góc trái trên: Tạm dừng, Âm thanh, rồi tên thế. Ít bấm nên để xa ngón cái.
        GameObject pauseGO = CreateCoinButton(safeArea, "PauseButton", LoadSprite("Coins/T_UI_Coin_Wine.png"),
            LoadSprite("Icons/T_UI_Icon_Settings.png"), CreamOnWine, CoinSize, out Button pauseButton);
        PlaceTopLeft(pauseGO, 0);
        UnityEventTools.AddPersistentListener(pauseButton.onClick, pauseOverlay.Open);

        Toggle soundToggle = CreateCoinToggle(safeArea, "SoundToggle", "Icons/T_UI_Icon_Sound.png", "Icons/T_UI_Icon_SoundOff.png");
        PlaceTopLeft(soundToggle.gameObject, 1);
        UnityEventTools.AddPersistentListener(soundToggle.onValueChanged, collisionSound.SetEnabled);

        GameObject puzzleInfo = CreatePuzzleInfo(safeArea, out TextMeshProUGUI puzzleName, out TextMeshProUGUI triesText, out Image cueBallIcon);
        PuzzleResultBuilder.Create(safeArea, session, shotPlayer);

        RectTransform columnArea = CreateColumnArea(safeArea);
        var columnGO = new GameObject("ControlColumn", typeof(RectTransform));
        columnGO.transform.SetParent(columnArea, false);
        var column = columnGO.GetComponent<RectTransform>();
        column.anchorMin = column.anchorMax = column.pivot = new Vector2(1f, 0.5f);
        column.sizeDelta = new Vector2(ColumnWidth, ColumnHeight);
        column.anchoredPosition = Vector2.zero;
        var placement = columnArea.gameObject.AddComponent<ControlColumnPlacement>();
        var placementSO = new SerializedObject(placement);
        placementSO.FindProperty("column").objectReferenceValue = column;
        placementSO.FindProperty("topReserved").floatValue = PreviewBallSize - PreviewRise + PreviewGap;
        placementSO.ApplyModifiedPropertiesWithoutUndo();

        PowerPullBar powerBar = CreatePowerBar(column);
        ContactPointPicker picker = CreateSpinBall(column); // sau thanh lực: lúc phóng to thì nằm trên

        ContactPreview preview = CreateContactPreview(columnArea);

        var hud = canvasGO.GetComponent<ShotHud>();
        if (hud == null) hud = canvasGO.AddComponent<ShotHud>();
        SetReferences(hud,
            ("shotPlayer", shotPlayer), ("pauseOverlay", pauseOverlay),
            ("collisionSound", collisionSound), ("session", session), ("topBar", topBar),
            ("aimControls", columnArea.GetComponent<CanvasGroup>()),
            ("soundToggle", soundToggle), ("puzzleInfo", puzzleInfo),
            ("puzzleName", puzzleName), ("triesText", triesText), ("cueBallIcon", cueBallIcon),
            ("cameraControls", CreateCameraButton(canvasGO.transform, out CanvasGroup slowAim)), ("slowAimControl", slowAim),
            ("whiteBallSprite", LoadSprite("Coins/T_UI_Ball_White.png")),
            ("yellowBallSprite", LoadSprite("Coins/T_UI_Ball_Yellow.png")));

        SetReferences(aim, ("powerBar", powerBar), ("contactPicker", picker), ("aimLine", CreateAimLine()),
            ("contactPreview", preview));
        SetBalls(aim, "Ball_White", "Ball_Yellow", "Ball_Red"); // đúng thứ tự BallId
        SetReferences(cameraFit, ("controlColumn", powerBar.GetComponent<RectTransform>()));
        // ShotHud đặt trạng thái nút Âm thanh.
        SetReferences(collisionSound, ("uiToggle", null));

        // Chữ khen sau cú ăn điểm (task 60): con cuối của Canvas nên vẽ trên cả cột nút.
        ShotPraiseBuilder.Create(canvasGO.transform, session, shotPlayer, collisionSound);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, TableScenePath);
        Debug.Log("Đã dựng giao diện trong trận ở " + TableScenePath + ".");
    }

    static void SetUpCanvasScaler(CanvasScaler scaler)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    /// <summary>Khung phủ màn hình có lề phải hẹp, chứa mọi thứ chỉ hiện lúc đang ngắm.</summary>
    static RectTransform CreateColumnArea(RectTransform safeArea)
    {
        var go = new GameObject("ColumnSafeArea", typeof(RectTransform), typeof(SafeArea), typeof(CanvasGroup));
        go.transform.SetParent(safeArea.parent, false);
        var so = new SerializedObject(go.GetComponent<SafeArea>());
        so.FindProperty("minRight").floatValue = ColumnRightMargin;
        so.FindProperty("minTop").floatValue = 50f; // bằng lề dưới, để cột nằm đúng giữa màn hình
        so.ApplyModifiedPropertiesWithoutUndo();
        var rect = go.GetComponent<RectTransform>();
        StretchFull(rect);
        return rect;
    }

    static void PlaceTopLeft(GameObject go, int index)
    {
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(index * (CoinSize + CoinGap), 0f);
    }

    static Toggle CreateCoinToggle(Transform parent, string name, string onIconPath, string offIconPath)
    {
        GameObject go = CreateCoinBadge(parent, name, LoadSprite("Coins/T_UI_Coin_Wine.png"), LoadSprite(onIconPath), CreamOnWine, CoinSize);
        var coin = go.GetComponent<Image>();
        var toggle = go.AddComponent<Toggle>();
        toggle.targetGraphic = coin;
        toggle.transition = Selectable.Transition.None; // CoinToggleVisual tự vẽ theo trạng thái
        toggle.isOn = true;

        var visual = go.AddComponent<CoinToggleVisual>();
        SetReferences(visual, ("coin", coin), ("icon", go.transform.Find("Icon").GetComponent<Image>()),
            ("onIcon", LoadSprite(onIconPath)), ("offIcon", LoadSprite(offIconPath)));
        var so = new SerializedObject(visual);
        so.FindProperty("iconColor").colorValue = CreamOnWine;
        so.ApplyModifiedPropertiesWithoutUndo();
        return toggle;
    }

    /// <summary>Tên thế, màu bi cái và số lượt còn lại (task 21), chỉ để đọc.</summary>
    static GameObject CreatePuzzleInfo(Transform parent, out TextMeshProUGUI puzzleName, out TextMeshProUGUI triesText, out Image cueBallIcon)
    {
        var go = new GameObject("PuzzleInfo", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(PuzzleInfoWidth, CoinSize);
        rect.anchoredPosition = new Vector2(PuzzleInfoLeft, 0f);

        cueBallIcon = CreateImage(go.transform, "CueBall", Color.white).GetComponent<Image>();
        cueBallIcon.sprite = LoadSprite("Coins/T_UI_Ball_White.png");
        cueBallIcon.raycastTarget = false;
        RectTransform iconRect = cueBallIcon.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.sizeDelta = new Vector2(56, 56);
        iconRect.anchoredPosition = new Vector2(0f, TriesLineHeight / 2f);

        puzzleName = CreateTMPText(go.transform, "Name", "Puzzle", TitleFont, 44, Color.white, TextAlignmentOptions.CaplineLeft);
        ApplyGoldGradient(puzzleName);
        puzzleName.raycastTarget = false;
        puzzleName.textWrappingMode = TextWrappingModes.NoWrap;
        puzzleName.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform nameRect = puzzleName.rectTransform;
        StretchFull(nameRect);
        nameRect.offsetMin = new Vector2(76, TriesLineHeight);

        // PuzzleSession điền chữ lúc chạy, nên không gắn bản dịch cố định.
        triesText = CreateTMPText(go.transform, "Tries", "", BodyFontBold, 30, BronzeBright, TextAlignmentOptions.TopLeft);
        triesText.raycastTarget = false;
        triesText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform triesRect = triesText.rectTransform;
        triesRect.anchorMin = Vector2.zero;
        triesRect.anchorMax = new Vector2(1f, 0f);
        triesRect.offsetMin = new Vector2(76, 0f);
        triesRect.offsetMax = new Vector2(0f, TriesLineHeight);
        return go;
    }

    static ContactPointPicker CreateSpinBall(Transform column)
    {
        GameObject ball = CreateImage(column, "ContactPoint", Color.white);
        ball.GetComponent<Image>().sprite = LoadSprite("Coins/T_UI_Spin_Ball.png");
        var rect = ball.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.sizeDelta = new Vector2(SpinBallSize, SpinBallSize);
        rect.anchoredPosition = new Vector2(-ColumnCenterFromRight, -SpinBallRestSize / 2f);
        const float restScale = SpinBallRestSize / SpinBallSize;
        rect.localScale = new Vector3(restScale, restScale, 1f);

        // Vùng nhận ngón tay tách riêng, tâm trùng tâm bi, vì ContactPointPicker đo từ pivot.
        GameObject area = CreateImage(ball.transform, "TouchArea", Color.clear);
        StretchFull(area.GetComponent<RectTransform>());
        area.GetComponent<Image>().raycastPadding = Vector4.one * -90f; // nới vùng chạm quanh bi nhỏ
        var picker = area.AddComponent<ContactPointPicker>();

        GameObject dot = CreateImage(area.transform, "Dot", Color.white);
        dot.GetComponent<Image>().sprite = LoadSprite("Coins/T_UI_Ball_Red.png");
        dot.GetComponent<Image>().raycastTarget = false;
        var dotRect = dot.GetComponent<RectTransform>();
        dotRect.sizeDelta = new Vector2(36, 36);

        var so = new SerializedObject(picker);
        so.FindProperty("handle").objectReferenceValue = dotRect;
        so.FindProperty("ball").objectReferenceValue = rect;
        so.FindProperty("restScale").floatValue = restScale;
        so.FindProperty("pressedScale").floatValue = SpinBallPressedSize / SpinBallSize;
        so.FindProperty("radiusPixels").floatValue = 61f; // vòng nét đứt trên sprite: 0,5 bán kính bi
        so.ApplyModifiedPropertiesWithoutUndo();
        return picker;
    }

    /// <summary>Khung xem hai bi lúc chạm, sát góc phải trên, không có nền.</summary>
    static ContactPreview CreateContactPreview(Transform area)
    {
        var go = new GameObject("ContactPreview", typeof(RectTransform));
        go.transform.SetParent(area, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(2f * PreviewBallSize, PreviewBallSize);
        rect.anchoredPosition = new Vector2(0f, PreviewRise);

        var panel = new GameObject("Balls", typeof(RectTransform));
        panel.transform.SetParent(go.transform, false);
        StretchFull(panel.GetComponent<RectTransform>());

        Image target = CreatePreviewBall(panel.transform, "TargetBall", "Coins/T_UI_BallLarge_Red.png", 1f);
        Image cue = CreatePreviewBall(panel.transform, "CueBall", "Coins/T_UI_BallLarge_White.png", 0.7f);

        var preview = go.AddComponent<ContactPreview>();
        SetReferences(preview, ("panel", panel), ("targetBall", target), ("cueBall", cue));
        var so = new SerializedObject(preview);
        SerializedProperty sprites = so.FindProperty("ballSprites");
        string[] names = { "White", "Yellow", "Red" }; // đúng thứ tự BallId
        sprites.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++)
            sprites.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite("Coins/T_UI_BallLarge_" + names[i] + ".png");
        so.ApplyModifiedPropertiesWithoutUndo();
        return preview;
    }

    static Image CreatePreviewBall(Transform parent, string name, string spritePath, float alpha)
    {
        var image = CreateImage(parent, name, new Color(1f, 1f, 1f, alpha)).GetComponent<Image>();
        image.sprite = LoadSprite(spritePath);
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(PreviewBallSize, PreviewBallSize);
        return image;
    }

    static PowerPullBar CreatePowerBar(Transform column)
    {
        GameObject bar = CreateSlicedImage(column, "PowerBar", LoadSprite("Pills/T_UI_Power_Track.png"));
        var rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(PowerBarWidth, PowerBarHeight);
        rect.anchoredPosition = new Vector2(-ColumnCenterFromRight, 0f);
        // Nới vùng chạm: trái, dưới, phải, trên (số âm là rộng ra).
        bar.GetComponent<Image>().raycastPadding = new Vector4(-8f, 0f, -70f, 0f);
        var pull = bar.AddComponent<PowerPullBar>();

        var window = new GameObject("Window", typeof(RectTransform), typeof(RectMask2D));
        window.transform.SetParent(bar.transform, false);
        var windowRect = window.GetComponent<RectTransform>();
        StretchFull(windowRect);
        windowRect.offsetMin = new Vector2(9, 9);
        windowRect.offsetMax = new Vector2(-9, -9);

        // Vạch 25, 50, 75, 100%: đầu cơ tới vạch nào thì lực là chừng đó.
        for (int i = 1; i <= 4; i++)
        {
            GameObject tick = CreateImage(window.transform, "Tick" + i * 25, new Color(GoldFill.r, GoldFill.g, GoldFill.b, 0.45f));
            tick.GetComponent<Image>().raycastTarget = false;
            var tickRect = tick.GetComponent<RectTransform>();
            tickRect.anchorMin = new Vector2(0f, 1f);
            tickRect.anchorMax = Vector2.one;
            tickRect.sizeDelta = new Vector2(-16, 3);
            tickRect.anchoredPosition = new Vector2(0, -PowerCueTop - PowerTravel * i / 4f);
        }

        GameObject cue = CreateImage(window.transform, "Cue", Color.white);
        cue.GetComponent<Image>().sprite = LoadSprite("Pills/T_UI_Power_Cue.png");
        cue.GetComponent<Image>().raycastTarget = false;
        var cueRect = cue.GetComponent<RectTransform>();
        cueRect.anchorMin = cueRect.anchorMax = cueRect.pivot = new Vector2(0.5f, 1f);
        cueRect.sizeDelta = new Vector2(30, 830);
        cueRect.anchoredPosition = new Vector2(0, -PowerCueTop);

        // Số % ở đầu thanh. Đầu cơ lúc nghỉ nằm dưới chỗ này nên không đè lên số.
        TextMeshProUGUI percent = CreateTMPText(window.transform, "Percent", "100%", BodyFontBold, 28, GoldFill);
        percent.raycastTarget = false;
        percent.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform percentRect = percent.rectTransform;
        percentRect.anchorMin = new Vector2(0f, 1f);
        percentRect.anchorMax = percentRect.pivot = Vector2.one;
        percentRect.sizeDelta = new Vector2(0, 44);
        percentRect.anchoredPosition = new Vector2(0, -10);
        percent.enabled = false;

        var so = new SerializedObject(pull);
        so.FindProperty("cue").objectReferenceValue = cueRect;
        so.FindProperty("travel").floatValue = PowerTravel;
        so.FindProperty("percentLabel").objectReferenceValue = percent;
        so.ApplyModifiedPropertiesWithoutUndo();
        return pull;
    }

    /// <summary>Vạch ngắm trên mặt vải, mờ dần về phía xa.</summary>
    static LineRenderer CreateAimLine()
    {
        GameObject old = GameObject.Find("AimLine");
        if (old != null) Object.DestroyImmediate(old);

        var line = new GameObject("AimLine", typeof(LineRenderer)).GetComponent<LineRenderer>();
        line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat");
        line.positionCount = 2;
        line.widthMultiplier = 0.008f;
        line.startColor = new Color(1f, 1f, 1f, 0.8f);
        line.endColor = new Color(1f, 1f, 1f, 0.35f);
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    static void SetBalls(AimController aim, params string[] names)
    {
        var so = new SerializedObject(aim);
        SerializedProperty balls = so.FindProperty("balls");
        balls.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++)
            balls.GetArrayElementAtIndex(i).objectReferenceValue = GameObject.Find("Balls/" + names[i]).transform;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetReferences(Object target, params (string field, Object value)[] values)
    {
        var so = new SerializedObject(target);
        foreach ((string field, Object value) in values) so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
