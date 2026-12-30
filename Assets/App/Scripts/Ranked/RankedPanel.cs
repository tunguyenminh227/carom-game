using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Màn Ranked ở Menu (task 66): thẻ người chơi, nút Tìm trận, bảng xếp hạng, rồi màn chờ ghép trận và thông
/// báo không có mạng. Chỉ đọc <see cref="IRankedService"/>. Bố cục theo docs/menu-ui/prototype/pvp.
/// </summary>
public class RankedPanel : MonoBehaviour
{
    enum View { Home, Searching, Found, Offline }

    /// <summary>Chờ lâu hơn mức này thì nói rõ đang ít người chơi.</summary>
    const float LongWait = 60f;
    const float FoundSeconds = 3f;

    [SerializeField] GameObject panel;
    [SerializeField] GameObject homeView, searchView, offlineDialog;
    [Tooltip("Ẩn khi panel mở (nút Menu chính)")]
    [SerializeField] GameObject[] hideWhileOpen;

    [Header("Màn Ranked")]
    [SerializeField] RankedCard card;
    [SerializeField] TextMeshProUGUI record;
    [SerializeField] TextMeshProUGUI rules;
    [SerializeField] LeaderboardRow[] rows;
    [SerializeField] LeaderboardRow myRow;

    [Header("Màn chờ")]
    [SerializeField] TextMeshProUGUI searchTitle;
    [SerializeField] RankBadge myBadge;
    [SerializeField] TextMeshProUGUI myName, myRank;
    [SerializeField] GameObject unknownCard, opponentCard;
    [SerializeField] TextMeshProUGUI searchRange;
    [SerializeField] RankBadge opponentBadge;
    [SerializeField] TextMeshProUGUI opponentName, opponentRank;
    [SerializeField] GameObject waiting, versus, cancelButton, foundInfo;
    [SerializeField] TextMeshProUGUI clock, longWaitNote, firstShot, countdown;

    View view;
    float time;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    void OnEnable() => UiText.Changed += Refresh;

    void OnDisable()
    {
        UiText.Changed -= Refresh;
        if (IsOpen) RankedClient.Service.Found -= OnFound;
    }

    public void Open(bool search = false)
    {
        if (panel == null || IsOpen || !RankedClient.Available) return;
        panel.SetActive(true);
        SetMenuHidden(true);
        RankedClient.Service.Found += OnFound;
        Show(View.Home);
        if (search) OnFindMatchClicked();
    }

    /// <summary>Gắn vào OnClick() nút "Quay lại".</summary>
    public void Close()
    {
        if (!IsOpen) return;
        RankedClient.Service.Found -= OnFound;
        panel.SetActive(false);
        SetMenuHidden(false);
    }

    void SetMenuHidden(bool hidden)
    {
        if (hideWhileOpen == null) return;
        foreach (GameObject go in hideWhileOpen) if (go != null) go.SetActive(!hidden);
    }

    /// <summary>Gắn vào OnClick() nút "Tìm trận" và "Thử lại".</summary>
    public void OnFindMatchClicked()
    {
        if (!RankedClient.Service.IsOnline)
        {
            Show(View.Offline);
            return;
        }
        time = 0f;
        Show(View.Searching);
        RankedClient.Service.Search();
    }

    /// <summary>Gắn vào OnClick() nút "Huỷ" ở màn chờ và "Đóng" ở thông báo không có mạng.</summary>
    public void OnCancelClicked()
    {
        if (view == View.Found) return;
        if (view == View.Searching) RankedClient.Service.CancelSearch();
        Show(View.Home);
    }

    void OnFound(MatchStart match)
    {
        if (view != View.Searching) return;
        time = 0f;
        Show(View.Found);
    }

    void Update()
    {
        if (!IsOpen) return;

        // Nút quay lại của Android (Esc trong Editor).
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (view == View.Home) Close(); else OnCancelClicked();
            return;
        }

