using Carom.Core;
using UnityEngine;

/// <summary>
/// Các bài học (task 26): mỗi bài một file JSON ở Assets/App/Resources/Lessons/bai-hoc-n.json,
/// đọc bằng <see cref="Resources"/> nên không cần nối tham chiếu trong scene. Tiến độ lưu
/// PlayerPrefs: xong bài nào thì mở bài sau.
/// </summary>
public static class LessonProgress
{
    public const int Count = 3;

    /// <summary>Bài số <paramref name="index"/> (1-based), null nếu không có file.</summary>
    public static Lesson Load(int index)
    {
        var file = Resources.Load<TextAsset>("Lessons/" + Id(index));
        return file != null ? JsonUtility.FromJson<Lesson>(file.text) : null;
    }

    public static string Id(int index) => "bai-hoc-" + index;

    public static bool IsDone(int index) => PlayerPrefs.GetInt(DoneKey(index), 0) != 0;

    /// <summary>Bài 1 luôn mở; bài sau mở khi bài trước đã xong.</summary>
    public static bool IsUnlocked(int index) => index <= 1 || IsDone(index - 1);

    public static void MarkDone(int index)
    {
        PlayerPrefs.SetInt(DoneKey(index), 1);
        PlayerPrefs.Save();
    }

    public static int DoneCount
    {
        get
        {
            int count = 0;
            for (int i = 1; i <= Count; i++) if (IsDone(i)) count++;
            return count;
        }
    }

    /// <summary>"Bài 1" / "Lesson 1".</summary>
    public static string Label(int index) => UiText.Pick("Lesson ", "Bài ") + index;

    static string DoneKey(int index) => "Lesson.Done." + Id(index);
}
