using Carom.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Thẻ kết quả ở dải dưới và cột nút bên phải sau mỗi cú đánh (task 21), theo docs/menu-ui.md
/// mục 5b và prototype TranSauCu. Chỉ vẽ theo <see cref="PuzzleSession"/>; mọi luật (lượt, ăn
/// điểm) nằm ở đó.
///
/// - Trước cú đầu: thẻ ghi đề bài. Đang ngắm theo gợi ý: thẻ ghi lời gợi ý.
/// - Trượt, còn lượt: lý do không ăn (enum của Core), nút Gợi ý (chỉ icon, góc trên phải), Đánh tiếp.
/// - Giải được: Thế kế tiếp, Về danh sách.
/// - Hết lượt: Chơi lại thế, Về danh sách.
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

        if (playing) SetActive(card, false);
        else if (result) DrawResultCard();
        else if (session.ShowingHint) DrawHintCard();
        else if (session.AttemptsUsed == 0) DrawBriefCard();
        else SetActive(card, false);

        if (result) DrawButtons();
    }

    void DrawBriefCard()
    {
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
        if (listLabel != null) listLabel.text = UiText.Pick("Puzzle list", "Về danh sách");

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
