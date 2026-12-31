using UnityEngine.SceneManagement;

/// <summary>
/// Lưu thông tin khi chuyển giữa scene <c>Menu</c> và <c>CaromTable</c>: vào bàn để làm gì (thế
/// nào), quay về thì mở màn nào. Theo docs/menu-ui.md ("Sơ đồ luồng") — không cần đưa vào
/// Assets/Shared vì chỉ App dùng. Mọi lần chuyển scene đều đi qua scene <see cref="LoadingScene"/>.
/// </summary>
public static class SceneFlow
{
    public const string MenuScene = "Menu";
    public const string TableScene = "CaromTable";
    public const string LoadingScene = "Loading";
    /// <summary>Màn logo, scene đầu tiên trong build nên chỉ hiện khi mở app (task 70).</summary>
    public const string LogoScene = "Logo";

    /// <summary>Scene mà màn Loading sẽ tải tới. Set ngay trước khi tải scene Loading.</summary>
    public static string TargetScene { get; private set; }

    /// <summary>Thế đang/sẽ chơi trong CaromTable. Task 25, 26 chưa xong nên tạm luôn là 1.</summary>
    public static int PendingPuzzleIndex { get; private set; } = 1;

    /// <summary>Bài học đang/sẽ chơi trong CaromTable (task 26), 1-based. 0 là đang giải thế.</summary>
    public static int PendingLessonIndex { get; private set; }

    /// <summary>Vào CaromTable để đánh Ranked (task 66), trận lấy từ <see cref="RankedClient.Match"/>.</summary>
    public static bool PendingRanked { get; private set; }

    /// <summary>Scene mở lại khi "Về menu" (task 21, 52). Hiện chỉ có Menu nên luôn là Menu.</summary>
    public static string ReturnScene { get; private set; } = MenuScene;

    /// <summary>Gọi từ màn Menu để vào bàn chơi đúng thế.</summary>
    public static void GoToTable(int puzzleIndex)
    {
        PendingPuzzleIndex = puzzleIndex;
        PendingLessonIndex = 0;
        PendingRanked = false;
        ReturnScene = MenuScene;
        GoTo(TableScene);
    }

    /// <summary>Vào bàn chơi để học bài số <paramref name="lessonIndex"/> (task 26).</summary>
    public static void GoToLesson(int lessonIndex)
    {
        PendingLessonIndex = lessonIndex;
        PendingRanked = false;
        ReturnScene = MenuScene;
        GoTo(TableScene);
    }

    /// <summary>Vào bàn đánh trận Ranked vừa ghép (task 66).</summary>
    public static void GoToRankedMatch()
    {
        PendingLessonIndex = 0;
        PendingRanked = true;
        ReturnScene = MenuScene;
        GoTo(TableScene);
    }

    /// <summary>Hết trận: về Menu, mở sẵn màn Ranked. <paramref name="search"/> là tìm trận mới luôn.</summary>
    public static void GoToRanked(bool search)
    {
        OpenPuzzleListOnMenu = false;
        OpenLessonListOnMenu = false;
        OpenRankedOnMenu = true;
        SearchOnMenu = search;
        GoTo(MenuScene);
    }

    /// <summary>Menu đọc khi mở: có mở sẵn màn Ranked không, có tìm trận luôn không. Đọc xong thì tự xoá.</summary>
    public static bool ConsumeOpenRanked(out bool search)
    {
        bool value = OpenRankedOnMenu;
        search = value && SearchOnMenu;
        OpenRankedOnMenu = SearchOnMenu = false;
        return value;
    }

    static bool OpenRankedOnMenu, SearchOnMenu;

    /// <summary>Gọi từ bàn chơi (task 21, 52) để quay lại Menu chính.</summary>
    public static void GoToMenu()
    {
        OpenPuzzleListOnMenu = false;
        OpenLessonListOnMenu = false;
        GoTo(MenuScene);
    }

    /// <summary>Về Menu và mở sẵn danh sách bài học ("Về bài học" ở màn bài học, task 26).</summary>
    public static void GoToLessonList()
    {
        OpenPuzzleListOnMenu = false;
        OpenLessonListOnMenu = true;
        GoTo(MenuScene);
    }

    /// <summary>Menu đọc khi mở: có mở sẵn danh sách bài học không. Đọc xong thì tự xoá.</summary>
    public static bool ConsumeOpenLessonList()
    {
        bool value = OpenLessonListOnMenu;
        OpenLessonListOnMenu = false;
        return value;
    }

    static bool OpenLessonListOnMenu;

    /// <summary>Về Menu và mở sẵn màn Chọn thế ("Về danh sách" ở màn kết quả, task 21).</summary>
    public static void GoToPuzzleList()
    {
        OpenPuzzleListOnMenu = true;
        OpenLessonListOnMenu = false;
        GoTo(MenuScene);
    }

    /// <summary>Menu đọc khi mở: có mở sẵn màn Chọn thế không. Đọc xong thì tự xoá.</summary>
    public static bool ConsumeOpenPuzzleList()
    {
        bool value = OpenPuzzleListOnMenu;
        OpenPuzzleListOnMenu = false;
        return value;
    }

    static bool OpenPuzzleListOnMenu;

    static void GoTo(string sceneName)
    {
        TargetScene = sceneName;
        SceneManager.LoadScene(LoadingScene);
    }
}
