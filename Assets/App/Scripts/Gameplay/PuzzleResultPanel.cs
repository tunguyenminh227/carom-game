using Carom.Core;
using Carom.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Thẻ kết quả ở dải dưới và cột nút bên phải sau mỗi cú đánh (task 21), theo docs/menu-ui.md
/// mục 5b và prototype TranSauCu. Chỉ vẽ theo <see cref="PuzzleSession"/>; mọi luật (lượt, ăn
/// điểm) nằm ở đó.
///
/// - Trước cú đầu: thẻ ghi đề bài (<see cref="TopCardMotion"/>). Đang ngắm theo gợi ý: thẻ ghi lời gợi ý.
/// - Trượt, còn lượt: lý do không ăn (enum của Core), nút Gợi ý (chỉ icon, góc trên phải), Đánh tiếp.
/// - Giải được: Thế kế tiếp, Về danh sách.
/// - Hết lượt: Chơi lại thế, Về danh sách.
///
/// Ở Giải thế, đề bài, lý do trượt và gợi ý hiện 1 giây rồi tự thu lại (<see cref="TopCardMotion"/>);
/// giải được và hết lượt thì thẻ ở lại.
///
/// Bài học (task 26): thẻ ghi việc cần làm của bước, lời nhận xét theo <see cref="LessonVerdict"/>;
/// đạt thì Bước tiếp / Bài tiếp, Về bài học.
/// </summary>
public class PuzzleResultPanel : MonoBehaviour
{
    [SerializeField] PuzzleSession session;
    [SerializeField] ShotPlayer shotPlayer;

    [Header("Thẻ dưới bàn")]
    [SerializeField] GameObject card;
    [SerializeField] Image cardPlate;
    [SerializeField] Image cardIcon;
    [SerializeField] TextMeshProUGUI cardTitle;
    [SerializeField] TextMeshProUGUI cardDetail;
    [SerializeField] Sprite woodPlate;
    [SerializeField] Sprite winePlate;
    [SerializeField] Sprite goldPlate;
    [SerializeField] Sprite briefIcon;
    [SerializeField] Sprite missIcon;
    [SerializeField] Sprite solvedIcon;
    [SerializeField] Sprite hintIcon;

    [Header("Nút")]
    [Tooltip("Cột nút bên phải, chỉ hiện khi bi đã dừng")]
    [SerializeField] GameObject actions;
    [SerializeField] Button hintButton;
    [SerializeField] Button mainButton;
    [SerializeField] TextMeshProUGUI mainTitle;
    [SerializeField] TextMeshProUGUI mainDetail;
    [SerializeField] Button listButton;
    [Tooltip("Tâm nút chính so với giữa màn hình khi có nút Về danh sách phía trên; không có thì nút chính nằm đúng giữa")]
    [SerializeField] float mainStackedY = -90f;
    [SerializeField] TextMeshProUGUI listLabel;

    const float PlateFaceOffsetY = 6f; // EditorUiKit.PlateFaceOffsetY
    static readonly Color LightText = new Color32(0xF3, 0xD7, 0x9E, 0xFF);
    static readonly Color DarkText = new Color32(0x3A, 0x21, 0x0F, 0xFF);

    // Đề bài, lý do trượt, gợi ý đứng yên bao lâu trước khi tự tắt (giây).
    const float NoticeSeconds = 1f;

    enum Notice { None, Brief, Miss, Hint }

    TopCardMotion motion;
    // Thẻ tự tắt đang tính giờ, của lượt nào, và đã bắt đầu tắt chưa. Sang thẻ khác hay lượt khác thì tính lại.
    Notice notice;
    int noticeAttempt;
    bool noticeGone;

    void Awake()
    {
        if (card != null && !card.TryGetComponent(out motion)) motion = card.AddComponent<TopCardMotion>();
    }

    void OnEnable()
    {
        if (session != null) session.Changed += Redraw;
        UiText.Changed += Redraw;
        if (hintButton != null) hintButton.onClick.AddListener(OnHint);
        if (mainButton != null) mainButton.onClick.AddListener(OnMain);
        if (listButton != null) listButton.onClick.AddListener(OnList);
        Redraw();
    }

