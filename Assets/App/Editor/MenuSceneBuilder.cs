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
/// 2400 x 1080, Match = 1). Script chỉ dựng khung (vị trí, kích thước, nối nút) — màu, icon,
/// font thật thuộc task 48.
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

        GameObject bg = CreateImage(canvasGO.transform, "Background", BackgroundColor);
        StretchFull(bg.GetComponent<RectTransform>());

        var safeAreaGO = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaGO.transform.SetParent(canvasGO.transform, false);
        var safeAreaRect = safeAreaGO.GetComponent<RectTransform>();
        StretchFull(safeAreaRect);
        safeAreaGO.AddComponent<SafeArea>();

        var controllerGO = new GameObject("MenuController", typeof(MenuController));
        var controller = controllerGO.GetComponent<MenuController>();

        // Toạ độ theo docs/menu-ui.md, mục "1. Menu chính".
        Button daily = CreateButton(safeAreaRect, "DailyPuzzleButton", "Thế ngày", 1480, 110, 800, 300, 42);
        Button solve = CreateButton(safeAreaRect, "SolvePuzzlesButton", "Giải thế", 1480, 440, 800, 170, 36);
        Button lessons = CreateButton(safeAreaRect, "LessonsButton", "Bài học", 1480, 640, 800, 170, 36);
        Button settingsBtn = CreateButton(safeAreaRect, "SettingsButton", "Cài đặt", 2140, 860, 140, 140, 28);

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
