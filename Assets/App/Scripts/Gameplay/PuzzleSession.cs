using System;
using Carom.Core;
using Carom.Shared;
using UnityEngine;

/// <summary>
/// Một lần giải thế bi (task 21): đếm lượt so với <see cref="Puzzle.attempts"/>, sau mỗi cú đợi bi
/// dừng rồi đọc <see cref="ShotResult.scored"/> do Core chấm theo luật 3 băng (App không tự tính
/// lại). Ăn điểm là giải được; hết lượt chưa ăn là hỏng. Mỗi lượt đánh lại từ đúng thế ban đầu.
///
/// Giao diện (<see cref="PuzzleResultPanel"/>, <see cref="ShotHud"/>, <see cref="PauseOverlay"/>)
/// chỉ đọc trạng thái ở đây và gọi các hàm nút bấm, nghe <see cref="Changed"/> để vẽ lại.
///
/// Bài học (task 26) chạy trên cùng màn này: mỗi bước của bài là một thế bi nhỏ không giới hạn
/// lượt, chấm bằng <see cref="LessonJudge"/> thay cho luật 3 băng, đạt thì sang bước sau, xong
/// bước cuối thì ghi <see cref="LessonProgress"/> và mở bài sau.
///
/// Bước của bài bộ số (task 72, <see cref="LessonPart"/>) người chơi tự ngắm, lực và ép phê đặt sẵn; phần Xem mẫu
/// không tính lượt, phần Tự tính phải chọn đúng đáp số mới được đánh. Thẻ và số vẽ ở <see cref="NumberLessonView"/>.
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
    public bool HasNextPuzzle => IsLesson ? !IsLastStep || HasNextLesson : PuzzleIndex < PuzzleCount;

    /// <summary>Bài học đang chơi, null khi đang giải thế.</summary>
    public Lesson Lesson { get; private set; }
    public bool IsLesson => Lesson != null;
    /// <summary>Số thứ tự bài, 1 là bài đầu.</summary>
    public int LessonIndex { get; private set; }
    /// <summary>Bước đang làm, 0 là bước đầu.</summary>
    public int StepIndex { get; private set; }
    public LessonStep Step => IsLesson ? Lesson.steps[StepIndex] : null;
    public bool IsLastStep => IsLesson && StepIndex >= Lesson.steps.Length - 1;
    /// <summary>Bài có sẵn kế tiếp, 0 là hết.</summary>
    public int NextLessonIndex => IsLesson ? LessonProgress.Next(LessonIndex) : 0;
    public bool HasNextLesson => NextLessonIndex > 0;
    /// <summary>Bước của bài bộ số (task 72).</summary>
    public bool IsNumberStep => IsLesson && Step.part != LessonPart.None;
    public bool IsWatching => IsLesson && Step.part == LessonPart.Watch;
    /// <summary>Phần Tự tính: đã chọn đúng đáp số. Giữ qua các lượt của bước.</summary>
    public bool Answered { get; private set; }
    /// <summary>false khi đang xem mẫu hoặc chưa chọn đúng đáp số.</summary>
    public bool CanShoot => !IsLesson || (Step.part != LessonPart.Watch && (Step.part != LessonPart.Solve || Answered));
    /// <summary>Tăng mỗi khi vào một bước hoặc chơi lại từ đầu, để giao diện biết phải bắt đầu lại.</summary>
    public int RunId { get; private set; }
    /// <summary>Lời chấm cú bài học gần nhất.</summary>
    public LessonVerdict LastVerdict { get; private set; }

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

    /// <summary>PuzzleLoader gọi khi vào bàn để học bài số <paramref name="lessonIndex"/>.</summary>
    public void BeginLesson(Lesson lesson, int lessonIndex)
    {
        if (lesson == null || lesson.steps == null || lesson.steps.Length == 0) return;
        Lesson = lesson;
        LessonIndex = lessonIndex;
        StepIndex = 0;
        StartStep();
    }

    void StartStep()
    {
        LessonStep step = Step;
        var puzzle = new Puzzle
        {
            id = Lesson.id + "-" + (StepIndex + 1),
            version = 1,
            physicsVersion = Lesson.physicsVersion,
            nameEn = Lesson.nameEn,
            nameVi = Lesson.nameVi,
            hintEn = step.explainEn,
            hintVi = step.explainVi,
            layout = step.layout,
            cueBall = step.cueBall,
            attempts = 0,
            solutions = new[] { step.solution }
        };
        Begin(puzzle, LessonIndex, LessonProgress.Catalog.Count);
    }

    void StartOver()
    {
        if (shotPlayer != null) shotPlayer.StopPlaying();
        AttemptsUsed = 0;
        LastResult = null;
        HintUsed = false;
        Answered = false;
        RunId++;
        CurrentOutcome = Outcome.None;
        BackToAiming(false);
    }

    void HandleShotFinished(ShotResult result)
    {
        if (Puzzle == null || CurrentOutcome != Outcome.None) return;
        if (IsWatching)
        {
            Changed?.Invoke();
            return;
        }

        AttemptsUsed++;
        LastResult = result;
        ShowingHint = false;

        if (IsLesson)
        {
            Shot shot = shotPlayer != null ? shotPlayer.LastShot : default;
            LastVerdict = LessonJudge.Judge(Lesson, Step, shot, result);
            if (LastVerdict == LessonVerdict.Success)
            {
                CurrentOutcome = Outcome.Solved;
                if (IsLastStep) LessonProgress.MarkDone(LessonIndex);
            }
        }
        else
        {
            if (result.scored) CurrentOutcome = Outcome.Solved;
            else if (AttemptsAllowed > 0 && AttemptsUsed >= AttemptsAllowed) CurrentOutcome = Outcome.Failed;

            if (CurrentOutcome == Outcome.Solved)
            {
                PuzzleProgress.RecordSolved(Puzzle.id, AttemptsUsed);
                if (PuzzleIndex == DailyPuzzle.TodayPuzzleIndex(PuzzleCount)) DailyPuzzle.RecordSolvedToday();
            }
            else PuzzleProgress.MarkTried(Puzzle.id);

            if (CurrentOutcome != Outcome.None) OnAttemptFinished(CurrentOutcome == Outcome.Solved, AttemptsUsed);
        }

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

    /// <summary>Phần Xem mẫu: đặt lại bi rồi cho chạy cú mẫu.</summary>
    public void PlaySample()
    {
        if (!IsWatching || shotPlayer == null || shotPlayer.IsPlaying) return;
        PlaceBalls();
        shotPlayer.Shoot(Step.solution);
    }

    /// <summary>Phần Tự tính: chọn một đáp số, đúng thì được đánh.</summary>
    public bool Answer(double number)
    {
        if (!IsLesson || Step.part != LessonPart.Solve || Math.Abs(number - Step.Answer()) > 1e-6) return false;
        Answered = true;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Quay về phần Xem mẫu gần nhất trước bước này. Bài không có phần đó thì về bước đầu.</summary>
    public void BackToSample()
    {
        if (!IsLesson) return;
        while (StepIndex > 0 && Step.part != LessonPart.Watch) StepIndex--;
        StartStep();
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

    /// <summary>Nút "Thế kế tiếp". Hết thế thì về danh sách. Bài học: bước sau, xong bài thì bài
    /// sau, hết bài thì về danh sách bài học.</summary>
    public void GoToNextPuzzle()
    {
        if (IsLesson)
        {
            if (!IsLastStep) { StepIndex++; StartStep(); }
            else if (HasNextLesson) SceneFlow.GoToLesson(NextLessonIndex);
            else SceneFlow.GoToLessonList();
            return;
        }
        if (HasNextPuzzle) SceneFlow.GoToTable(PuzzleIndex + 1);
        else SceneFlow.GoToPuzzleList();
    }

    /// <summary>Nút "Về danh sách": về Menu, mở sẵn màn Chọn thế (bài học: danh sách bài học).</summary>
    public void GoToPuzzleList()
    {
        if (IsLesson) SceneFlow.GoToLessonList();
        else SceneFlow.GoToPuzzleList();
    }

    void BackToAiming(bool showingHint)
    {
        ShowingHint = showingHint;
        PlaceBalls();
        CurrentPhase = Phase.Aiming;
        if (aimController != null)
        {
            aimController.SetSuspended(IsWatching);
            if (IsNumberStep)
            {
                // Bài bộ số: đánh lại thì giữ hướng vừa ngắm để chỉnh tiếp, ép phê luôn theo cú mẫu.
                Shot sample = Step.solution;
                double angle = AttemptsUsed > 0 && shotPlayer != null ? shotPlayer.LastShot.angle : Step.aimAngle;
                aimController.SetAim(angle, new Vector2((float)(sample.sideSpin / TableSpec.MaxSpinOffset), (float)(sample.topSpin / TableSpec.MaxSpinOffset)));
            }
            // Bài học: mỗi lượt về đúng hướng đặt sẵn, người chơi chỉ chỉnh điểm chạm và lực.
            else if (IsLesson && !showingHint) aimController.SetAim(Step.aimAngle, Vector2.zero);
        }
        Changed?.Invoke();
    }

    void PlaceBalls()
    {
        if (Puzzle != null) PlaceBalls(Puzzle.layout);
    }

    /// <summary>Đặt ba bi vào đúng chỗ. Trận Ranked (task 66) gọi trước mỗi lượt.</summary>
    public void PlaceBalls(BallLayout layout)
    {
        SetPosition(whiteBall, layout.white);
        SetPosition(yellowBall, layout.yellow);
        SetPosition(redBall, layout.red);
    }

    public Transform CueBallTransform(BallId id) => id == BallId.Yellow ? yellowBall : whiteBall;

    static void SetPosition(Transform ball, Vec3 position)
    {
        if (ball == null) return;
        ball.position = new Vector3((float)position.x, (float)(position.y + TableSpec.BallCenterHeight), (float)position.z);
        ball.rotation = Quaternion.identity;
    }

    /// <summary>Tên thế theo ngôn ngữ đang chọn.</summary>
    public string PuzzleName => Puzzle == null ? ""
        : IsNumberStep ? UiText.Pick(Lesson.nameEn, Lesson.nameVi)
        : IsLesson ? LessonProgress.Label(LessonIndex) + " · " + UiText.Pick(Lesson.nameEn, Lesson.nameVi)
        : UiText.Pick(Puzzle.nameEn, Puzzle.nameVi);

    /// <summary>"Còn 2 lượt" / "2 tries left", hoặc "Lượt 3" khi không giới hạn.</summary>
    public string TriesLeftText()
    {
        if (IsLesson)
        {
            string count = (StepIndex + 1) + "/" + Lesson.steps.Length;
            return UiText.Pick("Step " + count + " · " + Step.titleEn, "Bước " + count + " · " + Step.titleVi);
        }
        if (AttemptsAllowed <= 0) return UiText.Pick("Try " + (AttemptsUsed + 1), "Lượt " + (AttemptsUsed + 1));
        int left = AttemptsLeft;
        return UiText.Pick(left == 1 ? "1 try left" : left + " tries left", "Còn " + left + " lượt");
    }
}
