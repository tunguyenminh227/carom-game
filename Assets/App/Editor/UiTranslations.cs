using System.Collections.Generic;
using System.IO;
using Carom.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng chữ Việt sang Anh của giao diện (task 57). Các hàm tạo chữ trong <see cref="EditorUiKit"/>
/// gọi <see cref="Attach"/>: chữ có trong bảng thì được gắn <see cref="LocalizedText"/>.
/// Thêm chữ mới thì thêm vào bảng, rồi dựng lại màn đó hoặc chạy Carom/Gắn bản dịch vào các scene.
/// </summary>
public static class UiTranslations
{
    static readonly string[] ScenePaths =
    {
        "Assets/App/Scenes/Menu.unity", "Assets/App/Scenes/CaromTable.unity", "Assets/App/Scenes/Loading.unity"
    };

    /// <summary>Chữ Google nhiều màu trên nút đăng nhập, người dùng chọn (task 71). Hướng dẫn của Google là một màu #1F1F1F.</summary>
    public const string GoogleWord = "<color=#4285F4>G</color><color=#EA4335>o</color><color=#FBBC05>o</color><color=#4285F4>g</color><color=#34A853>l</color><color=#EA4335>e</color>";

    // Từ tiếng Anh theo prototype EN ở docs/menu-ui-style.md. Nhãn nút tiếng Anh viết hoa từng từ.
    static readonly Dictionary<string, string> EnglishByVietnamese = new Dictionary<string, string>
    {
        { "Thế ngày", "Daily Puzzle" },
        { "Giải thế", "Puzzles" },
        { "Bài học", "Lessons" },
        { "Cây cơ", "Cues" },
        { "Bảng tỉ lệ", "Drop Rates" },
        { "Tỉ lệ trúng", "Drop Rates" },
        { "Các cây cùng bậc có tỉ lệ như nhau.\nMỗi ngày một lượt miễn phí.", "Every cue in a tier is equally likely.\nOne free spin a day." },
        { "Chọn thế", "Puzzles" },
        { "Tất cả", "All" },
        { "Chưa giải", "Unsolved" },
        { "Đã giải", "Solved" },
        { "Thế kế tiếp", "Next Puzzle" },
        { "Cài đặt", "Settings" },
        { "ÂM THANH · HIỂN THỊ · ĐIỀU KHIỂN", "SOUND · DISPLAY · CONTROLS" },
        { "Tiếng bi", "Ball sounds" },
        { "Nhạc nền", "Music" },
        { "Ngôn ngữ", "Language" },
        { "Tạm dừng", "Paused" },
        { "Tiếp tục", "Resume" },
        { "Bắt đầu", "Start" },
        { "Chơi lại thế", "Restart Puzzle" },
        { "Về menu", "Main Menu" },
        { "Đấu hạng", "Ranked" },
        { "ĐIỂM HẠNG", "RATING" },
        { "Tìm trận", "Find Match" },
        { "Bảng xếp hạng", "Leaderboard" },
        { "Cao nhất", "Top players" },
        { "Không có mạng", "No connection" },
        { "Kiểm tra mạng rồi thử lại.", "Check your internet, then try again." },
        { "Đóng", "Close" },
        { "Thử lại", "Try Again" },
        { "Đang tìm…", "Searching…" },
        { "Huỷ", "Cancel" },
        { "Menu trận", "Match Menu" },
        { "Trận vẫn tiếp tục, đồng hồ vẫn chạy.", "The match goes on. Your clock is still running." },
        { "Rời trận", "Leave Match" },
        { "Rời trận này?", "Leave this match?" },
        { "Tính là thua và bị trừ điểm hạng.", "It counts as a loss and your rating goes down." },
        { "Ở lại", "Stay" },
        { "Đang kết nối lại…", "Reconnecting…" },
        { "Lượt cơ", "Innings" },
        { "Trung bình", "Average" },
        { "Loạt dài nhất", "Best run" },
        { "Về Đấu hạng", "Back to Ranked" },
        { "Tìm trận mới", "Find New Match" },
        { "Đăng nhập bằng " + GoogleWord, "Sign in with " + GoogleWord },
        { "Đăng nhập bằng Facebook", "Log in with Facebook" },
        { "Chơi khách", "Play as Guest" },
        { "Chính sách quyền riêng tư", "Privacy Policy" },
        { "Đang đăng nhập…", "Logging In…" },
        { "Vẫn chơi được Giải thế và Bài học.", "Puzzles and Lessons still work offline." },
        { "Đăng nhập", "Log In" },
        { "Đăng xuất", "Log Out" },
        { "Đăng xuất?", "Log Out?" },
        { "Cây cơ và tiến độ vẫn còn trên máy.", "Your cues and progress stay on this phone." },
        { "Xoá tài khoản", "Delete Account" },
        { "Xoá tài khoản?", "Delete Account?" },
        { "Giữ tài khoản", "Keep Account" },
        { "Mất hẳn", "Deleted for good" },
        { "Còn trên máy này", "Stays on this phone" },
        { "• Điểm và bậc hạng\n• Lịch sử trận", "• Rating and rank\n• Match history" },
        { "• Cây cơ và mảnh cơ\n• Tiến độ Giải thế, Bài học", "• Cues and shards\n• Puzzle and lesson progress" },
        { "Đang xoá tài khoản…", "Deleting Account…" },
        { "Chưa xoá được", "Account Not Deleted" },
        { "Đăng nhập thử", "Test Login" },
        { "Chỉ có ở bản thử. Bản thật sẽ hiện hộp của Google hoặc Facebook.", "Test builds only. The real app shows Google's or Facebook's own page." },
        { "Đăng nhập xong", "Login Works" },
        { "Đóng lại", "Close It" },
        { "Báo lỗi", "Login Fails" },
        { "Đang tải...", "Loading..." },
        { "ĐANG TẢI...", "LOADING..." },
    };

