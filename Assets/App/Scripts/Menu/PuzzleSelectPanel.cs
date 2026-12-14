using UnityEngine;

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

    Filter currentFilter = Filter.All;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void Open()
    {
        if (panel == null) return;
        panel.SetActive(true);
        ApplyFilter(currentFilter);
    }

    /// <summary>Gắn vào OnClick() nút "Quay lại".</summary>
    public void Close()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void ShowAll() => ApplyFilter(Filter.All);
    public void ShowUnsolved() => ApplyFilter(Filter.Unsolved);
    public void ShowSolved() => ApplyFilter(Filter.Solved);

    void ApplyFilter(Filter filter)
    {
        currentFilter = filter;
        if (cards == null) return;

        foreach (var card in cards)
        {
            if (card == null) continue;
            card.Refresh();

            bool show;
            if (filter == Filter.Solved) show = card.IsSolved;
            else if (filter == Filter.Unsolved) show = !card.IsSolved;
            else show = true;

            card.gameObject.SetActive(show);
        }
    }

    /// <summary>Gắn vào OnClick() nút "Thế kế tiếp": thế đang dở (chưa có khái niệm này, task
    /// 21) hoặc thế đầu tiên chưa giải.</summary>
    public void OnNextPuzzleClicked()
    {
        if (cards == null || cards.Length == 0) return;

        foreach (var card in cards)
        {
            card.Refresh();
            if (!card.IsSolved) { card.OnClicked(); return; }
        }

        cards[0].OnClicked();
    }
}
