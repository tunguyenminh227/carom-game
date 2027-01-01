using System.Collections.Generic;
using Carom.Core;
using UnityEngine;

/// <summary>
/// Các bài học (task 26, 72): danh mục theo chương ở Resources/LessonCatalog.json, mỗi bài một file JSON ở
/// Resources/Lessons/bai-hoc-n.json. Bài chưa có file thì danh sách ghi "Sắp có". Tiến độ lưu PlayerPrefs theo tên
/// file: xong bài nào thì mở bài sau trong chương, bài đầu mỗi chương luôn mở.
///
/// Bài thử: bai-thu-n.json đứng tạm vào chỗ bài n khi chưa có bai-hoc-n.json, chỉ trong Editor và bản
/// Development Build. Tiến độ của bài thử lưu riêng nên không tính vào bài thật sau này.
/// </summary>
public static class LessonProgress
{
    static LessonCatalog catalog;
    static readonly Dictionary<int, string> ids = new Dictionary<int, string>();

    public static LessonCatalog Catalog
    {
        get
        {
            if (catalog != null) return catalog;
            var file = Resources.Load<TextAsset>("LessonCatalog");
            catalog = file != null ? JsonUtility.FromJson<LessonCatalog>(file.text) : new LessonCatalog();
            return catalog;
        }
    }

    static bool TrialAllowed => Application.isEditor || Debug.isDebugBuild;

    /// <summary>Tên file của bài, null là chưa có bài.</summary>
    static string Id(int index)
    {
        if (ids.TryGetValue(index, out string id)) return id;
        if (Exists("bai-hoc-" + index)) id = "bai-hoc-" + index;
        else if (TrialAllowed && Exists("bai-thu-" + index)) id = "bai-thu-" + index;
        ids[index] = id;
        return id;
    }

    static bool Exists(string id) => Resources.Load<TextAsset>("Lessons/" + id) != null;

    public static bool IsAvailable(int index) => index >= 1 && index <= Catalog.Count && Id(index) != null;

    public static bool IsTrial(int index) => IsAvailable(index) && Id(index).StartsWith("bai-thu-");

    /// <summary>Bài số <paramref name="index"/> (1-based), null nếu không có file.</summary>
    public static Lesson Load(int index)
    {
        if (!IsAvailable(index)) return null;
        return JsonUtility.FromJson<Lesson>(Resources.Load<TextAsset>("Lessons/" + Id(index)).text);
    }

    public static bool IsDone(int index) => IsAvailable(index) && PlayerPrefs.GetInt(DoneKey(index), 0) != 0;

    public static bool IsUnlocked(int index) => Catalog.IsUnlocked(index, IsAvailable, IsDone);

    /// <summary>Bài phải xong để mở bài này, 0 là không cần.</summary>
    public static int Requires(int index) => Catalog.Requires(index, IsAvailable);

    /// <summary>Bài có sẵn kế tiếp, 0 là hết.</summary>
    public static int Next(int index) => Catalog.Next(index, IsAvailable);

    /// <summary>Bài đầu tiên chưa xong; xong hết thì 0.</summary>
    public static int NextToLearn()
    {
        for (int i = Next(0); i > 0; i = Next(i)) if (!IsDone(i)) return i;
        return 0;
    }

    public static void MarkDone(int index)
    {
        PlayerPrefs.SetInt(DoneKey(index), 1);
        PlayerPrefs.Save();
    }

    /// <summary>Số bài chơi được, không tính bài sắp có.</summary>
    public static int AvailableCount => CountWhere(IsAvailable);

    public static int DoneCount => CountWhere(IsDone);

    static int CountWhere(System.Predicate<int> match)
    {
        int count = 0;
        for (int i = 1; i <= Catalog.Count; i++) if (match(i)) count++;
        return count;
    }

    /// <summary>"Bài 1" / "Lesson 1".</summary>
    public static string Label(int index) => UiText.Pick("Lesson ", "Bài ") + index;

    static string DoneKey(int index) => "Lesson.Done." + Id(index);
}
