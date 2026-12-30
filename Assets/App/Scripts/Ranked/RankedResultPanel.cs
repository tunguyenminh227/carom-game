using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>
/// Màn kết quả trận Ranked (task 66). Màn thăng hạng (task 68) chen vào giữa: khi
/// <see cref="RankLadder.For"/> của điểm sau cao hơn của điểm trước thì diễn nó rồi mới tới màn này.
/// </summary>
public class RankedResultPanel : MonoBehaviour
{
    static readonly Color SteelTop = Color.white, SteelBottom = new Color32(0x8D, 0x94, 0xA0, 255);
    static readonly Color Up = new Color32(0x7F, 0xCB, 0x9A, 255), Down = new Color32(0xFF, 0x9A, 0x7A, 255);

    [SerializeField] GameObject panel;
    [SerializeField] TextMeshProUGUI title, subtitle;
    [SerializeField] TMP_ColorGradient goldGradient;
    [SerializeField] PlayerAvatar myAvatar, theirAvatar;
    [SerializeField] TextMeshProUGUI myName, theirName, score;
    [SerializeField] TextMeshProUGUI innings, average, bestRun;
    [SerializeField] RankedCard card;
    [SerializeField] TextMeshProUGUI change;

    MatchStart match;
    MatchEnd end;
    bool leaving;

    void Awake()
    {
        if (end == null) panel.SetActive(false);
    }

    void OnEnable() => UiText.Changed += Refresh;
    void OnDisable() => UiText.Changed -= Refresh;

    public void Show(MatchStart matchStart, MatchEnd matchEnd)
    {
        match = matchStart;
        end = matchEnd;
        panel.SetActive(true);
        Refresh();
        card.Show(end.ratingAfter, end.ratingBefore);
    }

    void Refresh()
    {
        if (end == null) return;
        string you = UiText.Pick("You", "Bạn"), opponent = match.opponent.name;

        bool lostConnection = !end.won && end.reason == MatchEndReason.LostConnection;
        title.text = end.won ? UiText.Pick("Victory", "Chiến thắng")
            : lostConnection ? UiText.Pick("Connection lost", "Mất kết nối") : UiText.Pick("Defeat", "Thua trận");
        title.colorGradientPreset = end.won ? goldGradient : null;
        if (!end.won) title.colorGradient = new VertexGradient(SteelTop, SteelTop, SteelBottom, SteelBottom);
        subtitle.text = Subtitle(opponent);

        myAvatar.Show(you, true);
        theirAvatar.Show(opponent);
        myName.text = you;
        theirName.text = opponent;
        score.text = end.mine + " : " + end.theirs;
        innings.text = end.innings.ToString();
        average.text = (end.mine / (float)Mathf.Max(1, end.innings)).ToString("0.00", CultureInfo.InvariantCulture);
        bestRun.text = end.bestRun.ToString();

        card.Show(end.ratingAfter);
        int delta = end.ratingAfter - end.ratingBefore;
        change.text = (delta >= 0 ? "+" : "-") + Mathf.Abs(delta);
        change.color = delta >= 0 ? Up : Down;
    }

    string Subtitle(string opponent)
    {
        string why = Reason(opponent);
        int before = RankLadder.For(end.ratingBefore), after = RankLadder.For(end.ratingAfter);
        if (after > before) return why + UiText.Pick(". Up to ", ". Lên ") + RankLadder.Name(after);
        if (after < before) return UiText.Pick("You dropped to " + RankLadder.Name(after) + ". Win to climb back.",
            "Bạn xuống " + RankLadder.Name(after) + ". Thắng để lên lại.");
        return why;
    }

    string Reason(string opponent)
    {
        switch (end.reason)
        {
            case MatchEndReason.Target:
                return end.won
                    ? UiText.Pick("You reached " + match.target + " points first", "Bạn chạm " + match.target + " điểm trước")
                    : UiText.Pick(opponent + " reached " + match.target + " points first", opponent + " chạm " + match.target + " điểm trước");
            case MatchEndReason.InningLimit:
                return end.mine == end.theirs
                    ? end.won
                        ? UiText.Pick("Innings are over. You reached " + end.mine + " first", "Hết lượt cơ, bạn ghi tới " + end.mine + " điểm trước")
                        : UiText.Pick("Innings are over. " + opponent + " reached " + end.mine + " first", "Hết lượt cơ, " + opponent + " ghi tới " + end.mine + " điểm trước")
                    : end.won
                        ? UiText.Pick("Innings are over and you lead", "Hết lượt cơ, bạn hơn điểm")
                        : UiText.Pick("Innings are over and " + opponent + " leads", "Hết lượt cơ, " + opponent + " hơn điểm");
            case MatchEndReason.TimedOut:
                return end.won
                    ? UiText.Pick(opponent + " ran out of time twice in a row", opponent + " để hết giờ hai lượt liền")
                    : UiText.Pick("You ran out of time twice in a row", "Bạn để hết giờ hai lượt liền");
            case MatchEndReason.Left:
                return end.won
                    ? UiText.Pick(opponent + " left the match", opponent + " đã rời trận")
                    : UiText.Pick("You left the match", "Bạn đã rời trận");
            default:
                return end.won
                    ? UiText.Pick(opponent + " did not come back in time", opponent + " không quay lại kịp")
                    : UiText.Pick("You could not get back in time, so it counts as a loss", "Không vào lại kịp nên trận tính là thua");
        }
    }

    /// <summary>Gắn vào OnClick() nút "Về Đấu hạng".</summary>
    public void OnBackClicked() => Leave(false);

    /// <summary>Gắn vào OnClick() nút "Tìm trận mới".</summary>
    public void OnFindNewMatchClicked() => Leave(true);

    void Leave(bool search)
    {
        if (leaving) return;
        leaving = true;
        SceneFlow.GoToRanked(search);
    }
}
