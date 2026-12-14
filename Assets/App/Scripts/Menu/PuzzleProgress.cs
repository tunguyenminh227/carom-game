using UnityEngine;

/// <summary>
/// Trạng thái đã giải của từng thế bi, lưu PlayerPrefs theo id thế (ví dụ "the-001"). Task 21
/// (màn chơi thật, chưa làm — đang chờ task 18) sẽ là nơi ghi "đã giải" khi người chơi giải
/// xong; ở đây chỉ đọc để hiện trạng thái và lọc ở màn Chọn thế (task 50).
/// </summary>
public static class PuzzleProgress
{
    public static bool IsSolved(string puzzleId) => PlayerPrefs.GetInt(Key(puzzleId), 0) != 0;

    public static void SetSolved(string puzzleId, bool solved) => PlayerPrefs.SetInt(Key(puzzleId), solved ? 1 : 0);

    static string Key(string puzzleId) => "Puzzle.Solved." + puzzleId;
}