    void OnDisable()
    {
        if (session != null) session.Changed -= Redraw;
        UiText.Changed -= Redraw;
        if (hintButton != null) hintButton.onClick.RemoveListener(OnHint);
        if (mainButton != null) mainButton.onClick.RemoveListener(OnMain);
        if (listButton != null) listButton.onClick.RemoveListener(OnList);
    }

    bool wasPlaying;

    // Bi đang chạy (cú thật hoặc xem lại) thì ẩn cả thẻ lẫn nút; dừng thì vẽ lại.
    void Update()
    {
        bool playing = shotPlayer != null && shotPlayer.IsPlaying;
        if (playing == wasPlaying) return;
        wasPlaying = playing;
        Redraw();
    }

    void OnHint() => session.ShowHint();
    void OnList() => session.GoToPuzzleList();

    void OnMain()
    {
        switch (session.CurrentOutcome)
        {
            case PuzzleSession.Outcome.Solved: session.GoToNextPuzzle(); break;
            case PuzzleSession.Outcome.Failed: session.Restart(); break;
            default: session.NextShot(); break;
        }
    }

    void Redraw()
    {
        if (session == null || session.Puzzle == null)
        {
            SetActive(card, false);
            SetActive(actions, false);
            return;
        }

        bool playing = shotPlayer != null && shotPlayer.IsPlaying;
        bool result = session.CurrentPhase == PuzzleSession.Phase.Result;
        SetActive(actions, result && !playing);

        if (playing) HideCard();
        else if (result || session.ShowingHint || session.AttemptsUsed == 0) DrawCard(result);
        else HideCard();

        if (result) DrawButtons();
    }

    void DrawCard(bool result)
    {
        Notice next = session.IsLesson ? Notice.None
            : result ? (session.CurrentOutcome == PuzzleSession.Outcome.None ? Notice.Miss : Notice.None)
            : session.ShowingHint ? Notice.Hint : Notice.Brief;
        bool changed = next != notice || session.AttemptsUsed != noticeAttempt;
        if (changed)
        {
            notice = next;
            noticeAttempt = session.AttemptsUsed;
            noticeGone = false;
        }
        // Đổi ngôn ngữ cũng vẽ lại: thẻ đã tắt thì không hiện lại.
        if (noticeGone)
        {
            HideCard();
            return;
        }

        bool wasHidden = card != null && !card.activeSelf;
        if (result) DrawResultCard();
        else if (session.ShowingHint) DrawHintCard();
        else DrawBriefCard();

        // Đổi ngôn ngữ giữa chừng thì không hẹn giờ lại.
        if (motion == null || (!changed && !wasHidden)) return;
        // Thay vào lúc thẻ trước đang chờ tắt hay đang thu lại thì mở ra.
        motion.Stay();
        if (next != Notice.None) motion.CloseAfter(NoticeSeconds, () => noticeGone = true);
    }

    void DrawBriefCard()
    {
        if (session.IsLesson)
        {
            LessonStep step = session.Step;
            ShowCard(woodPlate, briefIcon, LightText, UiText.Pick(step.goalEn, step.goalVi), UiText.Pick(step.explainEn, step.explainVi));
            return;
        }
        Puzzle puzzle = session.Puzzle;
        string ball = puzzle.cueBall == BallId.Yellow ? UiText.Pick("yellow", "vàng") : UiText.Pick("white", "trắng");
        string title = UiText.Pick("Score a three-cushion point with the " + ball + " ball",
            "Ghi điểm 3 băng bằng bi " + ball);
        string tries = session.AttemptsAllowed > 0
            ? UiText.Pick(session.AttemptsAllowed + " tries.", session.AttemptsAllowed + " lượt.")
            : "";
        ShowCard(woodPlate, briefIcon, LightText, title, tries);
    }

    void DrawHintCard()
    {
        Puzzle puzzle = session.Puzzle;
        string hint = UiText.Pick(puzzle.hintEn, puzzle.hintVi);
        string power = UiText.Pick("Aim and spin set from a solution. Power about " + session.HintPowerPercent() + "%.",
            "Đã xoay hướng và điểm chạm theo một lời giải. Lực khoảng " + session.HintPowerPercent() + "%.");
        if (string.IsNullOrEmpty(hint)) ShowCard(woodPlate, hintIcon, LightText, power, "");
        else ShowCard(woodPlate, hintIcon, LightText, hint, power);
    }

