using UnityEngine;

/// <summary>
/// Tiến độ từng thế bi, lưu PlayerPrefs theo id thế (ví dụ "the-001"). Màn giải thế (task 21,
/// <see cref="PuzzleSession"/>) ghi; màn Chọn thế (task 50) đọc để hiện trạng thái và lọc.
/// </summary>
public static class PuzzleProgress
{
    public static bool IsSolved(string puzzleId) => PlayerPrefs.GetInt(Key(puzzleId), 0) != 0;

    public static void SetSolved(string puzzleId, bool solved) => PlayerPrefs.SetInt(Key(puzzleId), solved ? 1 : 0);

    /// <summary>Số lượt ít nhất từng dùng để giải, 0 nếu chưa giải.</summary>
    public static int BestTries(string puzzleId) => PlayerPrefs.GetInt(BestKey(puzzleId), 0);

    /// <summary>Đã đánh ít nhất một cú ở thế này (để hiện "Đang dở").</summary>
    public static bool IsTried(string puzzleId) => PlayerPrefs.GetInt(TriedKey(puzzleId), 0) != 0;

    /// <summary>Giải được sau <paramref name="tries"/> lượt. Giữ số lượt ít nhất.</summary>
    public static void RecordSolved(string puzzleId, int tries)
    {
        SetSolved(puzzleId, true);
        int best = BestTries(puzzleId);
        if (best == 0 || tries < best) PlayerPrefs.SetInt(BestKey(puzzleId), tries);
        MarkTried(puzzleId);
    }

    public static void MarkTried(string puzzleId)
    {
        PlayerPrefs.SetInt(TriedKey(puzzleId), 1);
        PlayerPrefs.Save();
    }

    static string Key(string puzzleId) => "Puzzle.Solved." + puzzleId;
    static string BestKey(string puzzleId) => "Puzzle.BestTries." + puzzleId;
    static string TriedKey(string puzzleId) => "Puzzle.Tried." + puzzleId;
}