        if (view == View.Searching)
        {
            if (!RankedClient.Service.IsOnline)
            {
                RankedClient.Service.CancelSearch();
                Show(View.Offline);
                return;
            }
            bool wasLong = time >= LongWait;
            time += Time.unscaledDeltaTime;
            clock.text = Clock(time);
            if (!wasLong && time >= LongWait) Refresh();
        }
        else if (view == View.Found)
        {
            time += Time.unscaledDeltaTime;
            ShowCountdown();
            if (time < FoundSeconds) return;
            enabled = false; // đang chuyển scene
            SceneFlow.GoToRankedMatch();
        }
    }

    void Show(View next)
    {
        view = next;
        homeView.SetActive(view == View.Home || view == View.Offline);
        offlineDialog.SetActive(view == View.Offline);
        searchView.SetActive(view == View.Searching || view == View.Found);
        Refresh();
    }

    void Refresh()
    {
        if (!IsOpen) return;
        IRankedService service = RankedClient.Service;
        RankedProfile me = service.Profile;
        string you = UiText.Pick("You", "Bạn");

        if (homeView.activeSelf)
        {
            card.Show(me.rating);
            string streak = me.streak >= 2 ? UiText.Pick(me.streak + "-win streak", "chuỗi " + me.streak + " thắng")
                : me.streak <= -2 ? UiText.Pick(-me.streak + "-loss streak", "chuỗi " + -me.streak + " thua") : "";
            record.text = "<color=#7FCB9A>" + me.wins + "</color> " + UiText.Pick("wins", "thắng")
                + "<space=32><color=#FF9A7A>" + me.losses + "</color> " + UiText.Pick("losses", "thua")
                + (streak.Length > 0 ? "<space=32><color=#D9B98A>" + streak + "</color>" : "");
            int seconds = Mathf.RoundToInt(service.TurnSeconds);
            rules.text = UiText.Pick("First to " + service.Target + " points · " + seconds + " s per turn",
                "Chạm " + service.Target + " điểm · mỗi lượt " + seconds + " giây");
            RankedPlayer[] top = service.Leaderboard;
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].gameObject.SetActive(i < top.Length);
                if (i < top.Length) rows[i].Show((i + 1).ToString(), top[i].name, top[i].rating, false);
            }
            myRow.Show("#" + me.place, you, me.rating, true);
        }

        if (!searchView.activeSelf) return;
        bool found = view == View.Found, longWait = !found && time >= LongWait;
        searchTitle.text = found ? UiText.Pick("Opponent found", "Đã có đối thủ") : UiText.Pick("Finding an opponent", "Đang tìm đối thủ");
        ShowPlayer(myBadge, myName, myRank, you, me.rating);
        unknownCard.SetActive(!found);
        waiting.SetActive(!found);
        cancelButton.SetActive(!found);
        opponentCard.SetActive(found);
        versus.SetActive(found);
        foundInfo.SetActive(found);
        clock.text = Clock(time);
        string rating = RankLadder.Format(me.rating);
        searchRange.text = longWait ? UiText.Pick("Any rating", "Mọi mức điểm") : UiText.Pick("Near " + rating + " rating", "Quanh " + rating + " điểm");
        longWaitNote.text = longWait
            ? UiText.Pick("Few players are online right now. You can keep waiting.", "Đang ít người chơi. Bạn có thể chờ tiếp.") : "";
        if (!found) return;

        MatchStart match = RankedClient.Match;
        ShowPlayer(opponentBadge, opponentName, opponentRank, match.opponent.name, match.opponent.rating);
        bool white = match.yourBall == Carom.Shared.BallId.White, first = match.turn == match.yourBall;
        firstShot.text = UiText.Pick(
            "You play " + (white ? "white" : "yellow") + (first ? " and go first" : ". " + match.opponent.name + " goes first"),
            "Bạn cầm bi " + (white ? "trắng" : "vàng") + (first ? ", đánh trước" : ". " + match.opponent.name + " đánh trước"));
        ShowCountdown();
    }

    static void ShowPlayer(RankBadge badge, TextMeshProUGUI nameText, TextMeshProUGUI rankText, string playerName, int rating)
    {
        int rank = RankLadder.For(rating);
        badge.Show(rank);
        nameText.text = playerName;
        rankText.text = RankLadder.Name(rank).ToUpper() + " · " + RankLadder.Format(rating);
    }

    void ShowCountdown() =>
        countdown.text = UiText.Pick("Match starts in ", "Vào trận sau ") + Mathf.Max(1, Mathf.CeilToInt(FoundSeconds - time));

    static string Clock(float seconds) => (int)seconds / 60 + ":" + ((int)seconds % 60).ToString("00");
}
