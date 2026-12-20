using TMPro;
using UnityEngine;

/// <summary>
/// Danh sách bài học (task 26): 3 thẻ bài, bài sau mở khi xong bài trước. Mở từ nút "Bài học" ở
/// Menu chính, đóng về đó; [Back] của Android cũng về Menu chính (docs/menu-ui.md, Sơ đồ luồng).
/// Nền giống màn Chọn thế: thấy phòng bida 3D qua lớp tối.
/// </summary>
public class LessonSelectPanel : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [Tooltip("Theo thứ tự bài, phần tử 0 là bài 1")]
    [SerializeField] LessonCardButton[] cards;
    [Tooltip("Dòng \"n/3 bài xong\" dưới tiêu đề")]
    [SerializeField] TextMeshProUGUI progressText;
    [Tooltip("Ẩn khi panel mở (nút Menu chính)")]
    [SerializeField] GameObject[] hideWhileOpen;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    void OnEnable() => UiText.Changed += Refresh;
    void OnDisable() => UiText.Changed -= Refresh;

    void Update()
    {
        // Nút quay lại của Android (Esc trong Editor).
        if (IsOpen && UnityEngine.InputSystem.Keyboard.current != null
            && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    public void Open()
    {
        if (panel == null) return;
        panel.SetActive(true);
        SetHidden(true);
        Refresh();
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

    void Refresh()
    {
        if (!IsOpen) return;
        int next = NextLesson();
        if (cards != null) foreach (var card in cards) if (card != null) card.Refresh(card.LessonIndex == next);
        if (progressText != null) progressText.text = LessonProgress.DoneCount + "/" + LessonProgress.Count + UiText.Pick(" done", " bài xong");
    }

    /// <summary>Bài đầu tiên chưa xong; xong hết thì 0.</summary>
    public static int NextLesson()
    {
        for (int i = 1; i <= LessonProgress.Count; i++) if (!LessonProgress.IsDone(i)) return i;
        return 0;
    }
}
