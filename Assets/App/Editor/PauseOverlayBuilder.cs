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

        // Hộp căn giữa, prefab dùng chung với menu trận Ranked. Dòng dưới tiêu đề là tên thế và số lượt,
        // PauseOverlay điền từ PuzzleSession (task 21) mỗi lần mở.
        GameObject modal = CreateMenuModal(panelGO.transform, "MenuModal");
        var subtitleGO = modal.transform.Find("Detail").GetComponent<TextMeshProUGUI>();
        Button ModalButton(string name) => modal.transform.Find(name).GetComponent<Button>();
        Button resume = ModalButton("ResumeButton"), replay = ModalButton("RestartButton"),
            settingsBtn = ModalButton("SettingsButton"), backToMenu = ModalButton("ExitButton");

        // Ẩn cả lớp tối, nút Tạm dừng và HUD trong trận, để sau Cài đặt chỉ còn bàn chơi.
        GameObject overlayGO = CreateSettingsOverlay(canvasGO.transform, out SettingsOverlay overlay, dim, modal, hudCanvas);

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

        SaveUiScene(scene, TableScenePath);
        Debug.Log("Đã dựng lớp phủ Tạm dừng trong " + TableScenePath + " — Play rồi bấm Esc để thử.");
    }
}
