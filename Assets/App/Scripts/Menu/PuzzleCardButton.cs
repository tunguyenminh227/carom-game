using TMPro;
using UnityEngine;

/// <summary>
/// Một thẻ thế bi trong màn Chọn thế (task 50). Bấm cả thẻ để vào bàn với đúng thế này.
/// Trạng thái "đã giải" đọc từ <see cref="PuzzleProgress"/> — task 21 (chưa làm) sẽ là nơi
/// ghi giá trị đó khi người chơi giải xong.
/// </summary>
public class PuzzleCardButton : MonoBehaviour
{
    static readonly Color SolvedColor = new Color32(0x7B, 0xC9, 0x7E, 0xFF);
    static readonly Color NotTriedColor = new Color32(0xB0, 0x8D, 0x57, 0xFF);

    [Tooltip("1-based, khớp thứ tự hiển thị và SceneFlow.GoToTable")]
    [SerializeField] int puzzleIndex;
    [Tooltip("id thế, ví dụ the-001, dùng để tra PuzzleProgress")]
    [SerializeField] string puzzleId;
    [SerializeField] TextMeshProUGUI statusText;

    public bool IsSolved { get; private set; }

    void Start() => Refresh();

    public void Refresh()
    {
        IsSolved = PuzzleProgress.IsSolved(puzzleId);
        if (statusText == null) return;
        statusText.text = IsSolved ? UiText.Pick("Solved", "Đã giải") : UiText.Pick("Not tried", "Chưa thử");
        statusText.color = IsSolved ? SolvedColor : NotTriedColor;
    }

    /// <summary>Gắn vào OnClick() của cả thẻ, và dùng cho nút "Thế kế tiếp".</summary>
    public void OnClicked() => SceneFlow.GoToTable(puzzleIndex);
}
