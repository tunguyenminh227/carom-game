using Carom.Shared;
using UnityEngine;

/// <summary>
/// Đọc thế đã chọn ở màn Chọn thế (task 50), dựa vào <see cref="SceneFlow.PendingPuzzleIndex"/>,
/// rồi giao cho <see cref="PuzzleSession"/> đặt bi, chọn bi cái và đếm lượt (task 21).
/// </summary>
public class PuzzleLoader : MonoBehaviour
{
    [Tooltip("Theo đúng thứ tự hiển thị ở màn Chọn thế: phần tử 0 là thế 1 (the-001)...")]
    [SerializeField] TextAsset[] puzzleFiles;
    [SerializeField] PuzzleSession session;

    void Start()
    {
        int index = SceneFlow.PendingPuzzleIndex;
        if (puzzleFiles == null || index < 1 || index > puzzleFiles.Length) return;

        TextAsset file = puzzleFiles[index - 1];
        if (file == null) return;

        Puzzle puzzle = JsonUtility.FromJson<Puzzle>(file.text);
        if (puzzle == null) return;

        if (session != null) session.Begin(puzzle, index, puzzleFiles.Length);
    }
}
