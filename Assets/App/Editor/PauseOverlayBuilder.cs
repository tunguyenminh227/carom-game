using TMPro;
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
    static void BuildPauseOverlayMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildPauseOverlay();
    }

    /// <summary>Nút gỗ ở đây thấp hơn Menu (150 so với 170): bi 90 như Menu thì chạm vạch viền trong.</summary>
    const float WoodIconSize = 74f;

    internal static void BuildPauseOverlay()
    {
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

        var titleGO = CreateTMPText(safeAreaRect, "Title", "Tạm dừng", TitleFont, 56, Color.white, TextAlignmentOptions.TopLeft);
        ApplyGoldGradient(titleGO);
        var titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.sizeDelta = new Vector2(900, 70);
        titleRect.anchoredPosition = new Vector2(120, -40);

        // Tên thế và số lượt: PauseOverlay điền từ PuzzleSession (task 21) mỗi lần mở.
        var subtitleGO = CreateTMPText(safeAreaRect, "Subtitle", "", BodyFontBold, 28, BronzeText, TextAlignmentOptions.TopLeft);
        var subtitleRect = subtitleGO.GetComponent<RectTransform>();
        subtitleRect.anchorMin = subtitleRect.anchorMax = new Vector2(0f, 1f);
        subtitleRect.pivot = new Vector2(0f, 1f);
        subtitleRect.sizeDelta = new Vector2(900, 40);
        subtitleRect.anchoredPosition = new Vector2(120, -110);

        // Toạ độ theo docs/menu-ui.md, mục "4. Tạm dừng". Tiếp tục là tấm vàng (nút hành động
        // chính); ba nút còn lại tấm gỗ, cùng quy ước bi trắng + icon nâu như Menu chính.
        Button resume = CreateMenuRowButton(safeAreaRect, "ResumeButton", LoadSprite("Plates/T_UI_Plate_Gold.png"),
            LoadSprite("Coins/T_UI_Coin_White.png"), LoadSprite("Icons/T_UI_Icon_Play.png"), DarkOnGold, 110,
            "Tiếp tục", DarkOnGold, false, 44, out RectTransform resumeRect);
        PlaceAt(resumeRect, 1480, 140, 800, 200);

        Button replay = CreateMenuRowButton(safeAreaRect, "ReplayPuzzleButton", LoadSprite("Plates/T_UI_Plate_Wood.png"),
            LoadSprite("Coins/T_UI_Coin_White.png"), LoadSprite("Icons/T_UI_Icon_Restart.png"), DarkOnGold, WoodIconSize,
            "Chơi lại thế", IvoryText, false, 34, out RectTransform replayRect);
        PlaceAt(replayRect, 1480, 370, 800, 150);

        Button settingsBtn = CreateMenuRowButton(safeAreaRect, "SettingsButton", LoadSprite("Plates/T_UI_Plate_Wood.png"),
            LoadSprite("Coins/T_UI_Coin_White.png"), LoadSprite("Icons/T_UI_Icon_Settings.png"), DarkOnGold, WoodIconSize,
            "Cài đặt", IvoryText, false, 34, out RectTransform settingsBtnRect);
        PlaceAt(settingsBtnRect, 1480, 550, 800, 150);

        Button backToMenu = CreateMenuRowButton(safeAreaRect, "BackToMenuButton", LoadSprite("Plates/T_UI_Plate_Wood.png"),
            LoadSprite("Coins/T_UI_Coin_White.png"), LoadSprite("Icons/T_UI_Icon_Home.png"), DarkOnGold, WoodIconSize,
            "Về menu", IvoryText, false, 34, out RectTransform backToMenuRect);
        PlaceAt(backToMenuRect, 1480, 730, 800, 150);

        // Ẩn cả lớp tối, nút Tạm dừng và HUD trong trận, để sau Cài đặt chỉ còn bàn chơi.
        GameObject overlayGO = CreateSettingsOverlay(canvasGO.transform, out SettingsOverlay overlay, dim, safeAreaGO, hudCanvas);

        var pauseSO = new SerializedObject(pauseOverlay);
        pauseSO.FindProperty("panel").objectReferenceValue = panelGO;
        pauseSO.FindProperty("settingsOverlay").objectReferenceValue = overlay;
        pauseSO.FindProperty("session").objectReferenceValue = Object.FindAnyObjectByType<PuzzleSession>();
        pauseSO.FindProperty("subtitle").objectReferenceValue = subtitleGO;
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
