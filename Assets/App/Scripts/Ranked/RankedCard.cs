using TMPro;
using UnityEngine;

/// <summary>Cụm huy hiệu, tên bậc, điểm hạng và thanh lên bậc, dùng ở màn Ranked và màn kết quả.</summary>
public class RankedCard : MonoBehaviour
{
    const float FillDelay = 0.5f, FillSeconds = 1.1f;

    [SerializeField] RankBadge badge;
    [SerializeField] TextMeshProUGUI rankName, rating, nextRank, progress;
    [Tooltip("Phần vàng của thanh, dài theo anchorMax.x")]
    [SerializeField] RectTransform fill;

    float from, to, time = FillDelay + FillSeconds;

    /// <param name="previousRating">Điểm trước trận: thanh chạy từ mức đó lên. Âm là đứng yên.</param>
    public void Show(int value, int previousRating = -1)
    {
        int rank = RankLadder.For(value), points = RankLadder.Progress(value);
        badge.Show(rank);
        rankName.text = RankLadder.Name(rank).ToUpper();
        rating.text = RankLadder.Format(value);
        bool top = rank >= RankLadder.Master;
        nextRank.text = top ? UiText.Pick("Top rank", "Bậc cao nhất") : UiText.Pick("To ", "Lên ") + RankLadder.Name(rank + 1);
        progress.text = top ? "" : points + " / 100";

        to = points / 100f;
        from = to;
        time = FillDelay + FillSeconds;
        if (previousRating >= 0)
        {
            int before = RankLadder.For(previousRating);
            from = before < rank ? 0f : before > rank ? 1f : RankLadder.Progress(previousRating) / 100f;
            time = 0f;
        }
        SetFill(time > 0f ? to : from);
    }

    /// <summary>Vừa đủ điểm lên bậc: vẫn là bậc cũ, thanh chạy tới đầy. Màn thăng hạng xong thì gọi
    /// <see cref="Show"/> để sang bậc mới.</summary>
    public void ShowFull(int previousRating, int value)
    {
        Show(previousRating);
        rating.text = RankLadder.Format(value);
        progress.text = "100 / 100";
        to = 1f;
        time = 0f;
    }

    void Update()
    {
        if (time >= FillDelay + FillSeconds) return;
        time += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01((time - FillDelay) / FillSeconds);
        SetFill(Mathf.Lerp(from, to, 1f - Mathf.Pow(1f - t, 3f)));
    }

    void SetFill(float value) => fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
}