    /// <summary>Gắn bản dịch nếu <paramref name="vietnamese"/> có trong bảng hoặc là tên một thế bi.</summary>
    public static bool Attach(GameObject go, string vietnamese)
    {
        if (!TryGetEnglish(vietnamese, out string english)) return false;

        if (!go.TryGetComponent(out LocalizedText localized)) localized = go.AddComponent<LocalizedText>();
        var so = new SerializedObject(localized);
        so.FindProperty("english").stringValue = english;
        so.FindProperty("vietnamese").stringValue = vietnamese;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Chữ lưu trong scene là tiếng Anh, đúng ngôn ngữ mặc định.
        if (go.TryGetComponent(out TMP_Text tmp)) tmp.text = english;
        else if (go.TryGetComponent(out Text legacy)) legacy.text = english;
        return true;
    }

    static bool TryGetEnglish(string vietnamese, out string english)
    {
        if (EnglishByVietnamese.TryGetValue(vietnamese, out english)) return true;
        foreach (string file in Directory.GetFiles("Assets/Puzzles", "*.json"))
        {
            Puzzle puzzle = JsonUtility.FromJson<Puzzle>(File.ReadAllText(file));
            if (puzzle == null || puzzle.nameVi != vietnamese || string.IsNullOrEmpty(puzzle.nameEn)) continue;
            english = puzzle.nameEn;
            return true;
        }
        return false;
    }

    [MenuItem("Carom/Gắn bản dịch vào các scene")]
    public static void AttachToScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        foreach (string path in ScenePaths)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int count = 0;
            foreach (Graphic graphic in Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string text = graphic is TMP_Text tmp ? tmp.text : graphic is Text legacy ? legacy.text : null;
                if (!string.IsNullOrEmpty(text) && Attach(graphic.gameObject, text)) count++;
            }
            if (count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("Gắn bản dịch cho " + count + " chữ trong " + path);
        }
    }
}
