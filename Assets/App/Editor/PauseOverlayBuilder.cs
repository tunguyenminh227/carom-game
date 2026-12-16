using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng lớp phủ Tạm dừng (task 52) vào scene CaromTable đã có sẵn, theo docs/menu-ui.md mục 4.
/// Thêm một Canvas riêng (PauseCanvas, Scale With Screen Size 2400 x 1080) cạnh Canvas HUD cũ
/// (vẫn Constant Pixel Size 800 x 600 — gộp lại thuộc task 53), không đụng nội dung cũ của scene.
///
/// Chạy từ menu Carom/Dựng lớp phủ Tạm dừng. Chạy lại nhiều lần an toàn: tự xoá PauseCanvas cũ
/// trước khi dựng lại.
/// </summary>
public static class PauseOverlayBuilder
{
    const string TableScenePath = "Assets/App/Scenes/CaromTable.unity";

    [MenuItem("Carom/Dựng lớp phủ Tạm dừng")]
    static void BuildPauseOverlay()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.OpenScene(TableScenePath, OpenSceneMode.Single);

        GameObject existing = GameObject.Find("PauseCanvas");
        if (existing != null) Object.DestroyImmediate(existing);
        // PauseOverlay nằm riêng ngoài PauseCanvas, không xoá thì mỗi lần dựng lại dư thêm một cái.
        foreach (PauseOverlay old in Object.FindObjectsByType<PauseOverlay>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(old.gameObject);
        GameObject hudCanvas = GameObject.Find("Canvas");

        GameObject canvasGO = CreateCanvas("PauseCanvas");
        canvasGO.GetComponent<Canvas>().sortingOrder = 10; // luôn nằm trên Canvas HUD trong trận

        var pauseGO = new GameObject("PauseOverlay", typeof(PauseOverlay));
        var pauseOverlay = pauseGO.GetComponent<PauseOverlay>();

        var panelGO = new GameObject("Panel", typeof(RectTransform));
        panelGO.transform.SetParent(canvasGO.transform, false);
        StretchFull(panelGO.GetComponent<RectTransform>());

        GameObject dim = CreateImage(panelGO.transform, "Dim", new Color(0f, 0f, 0f, 0.65f));
        StretchFull(dim.GetComponent<RectTransform>());

        var safeAreaGO = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaGO.transform.SetParent(panelGO.transform, false);
        var safeAreaRect = safeAreaGO.GetComponent<RectTransform>();
        StretchFull(safeAreaRect);
        safeAreaGO.AddComponent<SafeArea>();

        // Bên trái: tên thế + số lượt đã dùng. Chưa có hệ thống theo dõi phiên chơi một thế bi
        // (tên, số lượt, layout ban đầu để đặt lại) nên tạm để chữ giữ chỗ — nối số liệu thật
        // vào đây khi hệ thống đó có.
        GameObject infoGO = CreateText(safeAreaRect, "Info", "Tên thế\nLượt: -", 36, TextAnchor.UpperLeft);
        var infoRect = infoGO.GetComponent<RectTransform>();
        infoRect.anchorMin = infoRect.anchorMax = new Vector2(0f, 1f);
        infoRect.pivot = new Vector2(0f, 1f);
        infoRect.sizeDelta = new Vector2(1200, 200);
        infoRect.anchoredPosition = new Vector2(120 - RefWidth / 2f, RefHeight / 2f - 140);

        // Toạ độ theo docs/menu-ui.md, mục "4. Tạm dừng".
        Button resume = CreateButton(safeAreaRect, "ResumeButton", "Tiếp tục", 1480, 140, 800, 200, 40);
        Button replay = CreateButton(safeAreaRect, "ReplayPuzzleButton", "Chơi lại thế", 1480, 370, 800, 150, 34);
        Button settingsBtn = CreateButton(safeAreaRect, "SettingsButton", "Cài đặt", 1480, 550, 800, 150, 34);
        Button backToMenu = CreateButton(safeAreaRect, "BackToMenuButton", "Về menu", 1480, 730, 800, 150, 34);

        // Ẩn cả lớp tối, nút Tạm dừng và HUD trong trận, để sau Cài đặt chỉ còn bàn chơi.
        GameObject overlayGO = CreateSettingsOverlay(canvasGO.transform, out SettingsOverlay overlay, dim, safeAreaGO, hudCanvas);

        var pauseSO = new SerializedObject(pauseOverlay);
        pauseSO.FindProperty("panel").objectReferenceValue = panelGO;
        pauseSO.FindProperty("settingsOverlay").objectReferenceValue = overlay;
        pauseSO.ApplyModifiedProperties();

        UnityEventTools.AddPersistentListener(resume.onClick, pauseOverlay.Close);
        UnityEventTools.AddPersistentListener(replay.onClick, pauseOverlay.OnReplayPuzzleClicked);
        UnityEventTools.AddPersistentListener(settingsBtn.onClick, pauseOverlay.OnSettingsClicked);
        UnityEventTools.AddPersistentListener(backToMenu.onClick, pauseOverlay.OnBackToMenuClicked);

        // Ẩn sẵn lúc lưu scene, vì Awake() ẩn nó chỉ chạy khi Play, không chạy ở Edit mode.
        panelGO.SetActive(false);

        EditorSceneManager.SaveScene(scene, TableScenePath);
        Debug.Log("Đã dựng lớp phủ Tạm dừng trong " + TableScenePath + " — Play rồi bấm Esc để thử.");
    }
}
