using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng scene Menu và Loading (task 49) theo docs/menu-ui.md: toạ độ nút lấy đúng từ bảng trong
/// tài liệu đó, quy đổi sang anchoredPosition của Canvas Scaler (Scale With Screen Size,
/// 2400 x 1080, Expand). Bố cục giữ nguyên theo bảng; màu, icon, font theo prototype task 48
/// (docs/menu-ui-style.md). Màn Cây cơ dựng ở CueSelectBuilder; màn Ranked ở RankedUiBuilder.
///
/// Chạy từ menu Carom/Dựng scene Menu (và .../Dựng scene Loading), rồi mở scene lên kiểm tra
/// lại bằng mắt trong Editor trước khi lưu thêm nếu có chỉnh tay.
/// </summary>
public static class MenuSceneBuilder
{
    const string MenuScenePath = "Assets/App/Scenes/Menu.unity";
    const string LoadingScenePath = "Assets/App/Scenes/Loading.unity";
    const string TableScenePath = "Assets/App/Scenes/CaromTable.unity";

    [MenuItem("Carom/Dựng scene Menu")]
    static void BuildMenuScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Nền là phòng bida 3D thật, không phải ảnh: lấy nguyên scene CaromTable rồi bỏ phần chơi.
        // Lưu đè lên Menu.unity (giữ .meta) nên lightmap và reflection probe đã bake dùng lại được.
        // Bake lại hoặc đổi đồ trong phòng ở CaromTable thì chạy lại menu item này.
        var scene = EditorSceneManager.OpenScene(TableScenePath, OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(scene, MenuScenePath))
        {
            Debug.LogError("Không lưu được " + MenuScenePath);
            return;
        }
        KeepRoomOnly(scene);
        CreateEventSystem();
        BuildMenuUi(scene);
    }

    /// <summary>Chỉ dựng lại giao diện của scene Menu đang có, giữ nguyên phòng, ánh sáng và camera.</summary>
    [MenuItem("Carom/Dựng lại giao diện Menu (giữ phòng)")]
    public static void RebuildMenuUi()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        foreach (string name in new[] { "Canvas", "MenuController", "PrizeWheel" })
        {
            GameObject old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }
        BuildMenuUi(scene);
    }

    static void BuildMenuUi(Scene scene)
    {

        GameObject canvasGO = CreateCanvas("Canvas");

        var safeAreaGO = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaGO.transform.SetParent(canvasGO.transform, false);
        var safeAreaRect = safeAreaGO.GetComponent<RectTransform>();
        StretchFull(safeAreaRect);
        safeAreaGO.AddComponent<SafeArea>();

        // Logo riêng của game (task 48), góc trái, theo docs/menu-ui.md mục "1. Menu chính".
        GameObject logoGO = CreateSlicedImage(safeAreaRect, "Logo", LoadSprite("Logo/T_UI_Logo_V1.png"));
        var logoImg = logoGO.GetComponent<Image>();
        logoImg.type = Image.Type.Simple;
        logoImg.preserveAspect = true;
        var logoRect = logoGO.GetComponent<RectTransform>();
        logoRect.anchorMin = logoRect.anchorMax = new Vector2(0f, 1f);
        logoRect.pivot = new Vector2(0f, 1f);
        logoRect.sizeDelta = new Vector2(700, 393);
        logoRect.anchoredPosition = new Vector2(40, -30);

        var controllerGO = new GameObject("MenuController", typeof(MenuController));
        var controller = controllerGO.GetComponent<MenuController>();

        // Toạ độ theo docs/menu-ui.md, mục "1. Menu chính". Nền nhung đỏ rượu cho nút lớn nhất
        // (Thế ngày), gỗ cho hai nút phụ, theo docs/menu-ui-style.md mục "Thành phần".
        Button daily = CreateMenuRowButton(safeAreaRect, "DailyPuzzleButton", ButtonKind.Velvet, "Icons/T_UI_Icon_Daily.png", 130,
            "Thế ngày", 52, out RectTransform dailyRect, true);
        PlaceAt(dailyRect, 1480, 110, 800, 300);

        // Tiêu đề và dòng phụ ngày/chuỗi/đã giải (task 25) là một cụm, tâm cụm (tính theo chữ hoa) ngang tâm
        // icon: 25 px từ chân tiêu đề tới đầu dòng phụ.
        var dailyTitleRect = (RectTransform)dailyRect.Find("Title");
        float dailyTextLeft = dailyTitleRect.offsetMin.x, dailyTextRight = dailyTitleRect.offsetMax.x;
        PlaceTextLine(dailyTitleRect, dailyTextLeft, dailyTextRight, PlateFaceOffsetY + 25f, 60f);

        TextMeshProUGUI dailyDetail = CreateTMPText(dailyRect, "Detail", "", BodyFont, 34, CreamOnWine, TextAlignmentOptions.CaplineLeft);
        RectTransform dailyDetailRect = dailyDetail.rectTransform;
        PlaceTextLine(dailyDetailRect, dailyTextLeft, dailyTextRight, PlateFaceOffsetY - 31f, 44f);
        // Có chuỗi ngày và "Đã giải" thì dòng dài: thu chữ chứ không xuống hàng.
        dailyDetail.textWrappingMode = TextWrappingModes.NoWrap;
        dailyDetail.enableAutoSizing = true;
        dailyDetail.fontSizeMin = 26;
        dailyDetail.fontSizeMax = 34;

        // Chia sẻ (task 25): góc trên phải tấm Thế ngày, MenuController chỉ hiện khi đã giải hôm nay.
        GameObject shareGO = CreateIconCircle(dailyRect, "ShareButton", "Icons/T_UI_Icon_Share.png", out Button shareBtn);
        var shareRect = shareGO.GetComponent<RectTransform>();
        shareRect.anchorMin = shareRect.anchorMax = new Vector2(1f, 1f);
        shareRect.pivot = new Vector2(1f, 1f);
        shareRect.anchoredPosition = new Vector2(-24f, -24f);

        Button solve = CreateMenuRowButton(safeAreaRect, "SolvePuzzlesButton", ButtonKind.Secondary, "Icons/T_UI_Icon_Puzzles.png", 90,
            "Giải thế", 38, out RectTransform solveRect);
        PlaceAt(solveRect, 1480, 440, 800, 170);

        Button lessons = CreateMenuRowButton(safeAreaRect, "LessonsButton", ButtonKind.Secondary, "Icons/T_UI_Icon_Lessons.png", 90,
            "Bài học", 38, out RectTransform lessonsRect);
        PlaceAt(lessonsRect, 1480, 640, 800, 170);

        GameObject settingsGO = CreateIconCircle(safeAreaRect, "SettingsButton", "Icons/T_UI_Icon_Settings.png", out Button settingsBtn);
        var settingsRect = settingsGO.GetComponent<RectTransform>();
        PlaceAt(settingsRect, 2146, 866, IconCircleSize, IconCircleSize);

        GameObject overlayGO = CreateSettingsOverlay(canvasGO.transform, out SettingsOverlay overlay, safeAreaGO);
        // GameObject thường trong scene, không phải prefab dùng chung — mỗi scene (Menu,
        // CaromTable) tự dựng lớp phủ Cài đặt riêng bằng cùng EditorUiKit.CreateSettingsOverlay.

        PuzzleSelectPanel puzzleSelectPanel = PuzzleSelectBuilder.Build(canvasGO.transform, safeAreaGO);

        var controllerSO = new SerializedObject(controller);
        controllerSO.FindProperty("settingsOverlay").objectReferenceValue = overlay;
        controllerSO.FindProperty("puzzleSelectPanel").objectReferenceValue = puzzleSelectPanel;
        controllerSO.FindProperty("dailyDetail").objectReferenceValue = dailyDetail;
        controllerSO.FindProperty("shareButton").objectReferenceValue = shareGO;
        controllerSO.ApplyModifiedProperties();

        // Danh sách bài học (task 26) và dòng phụ "n/3 bài xong" trên nút Bài học.
        LessonSelectBuilder.Attach(canvasGO.transform, safeAreaGO, controller, lessonsRect);

        // Nút Cây cơ (dưới Bài học) và màn Cây cơ (task 61).
        CueSelectBuilder.Attach(canvasGO.transform, safeAreaGO, controller);

        // Máy xoay thưởng trong phòng, nút bánh xe ở góc dưới trái (task 63).
        PrizeWheelBuilder.Attach(canvasGO.transform, safeAreaGO);

        // Nút Đấu hạng và màn Ranked (task 66), sau cùng vì ghi lại chỗ mới của các nút trên.
        RankedUiBuilder.Attach(canvasGO.transform, safeAreaGO, controller);

        UnityEventTools.AddPersistentListener(daily.onClick, controller.OnDailyPuzzleClicked);
        UnityEventTools.AddPersistentListener(shareBtn.onClick, controller.OnShareClicked);
        UnityEventTools.AddPersistentListener(solve.onClick, controller.OnSolvePuzzlesClicked);
        UnityEventTools.AddPersistentListener(lessons.onClick, controller.OnLessonsClicked);
        UnityEventTools.AddPersistentListener(settingsBtn.onClick, controller.OnSettingsClicked);

        SaveUiScene(scene, MenuScenePath);
        AddScenesToBuildSettings();
        Debug.Log("Đã dựng " + MenuScenePath + " — mở lên kiểm tra lại bằng mắt trong Editor.");
    }

    // Góc nhìn nền menu: từ góc bàn nhìn chéo về biển neon và máy phi tiêu.
    static readonly Vector3 MenuCameraPosition = new Vector3(-1.632f, 1.057f, -1.049f);
    static readonly Vector3 MenuCameraEuler = new Vector3(6.95f, 64.28f, 0f);
    const float MenuCameraFov = 62.5f;

    static readonly string[] RoomRoots = { "Room_Blockout", "CaromTable", "Balls", "Cue", "Main Camera" };

    /// <summary>Chỉ giữ phòng, bàn, bi, cơ và camera; bỏ UI trận, GameController, PuzzleLoader...
    /// Camera bỏ script theo bi (ShotCamera) và đặt về góc nhìn của menu.</summary>
    static void KeepRoomOnly(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (System.Array.IndexOf(RoomRoots, root.name) < 0) Object.DestroyImmediate(root);
        }

        foreach (string rootName in RoomRoots)
        {
            if (!System.Array.Exists(scene.GetRootGameObjects(), r => r.name == rootName))
                Debug.LogWarning("Scene CaromTable không có \"" + rootName + "\", nền menu sẽ thiếu phần này.");
        }

        // Bỏ mọi script của game còn lồng trong các object giữ lại (GameController nằm trong
        // CaromTable, ShotCamera trên camera...), nếu không chạm vào menu sẽ điều khiển cả cây cơ.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (MonoBehaviour script in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (script == null || script.GetType().Assembly != typeof(SceneFlow).Assembly) continue;
                GameObject owner = script.gameObject;
                bool onlyLogic = owner.transform.childCount == 0 && owner.GetComponent<Renderer>() == null
                    && owner.GetComponent<Camera>() == null;
                Object.DestroyImmediate(onlyLogic ? (Object)owner : script);
            }
        }

        Camera cam = Camera.main;
        cam.transform.SetPositionAndRotation(MenuCameraPosition, Quaternion.Euler(MenuCameraEuler));
        cam.fieldOfView = MenuCameraFov;
    }

    [MenuItem("Carom/Dựng scene Loading")]
    public static void BuildLoadingScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Theo prototype task 60 (canvas UI prototype task 48, trang "Task 60", bản ngang): nền thảm sàn
        // phòng, bi trắng và bi vàng lăn vào chạm nhau, hạt vàng, chữ LOADING... và thanh vàng.
        // Toạ độ = prototype 960 x 432 nhân 2,5, neo giữa Canvas. Lớp phủ, hạt và chất liệu bi do
        // LoadingScreen tạo lúc chạy; trong Editor chỉ thấy bản xem trước.
        CreateCamera();
        GameObject canvasGO = CreateCanvas("Canvas");
        Transform root = canvasGO.transform;

        var carpetGO = new GameObject("Carpet", typeof(RawImage));
        carpetGO.transform.SetParent(root, false);
        StretchFull(carpetGO.GetComponent<RectTransform>());
        var carpet = carpetGO.GetComponent<RawImage>();
        carpet.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CarpetTexturePath);
        carpet.uvRect = new Rect(0f, 0f, RefWidth / LoadingCarpetTile, RefHeight / LoadingCarpetTile);
        carpet.raycastTarget = false;

        var backdropGO = new GameObject("Backdrop", typeof(RawImage));
        backdropGO.transform.SetParent(root, false);
        StretchFull(backdropGO.GetComponent<RectTransform>());
        var backdrop = backdropGO.GetComponent<RawImage>();
        backdrop.color = new Color(0f, 0f, 0f, 0.3f); // xem trước; lúc chạy thay bằng texture tự tạo
        backdrop.raycastTarget = false;

        Image whiteBall = CreateLoadingBall(root, "WhiteBall", "Coins/T_UI_BallLarge_White.png", -LoadingBallOffset);
        Image yellowBall = CreateLoadingBall(root, "YellowBall", "Coins/T_UI_BallLarge_Yellow.png", LoadingBallOffset);

        var particlesGO = new GameObject("Particles", typeof(RectTransform));
        particlesGO.transform.SetParent(root, false);
        StretchFull(particlesGO.GetComponent<RectTransform>());

        TextMeshProUGUI title = CreateTMPText(root, "Label", "ĐANG TẢI...", TitleFont, 45, Color.white);
        ApplyGoldGradient(title);
        title.characterSpacing = 32;
        title.raycastTarget = false;
        PlaceCentered(title.rectTransform, 0f, -232.5f, 900f, 70f);

        Slider slider = CreateGoldProgressBar(root);
        PlaceCentered((RectTransform)slider.transform, 0f, -292.5f, 750f, 18f);

        TextMeshProUGUI percent = CreateTMPText(root, "Percent", "0%", BodyFont, 32, BronzeText);
        percent.characterSpacing = 12;
        percent.raycastTarget = false;
        PlaceCentered(percent.rectTransform, 0f, -346f, 300f, 50f);

        var loaderGO = new GameObject("LoadingScreen", typeof(LoadingScreen));
        var loaderSO = new SerializedObject(loaderGO.GetComponent<LoadingScreen>());
        loaderSO.FindProperty("progressBar").objectReferenceValue = slider;
        loaderSO.FindProperty("percentLabel").objectReferenceValue = percent;
        loaderSO.FindProperty("carpet").objectReferenceValue = carpet;
        loaderSO.FindProperty("carpetTile").floatValue = LoadingCarpetTile;
        loaderSO.FindProperty("backdrop").objectReferenceValue = backdrop;
        loaderSO.FindProperty("ballShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>(LoadingBallShaderPath);
        loaderSO.FindProperty("whiteBall").objectReferenceValue = whiteBall;
        loaderSO.FindProperty("yellowBall").objectReferenceValue = yellowBall;
        loaderSO.FindProperty("ballRadius").floatValue = LoadingBallRadius;
        loaderSO.FindProperty("ballRestOffset").floatValue = LoadingBallOffset;
        loaderSO.FindProperty("particleLayer").objectReferenceValue = particlesGO.GetComponent<RectTransform>();
        loaderSO.ApplyModifiedProperties();

        EditorSceneManager.SaveScene(scene, LoadingScenePath);
        AddScenesToBuildSettings();
        Debug.Log("Đã dựng " + LoadingScenePath);
    }

    internal const string CarpetTexturePath = "Assets/App/Art/Room/Textures/T_Room_Carpet_BaseColor.png";
    const string LoadingBallShaderPath = "Assets/App/Shaders/UI_LoadingBall.shader";
    internal const float LoadingCarpetTile = 750f;   // prototype 300 px x 2,5
    const float LoadingBallRadius = 65f;    // prototype 26 px x 2,5
    const float LoadingBallOffset = 525f;   // prototype 210 px x 2,5
    const float LoadingBallY = 95f;         // tâm bi cao hơn tâm màn 95 (prototype y = 178)

    static Image CreateLoadingBall(Transform parent, string name, string previewSprite, float x)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = LoadSprite(previewSprite);
        img.preserveAspect = true;
        img.raycastTarget = false;
        PlaceCentered(img.rectTransform, x, LoadingBallY, LoadingBallRadius * 2f, LoadingBallRadius * 2f);
        return img;
    }

    /// <summary>Thanh tiến độ không tay cầm: nền Bar_Track, phần đầy Bar_Fill tô vàng.</summary>
    internal static Slider CreateGoldProgressBar(Transform parent)
    {
        var go = new GameObject("ProgressBar", typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(parent, false);
        var slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.direction = Slider.Direction.LeftToRight;

        GameObject bgGO = CreateSlicedImage(go.transform, "Background", LoadSprite("Pills/T_UI_Bar_Track.png"));
        StretchFull(bgGO.GetComponent<RectTransform>());
        bgGO.GetComponent<Image>().raycastTarget = false;

        var fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaGO.transform.SetParent(go.transform, false);
        StretchFull(fillAreaGO.GetComponent<RectTransform>());

        GameObject fillGO = CreateSlicedImage(fillAreaGO.transform, "Fill", LoadSprite("Pills/T_UI_Bar_Fill.png"));
        var fillImg = fillGO.GetComponent<Image>();
        fillImg.color = GoldFill;
        fillImg.raycastTarget = false;
        var fillRect = fillGO.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        slider.fillRect = fillRect;
        slider.targetGraphic = fillImg;
        return slider;
    }

    /// <summary>Neo giữa Canvas, (x, y) là toạ độ tâm tính từ tâm màn, y lên trên.</summary>
    internal static void PlaceCentered(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
    }

    [MenuItem("Carom/Thêm Menu + Loading vào Build Settings")]
    static void AddScenesToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        AddIfMissing(scenes, MenuScenePath);
        AddIfMissing(scenes, LoadingScenePath);
        AddIfMissing(scenes, TableScenePath);
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static void AddIfMissing(List<EditorBuildSettingsScene> scenes, string path)
    {
        if (!System.IO.File.Exists(path)) return;
        foreach (var s in scenes)
        {
            if (s.path == path) { s.enabled = true; return; }
        }
        scenes.Add(new EditorBuildSettingsScene(path, true));
    }

    /// <summary>Đặt một dòng chữ trong tấm: lề trái, phải theo tấm, tâm dòng cách tâm tấm <paramref name="y"/>.</summary>
    static void PlaceTextLine(RectTransform rect, float left, float right, float y, float height)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.offsetMin = new Vector2(left, y - height / 2f);
        rect.offsetMax = new Vector2(right, y + height / 2f);
    }
}
