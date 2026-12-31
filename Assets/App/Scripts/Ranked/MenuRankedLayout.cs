using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nút Ranked ở Menu chính (task 66). Bản có Ranked (<see cref="RankedClient.Available"/>) thì hiện nút và
/// dời các nút khác theo bố cục mới; bản phát hành giữ nguyên bố cục cũ, không có nút này.
/// Hai bố cục do RankedUiBuilder ghi sẵn.
/// </summary>
public class MenuRankedLayout : MonoBehaviour
{
    [Serializable]
    public struct Placement
    {
        public RectTransform rect;
        public Vector2 anchorMin, anchorMax, pivot, position, size;
    }

    [SerializeField] GameObject rankedButton;
    [SerializeField] RankBadge badge;
    [SerializeField] TextMeshProUGUI rankName, rating;
    [Tooltip("Chỗ của các nút khi có nút Ranked")]
    [SerializeField] Placement[] placements;
    [Tooltip("Nút Thế ngày nhường tấm đỏ cho Ranked, chuyển sang tấm gỗ")]
    [SerializeField] Image dailyPlate;
    [SerializeField] Sprite woodPlate;
    [SerializeField] TextMeshProUGUI dailyTitle;
    [SerializeField] Color dailyTitleColor;
    [SerializeField] TextMeshProUGUI[] smallDetails;
    [Tooltip("Số thế đã giải, chỉ có ở bố cục này")]
    [SerializeField] TextMeshProUGUI puzzlesDetail;
    [SerializeField] PuzzleSelectPanel puzzles;

    TextMeshProUGUI rankedDetail;
    string rankedDetailText;

    void Awake()
    {
        rankedDetail = rankedButton.transform.Find("Detail").GetComponent<TextMeshProUGUI>();
        rankedDetailText = rankedDetail.text;
        rankedButton.SetActive(RankedClient.Available);
        puzzlesDetail.gameObject.SetActive(RankedClient.Available);
        if (!RankedClient.Available) return;

        foreach (Placement p in placements)
        {
            p.rect.anchorMin = p.anchorMin;
            p.rect.anchorMax = p.anchorMax;
            p.rect.pivot = p.pivot;
            p.rect.anchoredPosition = p.position;
            p.rect.sizeDelta = p.size;
        }
        dailyPlate.sprite = woodPlate;
        dailyTitle.enableVertexGradient = false;
        dailyTitle.color = dailyTitleColor;
        foreach (TextMeshProUGUI detail in smallDetails) detail.alignment = TextAlignmentOptions.CaplineLeft;
    }

    void OnEnable()
    {
        UiText.Changed += Refresh;
        AccountClient.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        UiText.Changed -= Refresh;
        AccountClient.Changed -= Refresh;
    }

    void Refresh()
    {
        if (!RankedClient.Available) return;
        // Khách chưa có bậc hạng (task 71).
        bool signedIn = AccountClient.IsSignedIn;
        badge.gameObject.SetActive(signedIn);
        rankName.gameObject.SetActive(signedIn);
        rating.gameObject.SetActive(signedIn);
        rankedDetail.text = signedIn ? rankedDetailText : UiText.Pick("Log in to play", "Đăng nhập để chơi");

        int value = RankedClient.Service.Profile.rating, rank = RankLadder.For(value);
        badge.Show(rank);
        rankName.text = RankLadder.Name(rank).ToUpper();
        rating.text = RankLadder.Format(value);
        puzzlesDetail.text = puzzles != null ? puzzles.SolvedCount + " / " + puzzles.PuzzleCount : "";
    }
}
