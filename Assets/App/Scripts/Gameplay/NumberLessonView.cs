using Carom.Core;
using Carom.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn bài bộ số (task 72): thẻ phép tính, các nút và ba phần Xem mẫu, Làm theo, Tự tính. Luật (bước, lượt, chấm)
/// nằm ở <see cref="PuzzleSession"/>, số và đường trên bàn ở <see cref="NumberLessonTable"/>. Nội dung lấy hết từ
/// JSON của bài nên bài mới chỉ cần thêm file.
///
/// Prefab Resources/NumberLesson, <see cref="PuzzleLoader"/> tạo khi vào bài nên không sửa scene CaromTable.
/// Canvas nằm dưới Canvas của trận, để Tạm dừng và Cài đặt vẫn phủ lên trên.
/// </summary>
[DefaultExecutionOrder(100)] // vẽ số sau khi ShotCamera đặt camera
public class NumberLessonView : MonoBehaviour
{
    const string PrefabPath = "NumberLesson";
    // Cùng khoá với ShotCamera.
    const string TopDownKey = "Camera.TopDown";
    const float CardSlide = 24f, CardSeconds = 0.3f;

    static readonly Color UnknownColor = new Color(0.95f, 0.89f, 0.76f, 0.55f);

    [System.Serializable]
    public class TermView
    {
        public GameObject root;
        public TextMeshProUGUI op, label, value;
        public Image frame;
    }

    [SerializeField] NumberLessonTable table;
    [SerializeField] CanvasGroup screen;

    [Header("Thẻ")]
    [SerializeField] RectTransform card;
    [SerializeField] Image cardPlate;
    [SerializeField] Sprite woodPlate, winePlate;
    [SerializeField] GameObject cardIcon;
    [SerializeField] Image cardIconImage;
    [SerializeField] Sprite doneIcon, missIcon;
    [SerializeField] TextMeshProUGUI say, detail;
    [SerializeField] GameObject termRow;
    [SerializeField] TermView[] terms;

    [Header("Chọn đáp số")]
    [SerializeField] GameObject choiceRow;
    [SerializeField] Button[] choices;

    [Header("Nút")]
    [SerializeField] Button nextButton;
    [SerializeField] Button altButton;
    [SerializeField] TextMeshProUGUI nextLabel, altLabel;

    PuzzleSession session;
    ShotPlayer shotPlayer;
    AimController aim;
    PauseOverlay pause;

    int runId = -1, frame;
    double wrongChoice = double.NaN;
    bool playing;
    float shotTime, cardTime = CardSeconds;
    string shownCard;
    float sayLeft, sayRight;

