using Carom.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Giao diện trong trận Ranked (task 66): bảng điểm trên bàn, thông báo dưới bàn, menu trận, hỏi rời trận và
/// màn mất mạng. Điểm chạm và thanh lực vẫn là của <see cref="ShotHud"/>.
/// </summary>
public class RankedMatchHud : MonoBehaviour
{
    /// <summary>Báo hết giờ hiện bao lâu rồi tắt.</summary>
    const float TimeUpSeconds = 2.5f;

    enum Dialog { None, Menu, Leave }

    [SerializeField] Canvas canvas;
    [SerializeField] GameObject topBar;
    [SerializeField] PlayerPlate mine, theirs;
    [SerializeField] TextMeshProUGUI myScore, theirScore, matchLine;

    [Header("Thông báo dưới bàn")]
    [SerializeField] GameObject note;
    [SerializeField] GameObject noteSpinner;
    [SerializeField] TextMeshProUGUI noteTitle, noteDetail;

    [Header("Lớp phủ")]
    [SerializeField] GameObject dim;
    [SerializeField] GameObject menuDialog, leaveDialog, reconnectDialog;
    [SerializeField] TextMeshProUGUI reconnectDetail;

    RankedMatch match;
    Dialog dialog;
    float timeUpLeft;
    int shownAway = -1;
    int shownMine = -1, shownTheirs = -1;

    public void Init(RankedMatch owner)
    {
        match = owner;
        match.Changed += Refresh;
        UiText.Changed += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        UiText.Changed -= Refresh;
        if (match != null) match.Changed -= Refresh;
    }

    bool SettingsOpen => match.Settings != null && match.Settings.IsOpen;

    void Update()
    {
        if (match == null || match.CurrentPhase == RankedMatch.Phase.Over) return;

        // Cài đặt có nền trong suốt nên ẩn hẳn lớp này khi nó mở.
        if (canvas.enabled == SettingsOpen) canvas.enabled = !SettingsOpen;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnBack();

        bool aiming = match.CurrentPhase != RankedMatch.Phase.BallsRunning;
        bool myTurn = match.Turn.turn == match.Match.yourBall;
        mine.SetTime(aiming && myTurn ? match.TimeLeft : -1f, match.Match.turnSeconds);
        theirs.SetTime(aiming && !myTurn ? match.TimeLeft : -1f, match.Match.turnSeconds);

        if (timeUpLeft > 0f)
        {
            timeUpLeft -= Time.unscaledDeltaTime;
            if (timeUpLeft <= 0f) ShowNote();
        }
        if ((match.OpponentAway || match.ConnectionLost) && Mathf.CeilToInt(match.AwayLeft) != shownAway) ShowAway();
    }

    void OnBack()
    {
        if (SettingsOpen) match.Settings.Close();
        else if (match.ConnectionLost) return;
        else if (dialog == Dialog.None) SetDialog(Dialog.Menu);
        else SetDialog(dialog == Dialog.Leave ? Dialog.Menu : Dialog.None);
    }

    void Refresh()
    {
        bool over = match.CurrentPhase == RankedMatch.Phase.Over;
        topBar.SetActive(!over);
        if (over)
        {
            canvas.enabled = true;
            note.SetActive(false);
            SetDialog(Dialog.None);
            return;
        }

        bool white = match.Match.yourBall == BallId.White;
        RankedPlayer opponent = match.Match.opponent;
        mine.Show(UiText.Pick("You", "Bạn"), RankedClient.Service.Profile.rating, true, white);
        theirs.Show(opponent.name, opponent.rating, false, !white);
        bool myTurn = match.Turn.turn == match.Match.yourBall;
        mine.SetTurn(myTurn);
        theirs.SetTurn(!myTurn);

        ShowScore(myScore, match.Turn.mine, ref shownMine);
        ShowScore(theirScore, match.Turn.theirs, ref shownTheirs);
        matchLine.text = UiText.Pick("First to " + match.Match.target + " · Inning " + match.Turn.inning,
            "Chạm " + match.Match.target + " · Lượt cơ " + match.Turn.inning);

        timeUpLeft = match.JustTimedOut && match.TimeLeft >= match.Match.turnSeconds - 0.5f ? TimeUpSeconds : 0f;
        ShowNote();
        SetDialog(dialog);
    }

