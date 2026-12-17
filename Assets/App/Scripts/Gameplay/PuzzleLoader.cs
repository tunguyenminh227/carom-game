using Carom.Shared;
using UnityEngine;

/// <summary>
/// Đặt bi theo thế đã chọn ở màn Chọn thế (task 50), dựa vào
/// <see cref="SceneFlow.PendingPuzzleIndex"/>. Chỉ đặt vị trí ba bi và chọn bi cái — đếm
/// lượt, gợi ý, kết quả thuộc task 21 (chưa làm, đang chờ task 18).
/// </summary>
public class PuzzleLoader : MonoBehaviour
{
    [Tooltip("Theo đúng thứ tự hiển thị ở màn Chọn thế: phần tử 0 là thế 1 (the-001)...")]
    [SerializeField] TextAsset[] puzzleFiles;
    [SerializeField] Transform whiteBall;
    [SerializeField] Transform yellowBall;
    [SerializeField] Transform redBall;
    [SerializeField] AimController aimController;
    [SerializeField] ShotHud hud;

    void Start()
    {
        int index = SceneFlow.PendingPuzzleIndex;
        if (puzzleFiles == null || index < 1 || index > puzzleFiles.Length) return;

        TextAsset file = puzzleFiles[index - 1];
        if (file == null) return;

        Puzzle puzzle = JsonUtility.FromJson<Puzzle>(file.text);
        if (puzzle == null) return;

        SetPosition(whiteBall, puzzle.layout.white);
        SetPosition(yellowBall, puzzle.layout.yellow);
        SetPosition(redBall, puzzle.layout.red);

        if (aimController != null)
        {
            Transform cueTransform = puzzle.cueBall == BallId.Yellow ? yellowBall : whiteBall;
            aimController.SetCueBall(cueTransform, puzzle.cueBall);
        }
        if (hud != null) hud.ShowPuzzle(puzzle);
    }

    static void SetPosition(Transform ball, Vec3 position)
    {
        if (ball == null) return;
        ball.position = new Vector3((float)position.x, (float)(position.y + TableSpec.BallCenterHeight), (float)position.z);
    }
}
