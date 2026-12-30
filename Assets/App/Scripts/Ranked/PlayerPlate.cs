using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Tấm tên một người trên bảng điểm: ảnh, bi cái, bậc. Tới lượt thì viền nhấp nháy và có thanh giờ.</summary>
public class PlayerPlate : MonoBehaviour
{
    const float LowTime = 10f, WaitingAlpha = 0.72f;
    const float PulseSeconds = 1.2f, PulseLow = 0.15f;
    static readonly Color Gold = new Color32(0xF0, 0xCF, 0x86, 255), Cream = new Color32(0xF3, 0xE3, 0xC3, 255);
    static readonly Color Red = new Color32(0xFF, 0x5A, 0x3C, 255), PaleRed = new Color32(0xFF, 0x8A, 0x6A, 255);

    [SerializeField] CanvasGroup plate;
    [Tooltip("Viền sáng quanh tấm, chỉ hiện khi tới lượt")]
    [SerializeField] Image glow;
    [SerializeField] PlayerAvatar avatar;
    [SerializeField] TextMeshProUGUI playerName, rankLine;
    [SerializeField] Image ball, badge;
    [SerializeField] Sprite whiteBall, yellowBall;
    [SerializeField] GameObject timer;
    [SerializeField] RectTransform timerFill;
    [SerializeField] TextMeshProUGUI seconds;
    [Tooltip("Thanh giờ cạn về mép này: 0 trái, 1 phải")]
    [SerializeField] float emptyEdge;

    int shownSeconds = -1;

    public void Show(string displayName, int rating, bool isMe, bool playsWhite)
    {
        avatar.Show(displayName, isMe);
        playerName.text = displayName;
        int rank = RankLadder.For(rating);
        rankLine.text = RankLadder.Name(rank).ToUpper() + " · " + RankLadder.Format(rating);
        badge.sprite = RankArt.Instance.badges[rank];
        ball.sprite = playsWhite ? whiteBall : yellowBall;
    }

    public void SetTurn(bool active)
    {
        plate.alpha = active ? 1f : WaitingAlpha;
        glow.enabled = active;
        glow.color = Gold;
    }

    void Update()
    {
        if (!glow.enabled) return;
        float wave = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / PulseSeconds * 2f * Mathf.PI);
        glow.canvasRenderer.SetAlpha(Mathf.Lerp(PulseLow, 1f, wave));
    }

    /// <param name="left">Giây còn lại, âm là ẩn đồng hồ.</param>
    public void SetTime(float left, float total)
    {
        bool show = left >= 0f;
        if (timer.activeSelf != show) timer.SetActive(show);
        if (!show) return;

        float part = Mathf.Clamp01(left / total);
        timerFill.anchorMin = new Vector2(emptyEdge > 0.5f ? 1f - part : 0f, 0f);
        timerFill.anchorMax = new Vector2(emptyEdge > 0.5f ? 1f : part, 1f);
        int whole = Mathf.CeilToInt(left);
        if (whole == shownSeconds) return;
        shownSeconds = whole;
        bool low = left <= LowTime;
        timerFill.GetComponent<Image>().color = glow.color = low ? Red : Gold;
        seconds.color = low ? PaleRed : Cream;
        seconds.text = whole.ToString();
    }
}
