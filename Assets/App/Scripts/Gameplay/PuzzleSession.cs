using System;
using Carom.Shared;
using UnityEngine;

/// <summary>
/// Một lần giải thế bi (task 21): đếm lượt so với <see cref="Puzzle.attempts"/>, sau mỗi cú đợi bi
/// dừng rồi đọc <see cref="ShotResult.scored"/> do Core chấm theo luật 3 băng (App không tự tính
/// lại). Ăn điểm là giải được; hết lượt chưa ăn là hỏng. Mỗi lượt đánh lại từ đúng thế ban đầu.
///
/// Giao diện (<see cref="PuzzleResultPanel"/>, <see cref="ShotHud"/>, <see cref="PauseOverlay"/>)
/// chỉ đọc trạng thái ở đây và gọi các hàm nút bấm, nghe <see cref="Changed"/> để vẽ lại.
/// </summary>
public class PuzzleSession : MonoBehaviour
{
    public enum Phase
    {
        /// <summary>Đang ngắm (kể cả lúc bi đang chạy, xem <see cref="ShotPlayer.IsPlaying"/>).</summary>
        Aiming,
        /// <summary>Bi đã dừng, đang hiện kết quả cú vừa đánh và các nút hành động.</summary>
        Result
    }

    public enum Outcome
    {
        /// <summary>Còn đang giải.</summary>
        None,
        Solved,
        /// <summary>Hết lượt mà chưa ăn điểm.</summary>
        Failed
    }

    [SerializeField] ShotPlayer shotPlayer;
    [SerializeField] AimController aimController;
    [SerializeField] Transform whiteBall;
    [SerializeField] Transform yellowBall;
    [SerializeField] Transform redBall;

    /// <summary>Báo mỗi khi trạng thái đổi (vào thế, xong một cú, đánh tiếp, gợi ý...).</summary>
    public event Action Changed;

    public Puzzle Puzzle { get; private set; }
    /// <summary>Số thứ tự thế theo màn Chọn thế, 1 là thế đầu.</summary>
    public int PuzzleIndex { get; private set; }
    public int PuzzleCount { get; private set; }

    public Phase CurrentPhase { get; private set; } = Phase.Aiming;
    public Outcome CurrentOutcome { get; private set; } = Outcome.None;

    /// <summary>Số cú thật đã đánh trong lần giải này (không tính xem lại).</summary>
    public int AttemptsUsed { get; private set; }
    /// <summary>Số lượt của thế. 0 trong JSON nghĩa là không giới hạn.</summary>
    public int AttemptsAllowed => Puzzle != null ? Puzzle.attempts : 0;
    public int AttemptsLeft => AttemptsAllowed > 0 ? Math.Max(0, AttemptsAllowed - AttemptsUsed) : int.MaxValue;

    /// <summary>Kết quả cú thật gần nhất, null nếu chưa đánh cú nào.</summary>
    public ShotResult LastResult { get; private set; }

    /// <summary>Đã xem gợi ý trong lần giải này chưa (Elo có thể cần sau).</summary>
    public bool HintUsed { get; private set; }
    /// <summary>Đang ngắm theo gợi ý: thẻ dưới bàn hiện lời gợi ý.</summary>
    public bool ShowingHint { get; private set; }

    public bool HasHint => Puzzle != null && Puzzle.solutions != null && Puzzle.solutions.Length > 0;
    public bool HasNextPuzzle => PuzzleIndex < PuzzleCount;

    void OnEnable()
    {
        if (shotPlayer != null) shotPlayer.OnShotFinished += HandleShotFinished;
    }

    void OnDisable()
    {
        if (shotPlayer != null) shotPlayer.OnShotFinished -= HandleShotFinished;
    }

    /// <summary>PuzzleLoader gọi khi vào bàn. Đặt bi theo thế và bắt đầu đếm lượt từ 0.</summary>
    public void Begin(Puzzle puzzle, int puzzleIndex, int puzzleCount)
    {
        Puzzle = puzzle;
        PuzzleIndex = puzzleIndex;
        PuzzleCount = puzzleCount;

        if (aimController != null)
        {
            Transform cueTransform = puzzle.cueBall == BallId.Yellow ? yellowBall : whiteBall;
            aimController.SetCueBall(cueTransform, puzzle.cueBall);
        }
        StartOver();
    }

    void StartOver()
    {
        if (shotPlayer != null) shotPlayer.StopPlaying();
        AttemptsUsed = 0;
        LastResult = null;
        HintUsed = false;
        CurrentOutcome = Outcome.None;
        BackToAiming(false);
    }