    void DrawResultCard()
    {
        if (session.IsLesson)
        {
            DrawLessonResultCard();
            return;
        }
        ShotResult last = session.LastResult;
        switch (session.CurrentOutcome)
        {
            case PuzzleSession.Outcome.Solved:
                int used = session.AttemptsUsed;
                ShowCard(goldPlate, solvedIcon, DarkText, UiText.Pick("Solved!", "Giải được!"),
                    UiText.Pick(used == 1 ? "First try." : "In " + used + " tries.", "Sau " + used + " lượt."));
                break;
            case PuzzleSession.Outcome.Failed:
                ShowCard(winePlate, missIcon, LightText, UiText.Pick("Out of tries", "Hết lượt"),
                    MissText(last) + " " + UiText.Pick("Restart to try again.", "Chơi lại để thử tiếp."));
                break;
            default:
                ShowCard(winePlate, missIcon, LightText, MissText(last), session.TriesLeftText() + ".");
                break;
        }
    }

    void DrawLessonResultCard()
    {
        LessonStep step = session.Step;
        if (session.CurrentOutcome == PuzzleSession.Outcome.Solved)
        {
            string next;
            if (!session.IsLastStep) next = UiText.Pick("On to step " + (session.StepIndex + 2) + ".", "Sang bước " + (session.StepIndex + 2) + ".");
            else if (session.HasNextLesson)
                next = UiText.Pick("Lesson done! " + LessonProgress.Label(session.LessonIndex + 1) + " is unlocked.",
                    "Xong bài! Đã mở " + LessonProgress.Label(session.LessonIndex + 1) + ".");
            else next = UiText.Pick("All lessons done! Try the puzzles next.", "Xong cả 3 bài! Giờ thử giải thế nhé.");
            ShowCard(goldPlate, solvedIcon, DarkText, UiText.Pick(step.successEn, step.successVi), next);
            return;
        }
        ShowCard(winePlate, missIcon, LightText, VerdictText(session.LastVerdict, step),
            UiText.Pick("Try again, or tap the hint button.", "Thử lại, hoặc bấm nút gợi ý."));
    }

    /// <summary>Nhận xét một cú bài học theo lời chấm của Core.</summary>
    static string VerdictText(LessonVerdict verdict, LessonStep step)
    {
        switch (verdict)
        {
            case LessonVerdict.AimChanged:
                return UiText.Pick("The aim was moved. Next try puts it back: just set the contact point and power.",
                    "Hướng ngắm bị đổi. Lượt sau tự đặt lại, bạn chỉ cần chỉnh điểm chạm và lực.");
            case LessonVerdict.NeedTopSpin:
                return UiText.Pick("Hit higher: drag the dot above the center of the ball.", "Đánh cao hơn: kéo chấm lên trên tâm bi.");
            case LessonVerdict.NeedBackSpin:
                return UiText.Pick("Hit lower: drag the dot below the center of the ball.", "Đánh thấp hơn: kéo chấm xuống dưới tâm bi.");
            case LessonVerdict.NeedRightSpin:
                return UiText.Pick("Drag the dot to the right of center.", "Kéo chấm sang bên phải tâm bi.");
            case LessonVerdict.NeedLeftSpin:
                return UiText.Pick("Drag the dot to the left of center.", "Kéo chấm sang bên trái tâm bi.");
            case LessonVerdict.TooSoft:
                return UiText.Pick("Too soft. Pull the power bar a little further.", "Nhẹ quá. Kéo thanh lực xa hơn chút.");
            case LessonVerdict.TooHard:
                return UiText.Pick("Too hard. Pull the power bar a little less.", "Mạnh quá. Kéo thanh lực ngắn lại chút.");
            case LessonVerdict.MissedFirstBall:
                return UiText.Pick("The cue ball missed the " + BallName(step.goal.firstBall) + " ball.",
                    "Bi cái chưa chạm bi " + BallName(step.goal.firstBall) + ".");
            default:
                string miss = UiText.Pick(step.missEn, step.missVi);
                return string.IsNullOrEmpty(miss) ? UiText.Pick("Almost! Try again.", "Suýt nữa! Thử lại nhé.") : miss;
        }
    }

