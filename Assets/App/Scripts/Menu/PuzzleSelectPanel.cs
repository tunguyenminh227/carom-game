using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn Chọn thế (task 50): lưới thẻ thế bi, lọc Tất cả/Chưa giải/Đã giải, nút "Thế kế
/// tiếp". Mở từ nút "Giải thế" ở Menu chính, đóng về đó (docs/menu-ui.md mục "2. Chọn thế").
/// </summary>
public class PuzzleSelectPanel : MonoBehaviour
{
    enum Filter { All, Unsolved, Solved }

    [SerializeField] GameObject panel;
    [Tooltip("Theo đúng thứ tự hiển thị, phần tử 0 là thế 1")]
    [SerializeField] PuzzleCardButton[] cards;
    [Tooltip("Dòng \"n/tổng đã giải\" dưới tiêu đề")]
    [SerializeField] TextMeshProUGUI progressText;
    [Tooltip("Ẩn khi panel mở (nút Menu chính), vì nền panel trong mờ để thấy phòng bida 3D như Menu")]
    [SerializeField] GameObject[] hideWhileOpen;

    [Header("Xếp lưới thẻ")]
    [Tooltip("Khung cuộn dọc chứa lưới; Content của nó là cha các thẻ")]
    [SerializeField] ScrollRect scroll;
    [SerializeField] float cardWidth = 330f;
    [SerializeField] float cardHeight = 370f;
    [SerializeField] float cardGap = 30f;

    Filter currentFilter = Filter.All;

    public int PuzzleCount => cards != null ? cards.Length : 0;

    /// <summary>Số thế đã giải, đọc lại từ <see cref="PuzzleProgress"/>.</summary>
    public int SolvedCount
    {
        get
        {
            int count = 0;
            if (cards == null) return count;
            foreach (PuzzleCardButton card in cards)
            {
                if (card == null) continue;
                card.Refresh();
                if (card.IsSolved) count++;
            }
            return count;
        }
    }

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void Open()
    {
        if (panel == null) return;
        panel.SetActive(true);
        SetHidden(true);
        ApplyFilter(currentFilter);
    }

    /// <summary>Gắn vào OnClick() nút "Quay lại".</summary>
    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        SetHidden(false);
    }

    void SetHidden(bool hidden)
    {
        if (hideWhileOpen == null) return;
        foreach (GameObject go in hideWhileOpen) if (go != null) go.SetActive(!hidden);
    }

    public void ShowAll() => ApplyFilter(Filter.All);
    public void ShowUnsolved() => ApplyFilter(Filter.Unsolved);
    public void ShowSolved() => ApplyFilter(Filter.Solved);

    /// <summary>Gắn vào onValueChanged của 3 Toggle lọc (viên thuốc): mỗi lần đổi chọn, toggle
    /// cũ báo false và toggle mới báo true, chỉ áp dụng khi báo true để không lọc hai lần.</summary>
    public void OnFilterAllChanged(bool on) { if (on) ShowAll(); }
    public void OnFilterUnsolvedChanged(bool on) { if (on) ShowUnsolved(); }
    public void OnFilterSolvedChanged(bool on) { if (on) ShowSolved(); }

    void ApplyFilter(Filter filter)
    {
        currentFilter = filter;
        if (cards == null) return;

        int solvedCount = 0;
        foreach (var card in cards)
        {
            if (card == null) continue;
            card.Refresh();
            if (card.IsSolved) solvedCount++;

            bool show;
            if (filter == Filter.Solved) show = card.IsSolved;
            else if (filter == Filter.Unsolved) show = !card.IsSolved;
            else show = true;

            card.gameObject.SetActive(show);
        }

        if (progressText != null) progressText.text = solvedCount + "/" + cards.Length + UiText.Pick(" solved", " đã giải");
        LayoutVisibleCards();
    }

    /// <summary>
    /// Xếp lại các thẻ đang hiện liền nhau (trái sang phải rồi xuống hàng), không chừa lỗ chỗ thẻ bị
    /// lọc. Số cột vừa bề rộng khung, lưới nằm giữa theo chiều ngang. Cao hơn khung thì cuộn dọc.
    /// </summary>
    void LayoutVisibleCards()
    {
        if (scroll == null || scroll.content == null) return;
        RectTransform content = scroll.content;
        Rect view = ((RectTransform)scroll.transform).rect;
        float scale = content.localScale.x > 0f ? content.localScale.x : 1f;

        // Khung chưa có kích thước (chưa dựng bố cục) thì tạm lấy 5 cột.
        int columns = view.width > 0f
            ? Mathf.Max(1, Mathf.FloorToInt((view.width / scale + cardGap) / (cardWidth + cardGap)))
            : 5;

        int shown = 0;
        foreach (var card in cards)
        {
            if (card == null || !card.gameObject.activeSelf) continue;
            var rect = (RectTransform)card.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2((shown % columns) * (cardWidth + cardGap), -(shown / columns) * (cardHeight + cardGap));
            shown++;
        }

        int usedColumns = Mathf.Clamp(shown, 1, columns);
        int rows = Mathf.Max(1, Mathf.CeilToInt(shown / (float)columns));
        content.sizeDelta = new Vector2(usedColumns * (cardWidth + cardGap) - cardGap, rows * (cardHeight + cardGap) - cardGap);

        scroll.StopMovement();
        scroll.horizontal = false;
        scroll.vertical = view.height <= 0f || content.sizeDelta.y * scale > view.height;
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
    }

    /// <summary>Gắn vào OnClick() nút "Thế kế tiếp": thế đang dở, nếu không có thì thế đầu tiên
    /// chưa giải.</summary>
    public void OnNextPuzzleClicked()
    {
        if (cards == null || cards.Length == 0) return;

        foreach (var card in cards)
        {
            card.Refresh();
            if (card.IsInProgress) { card.OnClicked(); return; }
        }

        foreach (var card in cards)
        {
            card.Refresh();
            if (!card.IsSolved) { card.OnClicked(); return; }
        }

        cards[0].OnClicked();
    }
}
