using TMPro;
using UnityEngine;

/// <summary>Điều khiển màn Menu chính (task 49): 4 nút theo docs/menu-ui.md, mục "1. Menu chính".</summary>
public class MenuController : MonoBehaviour
{
    [SerializeField] SettingsOverlay settingsOverlay;
    [SerializeField] PuzzleSelectPanel puzzleSelectPanel;
    [SerializeField] LessonSelectPanel lessonSelectPanel;
    [Tooltip("Dòng phụ \"n/3 bài xong\" trên nút Bài học (task 26)")]
    [SerializeField] TextMeshProUGUI lessonsDetail;
    [SerializeField] CueSelectPanel cueSelectPanel;
    [Tooltip("Dòng phụ tên cây cơ đang dùng trên nút Cây cơ (task 61)")]
    [SerializeField] TextMeshProUGUI cuesDetail;

    // Start (không phải Awake) vì PuzzleSelectPanel.Awake ẩn panel.
    void Start()
    {
        if (SceneFlow.ConsumeOpenPuzzleList() && puzzleSelectPanel != null) puzzleSelectPanel.Open();
        if (SceneFlow.ConsumeOpenLessonList() && lessonSelectPanel != null) lessonSelectPanel.Open();
    }

    void OnEnable()
    {
        UiText.Changed += ShowLessonsDetail;
        UiText.Changed += ShowCuesDetail;
        CueCatalog.Changed += ShowCuesDetail;
        ShowLessonsDetail();
        ShowCuesDetail();
    }

    void OnDisable()
    {
        UiText.Changed -= ShowLessonsDetail;
        UiText.Changed -= ShowCuesDetail;
        CueCatalog.Changed -= ShowCuesDetail;
    }

    void ShowCuesDetail()
    {
        if (cuesDetail != null) cuesDetail.text = CueCatalog.Equipped.Name;
    }

    void ShowLessonsDetail()
    {
        if (lessonsDetail == null) return;
        int done = LessonProgress.DoneCount;
        lessonsDetail.text = done + "/" + LessonProgress.Count + UiText.Pick(" done", " bài xong");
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

    /// <summary>Gắn vào OnClick() nút "Bài học": mở danh sách bài học (task 26). Scene Menu chưa
    /// dựng lại có danh sách thì vào thẳng bài nên học tiếp.</summary>
    public void OnLessonsClicked()
    {
        if (lessonSelectPanel != null) lessonSelectPanel.Open();
        else SceneFlow.GoToLesson(Mathf.Max(1, LessonSelectPanel.NextLesson()));
    }

    /// <summary>Gắn vào OnClick() nút "Cây cơ": mở màn Cây cơ (task 61).</summary>
    public void OnCuesClicked()
    {
        if (cueSelectPanel != null) cueSelectPanel.Open();
    }

    /// <summary>Gắn vào OnClick() nút "Cài đặt": mở lớp phủ, không đổi scene.</summary>
    public void OnSettingsClicked()
    {
        if (settingsOverlay != null) settingsOverlay.Open();
    }
}
