using TMPro;
using UnityEngine;

/// <summary>
/// Một thẻ thế bi trong màn Chọn thế (task 50). Bấm cả thẻ để vào bàn với đúng thế này.
/// Trạng thái đọc từ <see cref="PuzzleProgress"/>, do màn giải thế (task 21) ghi:
/// "Đã giải · n lượt", "Đang dở", "Chưa thử" (docs/menu-ui.md mục 2).
/// </summary>
public class PuzzleCardButton : MonoBehaviour
{
    static readonly Color SolvedColor = new Color32(0x7B, 0xC9, 0x7E, 0xFF);
    static readonly Color NotTriedColor = new Color32(0xB0, 0x8D, 0x57, 0xFF);
    static readonly Color InProgressColor = new Color32(0xD9, 0xB9, 0x8A, 0xFF);

    [Tooltip("1-based, khớp thứ tự hiển thị và SceneFlow.GoToTable")]
    [SerializeField] int puzzleIndex;
    [Tooltip("id thế, ví dụ the-001, dùng để tra PuzzleProgress")]
    [SerializeField] string puzzleId;
    [SerializeField] TextMeshProUGUI statusText;

    public bool IsSolved { get; private set; }
    public bool IsInProgress { get; private set; }

    void Start() => Refresh();

    public void Refresh()
    {
        IsSolved = PuzzleProgress.IsSolved(puzzleId);
        IsInProgress = !IsSolved && PuzzleProgress.IsTried(puzzleId);
        if (statusText == null) return;
        if (IsSolved)
        {
            int tries = PuzzleProgress.BestTries(puzzleId);
            statusText.text = tries > 0
                ? UiText.Pick(tries == 1 ? "Solved · 1 try" : "Solved · " + tries + " tries", "Đã giải · " + tries + " lượt")
                : UiText.Pick("Solved", "Đã giải");
        }
        else statusText.text = IsInProgress ? UiText.Pick("In progress", "Đang dở") : UiText.Pick("Not tried", "Chưa thử");
        statusText.color = IsSolved ? SolvedColor : IsInProgress ? InProgressColor : NotTriedColor;
    }

    /// <summary>Gắn vào OnClick() của cả thẻ, và dùng cho nút "Thế kế tiếp".</summary>
    public void OnClicked() => SceneFlow.GoToTable(puzzleIndex);
}
