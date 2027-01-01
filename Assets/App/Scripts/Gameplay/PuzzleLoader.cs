using Carom.Core;
using Carom.Shared;
using UnityEngine;

/// <summary>
/// Đọc thế đã chọn ở màn Chọn thế (task 50), dựa vào <see cref="SceneFlow.PendingPuzzleIndex"/>,
/// rồi giao cho <see cref="PuzzleSession"/> đặt bi, chọn bi cái và đếm lượt (task 21). Vào để học
/// bài (<see cref="SceneFlow.PendingLessonIndex"/>, task 26) thì đọc bài từ <see cref="LessonProgress"/>.
/// </summary>
public class PuzzleLoader : MonoBehaviour
{
    [Tooltip("Theo đúng thứ tự hiển thị ở màn Chọn thế: phần tử 0 là thế 1 (the-001)...")]
    [SerializeField] TextAsset[] puzzleFiles;
    [SerializeField] PuzzleSession session;

    void Start()
    {
        // Trận Ranked (task 66): giao diện và luật nằm trong prefab riêng, không có thế bi.
        if (SceneFlow.PendingRanked && RankedMatch.TryCreate(session)) return;

        // Bài học (task 26): đọc từ Resources, không dùng danh sách thế bi.
        int lessonIndex = SceneFlow.PendingLessonIndex;
        if (lessonIndex > 0)
        {
            Lesson lesson = LessonProgress.Load(lessonIndex);
            if (lesson != null && session != null)
            {
                session.BeginLesson(lesson, lessonIndex);
                if (!TryGetComponent(out LessonPointer _)) gameObject.AddComponent<LessonPointer>().Init(session);
                if (session.IsNumberStep) NumberLessonView.Create(session);
            }
            return;
        }

        int index = SceneFlow.PendingPuzzleIndex;
        if (puzzleFiles == null || index < 1 || index > puzzleFiles.Length) return;

        TextAsset file = puzzleFiles[index - 1];
        if (file == null) return;

        Puzzle puzzle = JsonUtility.FromJson<Puzzle>(file.text);
        if (puzzle == null) return;

        if (session != null) session.Begin(puzzle, index, puzzleFiles.Length);
    }
}