    /// <summary>Lực kéo, ép phê đặt sẵn và nhìn từ trên xuống. Người chơi vẫn đổi góc camera được.</summary>
    public static void Create(PuzzleSession session)
    {
        var prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("Thiếu prefab Resources/" + PrefabPath + ". Chạy menu Carom/Bài học/Dựng màn bài bộ số.");
            return;
        }
        Instantiate(prefab).GetComponent<NumberLessonView>().Begin(session);
    }

    void Begin(PuzzleSession owner)
    {
        session = owner;
        shotPlayer = FindAnyObjectByType<ShotPlayer>();
        aim = FindAnyObjectByType<AimController>();
        pause = FindAnyObjectByType<PauseOverlay>();
        var picker = FindAnyObjectByType<ContactPointPicker>();
        if (picker != null) picker.enabled = false; // ép phê đặt sẵn, không kéo được

        var shotCamera = FindAnyObjectByType<ShotCamera>();
        if (shotCamera != null && !shotCamera.TopDown)
        {
            // Bài học mở ở góc cao nhưng không đổi góc người chơi đã chọn cho các màn khác.
            shotCamera.ToggleView();
            PlayerPrefs.SetInt(TopDownKey, 0);
        }

        sayLeft = say.rectTransform.offsetMin.x;
        sayRight = say.rectTransform.offsetMax.x;
        nextButton.onClick.AddListener(OnNext);
        altButton.onClick.AddListener(OnAlt);
        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;
            choices[i].onClick.AddListener(() => OnChoice(index));
        }
        session.Changed += Redraw;
        UiText.Changed += Redraw;
        shotPlayer.OnShotStarted += OnShotStarted;
        shotPlayer.OnShotEnded += OnShotEnded;
        Redraw();
    }

    void OnDestroy()
    {
        UiText.Changed -= Redraw;
        if (session != null) session.Changed -= Redraw;
        if (shotPlayer == null) return;
        shotPlayer.OnShotStarted -= OnShotStarted;
        shotPlayer.OnShotEnded -= OnShotEnded;
    }

    LessonStep Step => session.Step;
    WatchFrame Frame => Step.frames[frame];
    bool ShowingResult => session.CurrentPhase == PuzzleSession.Phase.Result;
    bool Solved => session.CurrentOutcome == PuzzleSession.Outcome.Solved;
    bool Choosing => Step.part == LessonPart.Solve && !session.Answered;

    void OnShotStarted(ShotResult result)
    {
        playing = true;
        shotTime = 0f;
        table.Shot = result;
        Redraw();
    }

    void OnShotEnded()
    {
        playing = false;
        shotTime = float.MaxValue;
        Redraw();
    }

    // ---------------------------------------------------------------- nút

    void OnNext()
    {
        if (playing) return;
        if (session.IsWatching)
        {
            if (frame + 1 >= Step.frames.Length)
            {
                session.GoToNextPuzzle();
                return;
            }
            frame++;
            if (Frame.play) session.PlaySample();
            else Redraw();
        }
        else if (Solved) session.GoToNextPuzzle();
        else session.NextShot();
    }

    void OnAlt()
    {
        if (playing) return;
        if (session.IsWatching) session.PlaySample();
        else if (!Solved) session.BackToSample();
        else if (session.IsLastStep) session.GoToPuzzleList();
        else session.Restart();
    }

    void OnChoice(int index)
    {
        if (session.Answer(Step.choices[index])) return;
        wrongChoice = Step.choices[index];
        Redraw();
    }

    // ---------------------------------------------------------------- thẻ

    void Redraw()
    {
        if (session == null || !session.IsNumberStep) return;
        if (runId != session.RunId)
        {
            runId = session.RunId;
            frame = 0;
            wrongChoice = double.NaN;
            table.Begin(session.Lesson, Step);
        }
        // Về ngắm lại, hay xem lại từ đầu, thì bỏ đường của cú trước.
        if (!playing && !ShowingResult && !(session.IsWatching && Frame.play)) table.Shot = null;

        // Lực đặt sẵn đổi theo từng bước vì mỗi cú mẫu một lực.
        var bar = FindAnyObjectByType<PowerPullBar>();
        if (bar != null) bar.FixedPower = aim.PowerForSpeed(Step.solution.speed);

        cardIcon.SetActive(false);
        choiceRow.SetActive(false);
        string next = "", alt = "";
        if (session.IsWatching)
        {
            Say(UiText.Pick(Frame.textEn, Frame.textVi), "", Frame.values.Length > 0 ? Frame.values : null, Frame.unknown, Frame.now);
            bool last = frame + 1 >= Step.frames.Length;
            // Sau phần xem có thể là một phần xem nữa, chưa tới lượt người chơi.
            LessonStep following = last && !session.IsLastStep ? session.Lesson.steps[session.StepIndex + 1] : null;
            next = following != null && following.part == LessonPart.Watch ? UiText.Pick(following.titleEn, following.titleVi)
                : last ? UiText.Pick("Your Turn", "Tới lượt bạn")
                : Step.frames[frame + 1].play ? UiText.Pick("Play", "Chạy thử") : UiText.Pick("Next", "Tiếp");
            if (Frame.play) alt = UiText.Pick("Replay", "Xem lại");
        }
        else if (ShowingResult) DrawResult(out next, out alt);
        else if (Choosing) DrawChoices();
        else if (Step.part == LessonPart.Solve) Say(UiText.Pick("Correct! Now take the shot.", "Đúng! Giờ đánh thử nhé."), "");
        else Say(UiText.Pick(Step.goalEn, Step.goalVi), "");

        // Đang đánh thì thẻ tắt cho dễ nhìn bàn, cú mẫu thì vẫn để lại lời.
        card.gameObject.SetActive(!playing || session.IsWatching);
        ShowButton(nextButton, nextLabel, playing ? "" : next);
        ShowButton(altButton, altLabel, playing ? "" : alt);
    }

    static void ShowButton(Button button, TextMeshProUGUI label, string text)
    {
        button.gameObject.SetActive(text != "");
        label.text = text;
    }

    /// <summary>Lời ở trên, dưới là phép tính, hoặc <paramref name="sub"/> nếu có.</summary>
    void Say(string text, string sub, double[] values = null, int[] unknown = null, int now = -1, bool bad = false)
    {
        // Thẻ mới thì trượt nhẹ từ trên xuống.
        string key = runId + "/" + frame + "/" + text + sub;
        if (key != shownCard) cardTime = 0f;
        shownCard = key;

        say.text = text;
        detail.text = sub;
        cardPlate.sprite = bad ? winePlate : woodPlate;
        bool showTerms = sub == "" && Step.terms.Length > 0;
        termRow.SetActive(showTerms);
        detail.gameObject.SetActive(sub != "");
        PlaceText(cardIcon.activeSelf ? 108f : 0f, 0f);
        if (!showTerms) return;

        for (int i = 0; i < terms.Length; i++)
        {
            TermView item = terms[i];
            bool used = i < Step.terms.Length;
            item.root.SetActive(used);
            if (!used) continue;
            LessonTerm term = Step.terms[i];
            NumberScale scale = LessonNumbers.Find(session.Lesson, term.scale);
            Color color = NumberLessonTable.Parse(scale != null ? scale.color : term.color);
            bool hidden = unknown != null && System.Array.IndexOf(unknown, i) >= 0;
            double value = values != null ? values[i] : term.value;

            // Font không có dấu ÷.
            item.op.text = term.op == "-" ? "–" : term.op == "/" ? UiText.Pick("/", ":") : term.op;
            item.op.gameObject.SetActive(term.op != "");
            // Tên riêng của số hạng thay tên thang, ví dụ "Lùi".
            item.label.text = scale != null && term.nameEn == "" ? UiText.Pick(scale.nameEn, scale.nameVi) : UiText.Pick(term.nameEn, term.nameVi);
            item.label.gameObject.SetActive(item.label.text != "");
            item.value.text = hidden ? "?" : NumberLessonTable.Show(value);
            item.value.color = hidden ? UnknownColor : color;
            item.frame.enabled = i == now;
            item.frame.color = color;
        }
        FitTermRow();
    }

    /// <summary>Phép tính dài hơn thẻ (có số bù, màn 4:3) thì thu nhỏ cả dòng, không để chữ chồng lên nhau.</summary>
    void FitTermRow()
    {
        var row = (RectTransform)termRow.transform;
        LayoutRebuilder.ForceRebuildLayoutImmediate(row);
        float width = row.rect.width, needed = LayoutUtility.GetPreferredWidth(row);
        bool tooLong = width > 0f && needed > width;
        row.localScale = tooLong ? Vector3.one * (width / needed) : Vector3.one;
        if (!tooLong) return;
        float extra = (needed - width) / 2f;
        row.offsetMin -= new Vector2(extra, 0f);
        row.offsetMax += new Vector2(extra, 0f);
    }

    void PlaceText(float left, float right)
    {
        foreach (RectTransform rect in new[] { say.rectTransform, detail.rectTransform, (RectTransform)termRow.transform })
        {
            rect.offsetMin = new Vector2(sayLeft + left, rect.offsetMin.y);
            rect.offsetMax = new Vector2(sayRight - right, rect.offsetMax.y);
        }
    }

    void DrawChoices()
    {
        bool wrong = !double.IsNaN(wrongChoice);
        Say(UiText.Pick(Step.goalEn, Step.goalVi), wrong
            ? UiText.Pick("Not quite. Check with the cue.", "Chưa đúng. Xoay cơ ướm lại.")
            : UiText.Pick(Step.explainEn, Step.explainVi), bad: wrong);
        choiceRow.SetActive(true);
        PlaceText(0f, ((RectTransform)choiceRow.transform).rect.width + 20f);
        for (int i = 0; i < choices.Length; i++)
        {
            bool used = i < Step.choices.Length;
            choices[i].gameObject.SetActive(used);
            if (!used) continue;
            var label = choices[i].GetComponentInChildren<TextMeshProUGUI>();
            label.text = NumberLessonTable.Show(Step.choices[i]);
            // Số lẻ như 2,5 dài hơn: lấn ra lề nút để chữ không nhỏ hơn hẳn số nguyên bên cạnh.
            label.margin = label.text.Length > 2 ? new Vector4(-18f, 0f, -18f, 0f) : Vector4.zero;
            choices[i].interactable = Step.choices[i] != wrongChoice;
        }
    }

    void DrawResult(out string next, out string alt)
    {
        cardIcon.SetActive(true);
        cardIconImage.sprite = Solved ? doneIcon : missIcon;
        if (Solved)
        {
            string text = UiText.Pick(Step.successEn, Step.successVi);
            if (session.IsLastStep && session.HasNextLesson)
            {
                string label = LessonProgress.Label(session.NextLessonIndex);
                text = UiText.Pick("Lesson done! " + label + " is unlocked.", "Xong bài! Đã mở " + label + ".");
            }
            Say(text, "");
            next = !session.IsLastStep ? UiText.Pick(session.Lesson.steps[session.StepIndex + 1].titleEn, session.Lesson.steps[session.StepIndex + 1].titleVi)
                : session.HasNextLesson ? UiText.Pick("Next Lesson", "Bài tiếp") : UiText.Pick("Finish", "Xong");
            alt = session.IsLastStep && session.HasNextLesson ? UiText.Pick("Lessons", "Về bài học")
                : session.IsLastStep ? "" : UiText.Pick("Try Again", "Đánh lại");
            return;
        }
        MissText(out string say, out string sub);
        Say(say, sub, bad: true);
        next = UiText.Pick("Try Again", "Đánh lại");
        alt = UiText.Pick("See Sample", "Xem mẫu");
    }

    /// <summary>Nói đánh vào số nào, trúng số nào, rồi nên chỉnh về phía nào.</summary>
    void MissText(out string say, out string sub)
    {
        Vec3 cue = Step.layout.Get(Step.cueBall);
        NumberScale aimScale = LessonNumbers.Find(session.Lesson, ScaleRead.Aim);
        double aimed = LessonNumbers.Ahead(aimScale, cue, shotPlayer.LastShot.angle), answer = Step.Answer();
        LessonGoal goal = Step.goal;
        NumberScale arrivalScale = LessonNumbers.Find(session.Lesson, ScaleRead.Arrival);
        LessonTerm arrivalTerm = LessonNumbers.TermOf(Step, arrivalScale);
        double landed = LessonNumbers.Arrival(arrivalScale, session.LastResult, Step.cueBall, goal.cushionIndex);

        bool offAim = aimScale != null && System.Math.Abs(aimed - answer) >= aimScale.Unit(); // NaN thì false
        sub = !offAim ? UiText.Pick("Turn the cue a little and try again.", "Xoay cơ một chút rồi thử lại.")
            : aimed < answer ? UiText.Pick("Aim at a slightly bigger number.", "Thử đánh vào số lớn hơn một chút.")
            : UiText.Pick("Aim at a slightly smaller number.", "Thử đánh vào số nhỏ hơn một chút.");

        if (Step.part == LessonPart.Follow && offAim)
        {
            string at = NumberLessonTable.Show(aimScale.Round(aimed)), right = NumberLessonTable.Show(answer);
            say = UiText.Pick($"You aimed at {at}. The answer is {right}.", $"Bạn đánh vào {at}, cần đánh vào {right}.");
        }
        else switch (session.LastVerdict)
        {
            case LessonVerdict.NumberTooLow:
            case LessonVerdict.NumberTooHigh:
                string wanted = arrivalTerm != null ? NumberLessonTable.Show(arrivalTerm.value + arrivalTerm.shift)
                    : NumberLessonTable.Show(goal.minNumber) + "–" + NumberLessonTable.Show(goal.maxNumber);
                string hit = NumberLessonTable.Show(arrivalScale.Round(landed));
                say = UiText.Pick($"Cushion {goal.cushionIndex} was hit at {hit}, not {wanted}.", $"Bi chạm băng {goal.cushionIndex} ở số {hit}, cần số {wanted}.");
                break;
            case LessonVerdict.MissedCushion:
                say = UiText.Pick($"The cue ball missed the spot on cushion {goal.cushionIndex}.", $"Bi cái chưa tới đúng băng {goal.cushionIndex}.");
                break;
            default:
                say = UiText.Pick("Close! The line is right but no point yet.", "Suýt nữa! Đường đúng rồi nhưng chưa ăn điểm.");
                break;
        }
    }

    // ---------------------------------------------------------------- mỗi khung hình

    void LateUpdate()
    {
        if (session == null || !session.IsNumberStep) return;
        bool paused = pause != null && pause.IsOpen;
        screen.alpha = paused ? 0f : 1f;
        screen.blocksRaycasts = !paused;

        // ShotPlayer bắt đầu từ 0 rồi mới cộng, nên đường vẽ không vượt trước bi.
        if (playing && shotTime < float.MaxValue) shotTime += Time.deltaTime;
        cardTime += Time.unscaledDeltaTime;
        float t = 1f - Mathf.Clamp01(cardTime / CardSeconds);
        card.anchoredPosition = new Vector2(card.anchoredPosition.x, CardSlide * t * t);

        SetTable();
        table.Draw(!paused);
    }

    readonly double[] hot = new double[8];

    void SetTable()
    {
        table.ShotTime = shotTime;
        table.Hot = hot;
        for (int i = 0; i < hot.Length; i++) hot[i] = double.NaN;
        table.Now = -1;
        table.AimLines = table.OwnAimLine = table.ReadAhead = table.ReadBehind = table.MarkWrong = false;
        table.ArrivalMark = table.TraceBack = table.RingAim = false;
        table.SamplePath = NumberLessonTable.Path.None;
        LessonTerm[] all = Step.terms;

        if (session.IsWatching)
        {
            WatchFrame f = Frame;
            for (int i = 0; i < all.Length; i++)
                if (System.Array.IndexOf(f.unknown, i) < 0) hot[i] = (f.values.Length > 0 ? f.values[i] : all[i].value) + all[i].shift;
            table.Now = f.now;
            table.TraceBack = f.traceBack;
            table.ArrivalMark = f.traceBack || f.showAim;
            table.RingAim = f.ringAim;
            NumberScale aimScale = LessonNumbers.Find(session.Lesson, ScaleRead.Aim);
            if (f.showAim && aimScale != null)
                for (int i = 0; i < all.Length; i++)
                    if (all[i].scale == aimScale.id && aimScale.Locate(hot[i], out RailPoint at))
                    {
                        table.Angle = LessonNumbers.AngleTo(Step.layout.Get(Step.cueBall), at);
                        table.AimLines = table.OwnAimLine = table.ReadBehind = table.MarkWrong = true;
                    }
            return;
        }

        bool aiming = !playing && !ShowingResult;
        if (Step.part == LessonPart.Follow) table.SamplePath = NumberLessonTable.Path.ToArrival;
        if (playing) return;
        if (!aiming)
        {
            // Tự tính mà trượt thì chỉ nhắc điểm trúng.
            for (int i = 0; i < all.Length; i++)
                if (Step.part == LessonPart.Follow || Solved || IsArrival(all[i])) hot[i] = all[i].value + all[i].shift;
            return;
        }
        for (int i = 0; i < all.Length; i++) if (Step.part == LessonPart.Follow && IsArrival(all[i])) hot[i] = all[i].value + all[i].shift;
        table.ArrivalMark = table.AimLines = true;
        table.ReadAhead = table.ReadBehind = Step.part == LessonPart.Follow;
        table.Angle = CurrentAngle();
    }

    bool IsArrival(LessonTerm term)
    {
        NumberScale scale = LessonNumbers.Find(session.Lesson, ScaleRead.Arrival);
        return scale != null && term.scale == scale.id;
    }

    /// <summary>Hướng đang ngắm, đọc từ cây cơ (cơ chếch lên nhưng luôn cùng chiều với hướng bắn).</summary>
    double CurrentAngle()
    {
        Vector3 forward = aim.CueVisual != null ? aim.CueVisual.forward : Vector3.right;
        return Angles.Normalize(System.Math.Atan2(forward.z, forward.x));
    }
}