    static string BallName(BallId ball) =>
        ball == BallId.Red ? UiText.Pick("red", "đỏ") : ball == BallId.Yellow ? UiText.Pick("yellow", "vàng") : UiText.Pick("white", "trắng");

    /// <summary>Lý do không ăn, lấy thẳng từ enum của Core.</summary>
    static string MissText(ShotResult result)
    {
        MissReason reason = result != null ? result.missReason : MissReason.None;
        switch (reason)
        {
            case MissReason.NoBallHit:
                return UiText.Pick("No point: the cue ball hit no ball.", "Không ăn: bi cái không chạm bi nào.");
            case MissReason.SecondBallNotHit:
                return UiText.Pick("No point: missed the second ball.", "Không ăn: không chạm bi thứ hai.");
            case MissReason.NotEnoughCushions:
                return UiText.Pick("No point: hit the second ball before 3 cushions.", "Không ăn: chạm bi thứ hai khi chưa đủ 3 băng.");
            default:
                return UiText.Pick("No point.", "Không ăn điểm.");
        }
    }

    void DrawButtons()
    {
        bool open = session.CurrentOutcome == PuzzleSession.Outcome.None;
        SetActive(hintButton, open && session.HasHint);
        SetActive(listButton, !open);
        if (mainButton != null)
        {
            var mainRect = (RectTransform)mainButton.transform;
            mainRect.anchoredPosition = new Vector2(mainRect.anchoredPosition.x, open ? 0f : mainStackedY);
        }
        if (listLabel != null)
            listLabel.text = session.IsLesson ? UiText.Pick("Lessons", "Về bài học") : UiText.Pick("Puzzle list", "Về danh sách");

        if (session.IsLesson)
        {
            if (session.CurrentOutcome == PuzzleSession.Outcome.Solved)
            {
                string title = !session.IsLastStep ? UiText.Pick("Next step", "Bước tiếp")
                    : session.HasNextLesson ? UiText.Pick("Next lesson", "Bài tiếp")
                    : UiText.Pick("Finish", "Xong");
                SetMain(title, "");
            }
            else SetMain(UiText.Pick("Try again", "Thử lại"), UiText.Pick("TRY ", "LƯỢT ") + (session.AttemptsUsed + 1));
            return;
        }

        switch (session.CurrentOutcome)
        {
            case PuzzleSession.Outcome.Solved:
                SetMain(session.HasNextPuzzle ? UiText.Pick("Next puzzle", "Thế kế tiếp") : UiText.Pick("All done", "Hết thế"), "");
                break;
            case PuzzleSession.Outcome.Failed:
                SetMain(UiText.Pick("Restart", "Chơi lại"), "");
                break;
            default:
                int next = session.AttemptsUsed + 1;
                string count = session.AttemptsAllowed > 0 ? next + " / " + session.AttemptsAllowed : next.ToString();
                SetMain(UiText.Pick("Next shot", "Đánh tiếp"), UiText.Pick("TRY ", "LƯỢT ") + count);
                break;
        }
    }

    void SetMain(string title, string detail)
    {
        bool hasDetail = !string.IsNullOrEmpty(detail);
        if (mainTitle != null)
        {
            mainTitle.text = title;
            // Không có dòng phụ thì chữ chính nằm đúng giữa mặt tấm (mặt tấm lệch lên 6 so với khung).
            RectTransform rect = mainTitle.rectTransform;
            rect.anchorMin = new Vector2(0f, hasDetail ? 0.35f : 0f);
            rect.offsetMin = new Vector2(30f, hasDetail ? 0f : PlateFaceOffsetY);
            rect.offsetMax = new Vector2(-30f, hasDetail ? -20f : PlateFaceOffsetY);
        }
        if (mainDetail != null)
        {
            mainDetail.text = detail;
            mainDetail.gameObject.SetActive(hasDetail);
        }
    }

    void HideCard()
    {
        if (motion != null && card.activeInHierarchy) motion.Close();
        else SetActive(card, false);
    }

