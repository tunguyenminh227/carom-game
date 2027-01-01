using System.Globalization;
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
    [Tooltip("Dòng phụ ngày, chuỗi ngày, đã giải hay chưa trên nút Thế ngày (task 25)")]
    [SerializeField] TextMeshProUGUI dailyDetail;
    [Tooltip("Chỉ hiện khi đã giải thế của hôm nay (task 25)")]
    [SerializeField] GameObject shareButton;
    [Tooltip("Màn Ranked (task 66)")]
    [SerializeField] RankedPanel rankedPanel;

    // Start (không phải Awake) vì PuzzleSelectPanel.Awake ẩn panel.
    void Start()
    {
        if (SceneFlow.ConsumeOpenPuzzleList() && puzzleSelectPanel != null) puzzleSelectPanel.Open();
        if (SceneFlow.ConsumeOpenLessonList() && lessonSelectPanel != null) lessonSelectPanel.Open();
        if (SceneFlow.ConsumeOpenRanked(out bool search) && rankedPanel != null) rankedPanel.Open(search);
    }

    void OnEnable()
    {
        UiText.Changed += Refresh;
        CueCatalog.Changed += ShowCuesDetail;
        Refresh();
    }

    void OnDisable()
    {
        UiText.Changed -= Refresh;
        CueCatalog.Changed -= ShowCuesDetail;
    }

    void Refresh()
    {
        ShowLessonsDetail();
        ShowDailyDetail();
        ShowCuesDetail();
    }

    void ShowCuesDetail()
    {
        if (cuesDetail != null) cuesDetail.text = CueCatalog.Equipped.Name;
    }

    void ShowLessonsDetail()
    {
        if (lessonsDetail == null) return;
        int done = LessonProgress.DoneCount;
        lessonsDetail.text = done + "/" + LessonProgress.AvailableCount + UiText.Pick(" done", " bài xong");
    }

    void ShowDailyDetail()
    {
        bool solved = DailyPuzzle.SolvedToday;
        if (shareButton != null) shareButton.SetActive(solved);

        if (dailyDetail == null) return;
        string date = DailyPuzzle.TodayVietnam().ToString(UiText.IsVietnamese ? "dd/MM" : "MMM d", CultureInfo.InvariantCulture);
        int streak = DailyPuzzle.Streak;
        string streakText = streak > 0 ? UiText.Pick(" · " + streak + "-day streak", " · chuỗi " + streak + " ngày") : "";
        string solvedText = solved ? UiText.Pick(" · Solved", " · Đã giải") : "";
        dailyDetail.text = date + streakText + solvedText;
    }

    /// <summary>Gắn vào OnClick() nút "Thế ngày": luôn cùng một thế cho cả ngày, mọi máy
    /// (task 25), theo <see cref="DailyPuzzle"/>.</summary>
    public void OnDailyPuzzleClicked()
    {
        int count = puzzleSelectPanel != null ? puzzleSelectPanel.PuzzleCount : 0;
        SceneFlow.GoToTable(DailyPuzzle.TodayPuzzleIndex(count));
    }

    /// <summary>Gắn vào OnClick() nút chia sẻ cạnh "Thế ngày": chỉ hiện khi đã giải xong thế hôm
    /// nay (task 25).</summary>
    public void OnShareClicked()
    {
        int streak = DailyPuzzle.Streak;
        string text = UiText.Pick(
            "I solved today's three-cushion puzzle in Carom Game! Streak: " + streak + (streak == 1 ? " day" : " days") + ".",
            "Mình vừa giải xong thế bi 3 băng hôm nay trong Carom Game! Chuỗi " + streak + " ngày.");
        NativeShare.Text(text);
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
        else SceneFlow.GoToLesson(Mathf.Max(1, LessonProgress.NextToLearn()));
    }

    /// <summary>Gắn vào OnClick() nút "Đấu hạng" (task 66). Nút chỉ hiện khi <see cref="RankedClient.Available"/>.
    /// Đấu hạng cần tài khoản nên khách thì mở màn đăng nhập (task 71).</summary>
    public void OnRankedClicked()
    {
        if (!AccountClient.IsSignedIn) LoginScreen.Open();
        else if (rankedPanel != null) rankedPanel.Open();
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
