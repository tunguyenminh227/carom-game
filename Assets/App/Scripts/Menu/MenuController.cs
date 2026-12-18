using UnityEngine;

/// <summary>Điều khiển màn Menu chính (task 49): 4 nút theo docs/menu-ui.md, mục "1. Menu chính".</summary>
public class MenuController : MonoBehaviour
{
    [SerializeField] SettingsOverlay settingsOverlay;
    [SerializeField] PuzzleSelectPanel puzzleSelectPanel;

    // Start (không phải Awake) vì PuzzleSelectPanel.Awake ẩn panel.
    void Start()
    {
        if (SceneFlow.ConsumeOpenPuzzleList() && puzzleSelectPanel != null) puzzleSelectPanel.Open();
    }

    /// <summary>Gắn vào OnClick() nút "Thế ngày".</summary>
    public void OnDailyPuzzleClicked()
    {
        // Task 25 (lịch thế ngày) chưa xong: tạm luôn mở thế 1, theo docs/menu-ui.md mục 1.
        SceneFlow.GoToTable(1);
    }

    /// <summary>Gắn vào OnClick() nút "Giải thế": mở màn Chọn thế (task 50).</summary>
    public void OnSolvePuzzlesClicked()
    {
        if (puzzleSelectPanel != null) puzzleSelectPanel.Open();
    }

    /// <summary>Gắn vào OnClick() nút "Bài học". Danh sách bài học (task 26) chưa làm.</summary>
    public void OnLessonsClicked()
    {
        Debug.Log("Bài học: danh sách bài học (task 26) chưa làm.");
    }

    /// <summary>Gắn vào OnClick() nút "Cài đặt": mở lớp phủ, không đổi scene.</summary>
    public void OnSettingsClicked()
    {
        if (settingsOverlay != null) settingsOverlay.Open();
    }
}