    static void ShowScore(TextMeshProUGUI label, int value, ref int shown)
    {
        label.text = value.ToString();
        if (shown >= 0 && value > shown && label.TryGetComponent(out RankedMotion motion)) motion.Pop();
        shown = value;
    }

    void ShowNote()
    {
        string name = match.Match.opponent.name;
        bool myTurn = match.Turn.turn == match.Match.yourBall;
        if (match.OpponentAway)
        {
            SetNote(true, UiText.Pick(name + " lost connection", name + " bị mất mạng"), "");
            ShowAway();
        }
        else if (timeUpLeft > 0f)
            SetNote(false, UiText.Pick("Time's up", "Hết giờ"), myTurn
                ? UiText.Pick("It is your turn", "Tới lượt bạn")
                : UiText.Pick("The turn goes to " + name, "Lượt chuyển sang " + name));
        else note.SetActive(false);
    }

    void SetNote(bool spinner, string title, string detail)
    {
        note.SetActive(true);
        noteSpinner.SetActive(spinner);
        noteTitle.text = title;
        noteDetail.text = detail;
        // Có vòng xoay thì chữ nằm bên phải vòng, không có thì ở giữa tấm.
        TextAlignmentOptions alignment = spinner ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        noteTitle.alignment = noteDetail.alignment = alignment;
        float left = spinner ? 168f : 40f;
        noteTitle.rectTransform.offsetMin = new Vector2(left, noteTitle.rectTransform.offsetMin.y);
        noteDetail.rectTransform.offsetMin = new Vector2(left, noteDetail.rectTransform.offsetMin.y);
    }

    void ShowAway()
    {
        shownAway = Mathf.CeilToInt(match.AwayLeft);
        if (match.OpponentAway)
            noteDetail.text = UiText.Pick("Waiting up to " + shownAway + " s for them to return", "Chờ quay lại, còn " + shownAway + " giây");
        reconnectDetail.text = UiText.Pick(shownAway + " s left. After that the match counts as a loss.",
            "Còn " + shownAway + " giây. Quá giờ thì trận tính là thua.");
    }

    void SetDialog(Dialog next)
    {
        dialog = next;
        bool lost = match.ConnectionLost && dialog != Dialog.Leave;
        if (lost) ShowAway();
        menuDialog.SetActive(dialog == Dialog.Menu && !lost);
        leaveDialog.SetActive(dialog == Dialog.Leave);
        reconnectDialog.SetActive(lost);
        dim.SetActive(dialog != Dialog.None || lost);
    }

    /// <summary>Gắn vào OnClick() nút bánh răng.</summary>
    public void OnMenuClicked() => SetDialog(Dialog.Menu);

    /// <summary>Gắn vào OnClick() nút "Quay lại trận" và "Ở lại".</summary>
    public void OnBackToMatchClicked() => SetDialog(Dialog.None);

    /// <summary>Gắn vào OnClick() nút "Cài đặt" của menu trận.</summary>
    public void OnSettingsClicked()
    {
        if (match.Settings != null) match.Settings.Open();
    }

    /// <summary>Gắn vào OnClick() nút "Rời trận" ở menu trận và màn mất mạng: hỏi lại trước.</summary>
    public void OnLeaveClicked() => SetDialog(Dialog.Leave);

    /// <summary>Gắn vào OnClick() nút "Rời trận" ở hộp hỏi lại.</summary>
    public void OnConfirmLeaveClicked() => match.Leave();
}
