using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng scene Menu và Loading (task 49) theo docs/menu-ui.md: toạ độ nút lấy đúng từ bảng trong
/// tài liệu đó, quy đổi sang anchoredPosition của Canvas Scaler (Scale With Screen Size,
/// 2400 x 1080, Match = 1). Bố cục giữ nguyên theo bảng; màu, icon, font theo prototype task 48
/// (docs/menu-ui-style.md). Màn Ranked, Cây cơ trong prototype chưa có task nên không dựng ở đây.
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

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateEventSystem();
        CreateCamera();

        GameObject canvasGO = CreateCanvas("Canvas");

        // Nền tạm: gradient tròn gỗ tối (docs/menu-ui-style.md). Phòng bida 3D thật (Room_Blockout,
        // task 41/43) để màn CaromTable, chưa đưa sang Menu — việc riêng, lớn hơn phần skin này.
        GameObject bg = CreateSlicedImage(canvasGO.transform, "Background", LoadSprite("Backgrounds/T_UI_Bg_Room.png"));
        bg.GetComponent<Image>().type = Image.Type.Simple;
        StretchFull(bg.GetComponent<RectTransform>());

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

        // Toạ độ theo docs/menu-ui.md, mục "1. Menu chính". Tấm đỏ rượu cho nút lớn nhất
        // (Thế ngày), tấm gỗ cho hai nút phụ, theo docs/menu-ui-style.md mục "Thành phần".
        Button daily = CreateMenuRowButton(safeAreaRect, "DailyPuzzleButton", LoadSprite("Plates/T_UI_Plate_Wine.png"),
            LoadSprite("Coins/T_UI_Coin_Gold.png"), LoadSprite("Icons/T_UI_Icon_Daily.png"), DarkOnGold, 130,
            "Thế ngày", Color.white, true, 52, out RectTransform dailyRect);
        PlaceAt(dailyRect, 1480, 110, 800, 300);

        Button solve = CreateMenuRowButton(safeAreaRect, "SolvePuzzlesButton", LoadSprite("Plates/T_UI_Plate_Wood.png"),
            LoadSprite("Coins/T_UI_Coin_Gold.png"), LoadSprite("Icons/T_UI_Icon_Puzzles.png"), DarkOnGold, 90,
            "Giải thế", IvoryText, false, 38, out RectTransform solveRect);
        PlaceAt(solveRect, 1480, 440, 800, 170);

        Button lessons = CreateMenuRowButton(safeAreaRect, "LessonsButton", LoadSprite("Plates/T_UI_Plate_Wood.png"),
            LoadSprite("Coins/T_UI_Coin_Gold.png"), LoadSprite("Icons/T_UI_Icon_Lessons.png"), DarkOnGold, 90,
            "Bài học", IvoryText, false, 38, out RectTransform lessonsRect);
        PlaceAt(lessonsRect, 1480, 640, 800, 170);

        GameObject settingsGO = CreateCoinButton(safeAreaRect, "SettingsButton", LoadSprite("Coins/T_UI_Coin_Wine.png"),
            LoadSprite("Icons/T_UI_Icon_Settings.png"), CreamOnWine, 140, out Button settingsBtn);
        var settingsRect = settingsGO.GetComponent<RectTransform>();
        PlaceAt(settingsRect, 2140, 860, 140, 140);

        GameObject overlayGO = CreateSettingsOverlay(canvasGO.transform, out SettingsOverlay overlay);
        // GameObject thường trong scene, không phải prefab dùng chung — mỗi scene (Menu,
        // CaromTable) tự dựng lớp phủ Cài đặt riêng bằng cùng EditorUiKit.CreateSettingsOverlay.

        PuzzleSelectPanel puzzleSelectPanel = PuzzleSelectBuilder.Build(canvasGO.transform);

        var controllerSO = new SerializedObject(controller);
        controllerSO.FindProperty("settingsOverlay").objectReferenceValue = overlay;
        controllerSO.FindProperty("puzzleSelectPanel").objectReferenceValue = puzzleSelectPanel;
        controllerSO.ApplyModifiedProperties();

        UnityEventTools.AddPersistentListener(daily.onClick, controller.OnDailyPuzzleClicked);
        UnityEventTools.AddPersistentListener(solve.onClick, controller.OnSolvePuzzlesClicked);
        UnityEventTools.AddPersistentListener(lessons.onClick, controller.OnLessonsClicked);
        UnityEventTools.AddPersistentListener(settingsBtn.onClick, controller.OnSettingsClicked);

        EditorSceneManager.SaveScene(scene, MenuScenePath);
        AddScenesToBuildSettings();
        Debug.Log("Đã dựng " + MenuScenePath + " — mở lên kiểm tra lại bằng mắt trong Editor.");
    }

    [MenuItem("Carom/Dựng scene Loading")]
    static void BuildLoadingScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();
        GameObject canvasGO = CreateCanvas("Canvas");

        GameObject bg = CreateImage(canvasGO.transform, "Background", BackgroundColor);
        StretchFull(bg.GetComponent<RectTransform>());

        GameObject textGO = CreateText(canvasGO.transform, "Label", "Đang tải...", 48);
        var textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(800, 100);
        textRect.anchoredPosition = new Vector2(0, 80);

        GameObject sliderGO = CreateProgressSlider(canvasGO.transform, out Slider slider);
        var sliderRect = sliderGO.GetComponent<RectTransform>();
        sliderRect.anchorMin = sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.sizeDelta = new Vector2(800, 24);
        sliderRect.anchoredPosition = new Vector2(0, -20);

        var loaderGO = new GameObject("LoadingScreen", typeof(LoadingScreen));
        var loaderSO = new SerializedObject(loaderGO.GetComponent<LoadingScreen>());
        loaderSO.FindProperty("progressBar").objectReferenceValue = slider;
        loaderSO.ApplyModifiedProperties();

        EditorSceneManager.SaveScene(scene, LoadingScenePath);
        AddScenesToBuildSettings();
        Debug.Log("Đã dựng " + LoadingScenePath);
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
}