    void ShowCard(Sprite plate, Sprite icon, Color textColor, string title, string detail)
    {
        SetActive(card, true);
        if (cardPlate != null && plate != null) cardPlate.sprite = plate;
        if (cardIcon != null && icon != null) cardIcon.sprite = icon;
        if (cardTitle != null) { cardTitle.text = title; cardTitle.color = textColor; }
        if (cardDetail != null)
        {
            cardDetail.text = detail;
            cardDetail.color = textColor;
            cardDetail.gameObject.SetActive(!string.IsNullOrEmpty(detail));
        }
        FitCard();
    }

    // Viền khắc trong của tấm gỗ (T_UI_Plate_Wood 400 × 180, cắt 9 mảnh nên viền giữ nguyên cỡ):
    // cách mép trên 27, mép dưới 39. Chữ phải nằm trọn trong viền đó.
    const float InnerTop = 27f, InnerBottom = 39f, LineGap = 4f;
    // Cỡ chữ như trước: tiêu đề 36 nếu vừa một dòng, dài hơn thì 26 và xuống dòng; dòng phụ 26.
    const float TitleSize = 36f, TitleWrapSize = 26f, DetailSize = 26f;

    float baseCardHeight = -1f;

    /// <summary>
    /// Xếp tiêu đề và dòng phụ từ trên xuống trong viền trong, giữ cỡ chữ cố định; chữ dài thì thẻ
    /// cao thêm xuống dưới (gốc thẻ neo mép trên) thay vì thu nhỏ chữ hay tràn ra ngoài viền.
    /// </summary>
    void FitCard()
    {
        if (card == null || cardTitle == null) return;
        if (motion != null) motion.RestoreSize();
        var cardRect = (RectTransform)card.transform;
        if (baseCardHeight < 0f) baseCardHeight = cardRect.rect.height;

        RectTransform titleRect = cardTitle.rectTransform;
        float left = titleRect.offsetMin.x, right = titleRect.offsetMax.x; // lề trái/phải do builder đặt
        float width = cardRect.rect.width - left + right;
        if (width <= 0f) return;

        cardTitle.enableAutoSizing = false;
        cardTitle.fontSize = TitleSize;
        float oneLine = cardTitle.GetPreferredValues("A", width, 0f).y;
        float titleHeight = cardTitle.GetPreferredValues(cardTitle.text, width, 0f).y;
        if (titleHeight > oneLine * 1.5f)
        {
            cardTitle.fontSize = TitleWrapSize;
            titleHeight = cardTitle.GetPreferredValues(cardTitle.text, width, 0f).y;
        }

        bool hasDetail = cardDetail != null && cardDetail.gameObject.activeSelf;
        float detailHeight = 0f;
        if (hasDetail)
        {
            cardDetail.enableAutoSizing = false;
            cardDetail.fontSize = DetailSize;
            detailHeight = cardDetail.GetPreferredValues(cardDetail.text, width, 0f).y;
        }

        float content = titleHeight + (hasDetail ? LineGap + detailHeight : 0f);
        float height = Mathf.Max(baseCardHeight, InnerTop + content + InnerBottom);
        cardRect.sizeDelta = new Vector2(cardRect.sizeDelta.x, cardRect.sizeDelta.y + height - cardRect.rect.height);

        // Khối chữ nằm giữa viền trong theo chiều dọc.
        float top = InnerTop + (height - InnerTop - InnerBottom - content) / 2f;
        PlaceTop(titleRect, left, right, top, titleHeight, TextAlignmentOptions.TopLeft, cardTitle);
        if (hasDetail) PlaceTop(cardDetail.rectTransform, left, right, top + titleHeight + LineGap, detailHeight, TextAlignmentOptions.TopLeft, cardDetail);
        if (motion != null) motion.Draw();
    }

    static void PlaceTop(RectTransform rect, float left, float right, float top, float height, TextAlignmentOptions alignment, TextMeshProUGUI text)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(right, -top);
        text.alignment = alignment;
    }

    static void SetActive(Component component, bool active)
    {
        if (component != null) SetActive(component.gameObject, active);
    }

    static void SetActive(GameObject go, bool active)
    {
        if (go != null && go.activeSelf != active) go.SetActive(active);
    }
}