    void HandleShotFinished(ShotResult result)
    {
        if (Puzzle == null || CurrentOutcome != Outcome.None) return;

        AttemptsUsed++;
        LastResult = result;
        ShowingHint = false;

        if (result.scored) CurrentOutcome = Outcome.Solved;
        else if (AttemptsAllowed > 0 && AttemptsUsed >= AttemptsAllowed) CurrentOutcome = Outcome.Failed;

        if (CurrentOutcome == Outcome.Solved) PuzzleProgress.RecordSolved(Puzzle.id, AttemptsUsed);
        else PuzzleProgress.MarkTried(Puzzle.id);

        if (CurrentOutcome != Outcome.None) OnAttemptFinished(CurrentOutcome == Outcome.Solved, AttemptsUsed);

        CurrentPhase = Phase.Result;
        if (aimController != null) aimController.SetSuspended(true);
        Changed?.Invoke();
    }

    /// <summary>
    /// Chỗ DUY NHẤT biết một lần giải thế đã xong: giải được, hoặc hết lượt. Gọi đúng một lần cho
    /// mỗi lần giải; bỏ dở giữa chừng (về menu, chơi lại thế) thì không gọi.
    ///
    /// Nối Elo (task 23, đang ở nhánh a/elo, chưa gộp) vào đây, ví dụ:
    /// <c>RatingFile.RecordAndSave(path, book, Puzzle, solved, shotsUsed)</c>.
    /// </summary>
    void OnAttemptFinished(bool solved, int shotsUsed)
    {
        Debug.Log($"Thế {Puzzle.id}: {(solved ? "giải được" : "hỏng")} sau {shotsUsed} lượt" +
            (HintUsed ? ", có xem gợi ý." : "."));
    }

    /// <summary>Nút "Đánh tiếp": đặt lại thế ban đầu, về ngắm.</summary>
    public void NextShot()
    {
        if (CurrentPhase != Phase.Result || CurrentOutcome != Outcome.None) return;
        BackToAiming(false);
    }

    /// <summary>Nút "Gợi ý": đặt lại thế, xoay hướng ngắm và điểm chạm theo lời giải mẫu đầu
    /// tiên (task 19, 20). Lực thì chỉ ghi bằng chữ, người chơi tự kéo.</summary>
    public void ShowHint()
    {
        if (!HasHint || CurrentOutcome != Outcome.None || (shotPlayer != null && shotPlayer.IsPlaying)) return;

        HintUsed = true;
        BackToAiming(true);
        Shot solution = Puzzle.solutions[0];
        if (aimController != null)
        {
            var offset = new Vector2((float)(solution.sideSpin / TableSpec.MaxSpinOffset),
                (float)(solution.topSpin / TableSpec.MaxSpinOffset));
            aimController.SetAim(solution.angle, offset);
        }
        Changed?.Invoke();
    }

    /// <summary>Lực của lời giải mẫu, theo thang 0–100% của thanh lực.</summary>
    public int HintPowerPercent()
    {
        if (!HasHint || aimController == null) return 0;
        return Mathf.RoundToInt(aimController.PowerForSpeed(Puzzle.solutions[0].speed) * 100f);
    }

    /// <summary>Nút "Chơi lại thế" (màn kết quả và Tạm dừng): lượt về 0.</summary>
    public void Restart()
    {
        if (Puzzle == null) return;
        StartOver();
    }

    /// <summary>Nút "Thế kế tiếp". Hết thế thì về danh sách.</summary>
    public void GoToNextPuzzle()
    {
        if (HasNextPuzzle) SceneFlow.GoToTable(PuzzleIndex + 1);
        else SceneFlow.GoToPuzzleList();
    }

    /// <summary>Nút "Về danh sách": về Menu, mở sẵn màn Chọn thế.</summary>
    public void GoToPuzzleList() => SceneFlow.GoToPuzzleList();

    void BackToAiming(bool showingHint)
    {
        ShowingHint = showingHint;
        PlaceBalls();
        CurrentPhase = Phase.Aiming;
        if (aimController != null) aimController.SetSuspended(false);
        Changed?.Invoke();
    }

    void PlaceBalls()
    {
        if (Puzzle == null) return;
        SetPosition(whiteBall, Puzzle.layout.white);
        SetPosition(yellowBall, Puzzle.layout.yellow);
        SetPosition(redBall, Puzzle.layout.red);
    }

    static void SetPosition(Transform ball, Vec3 position)
    {
        if (ball == null) return;
        ball.position = new Vector3((float)position.x, (float)(position.y + TableSpec.BallCenterHeight), (float)position.z);
        ball.rotation = Quaternion.identity;
    }

    /// <summary>Tên thế theo ngôn ngữ đang chọn.</summary>
    public string PuzzleName => Puzzle == null ? "" : UiText.Pick(Puzzle.nameEn, Puzzle.nameVi);

    /// <summary>"Còn 2 lượt" / "2 tries left", hoặc "Lượt 3" khi không giới hạn.</summary>
    public string TriesLeftText()
    {
        if (AttemptsAllowed <= 0) return UiText.Pick("Try " + (AttemptsUsed + 1), "Lượt " + (AttemptsUsed + 1));
        int left = AttemptsLeft;
        return UiText.Pick(left == 1 ? "1 try left" : left + " tries left", "Còn " + left + " lượt");
    }
}
