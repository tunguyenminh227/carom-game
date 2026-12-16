using UnityEngine;

/// <summary>
/// Lớp phủ Cài đặt (task 51 sẽ thêm nội dung thật: âm lượng, vệt bi, ngôn ngữ...). Dùng chung
/// cho Menu chính và Tạm dừng — mở từ đâu thì đóng về đó, chỉ ẩn/hiện, không đổi scene.
/// </summary>
public class SettingsOverlay : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [Tooltip("UI phía dưới cần ẩn khi Cài đặt mở, vì nền Cài đặt trong suốt để thấy scene phía sau")]
    [SerializeField] GameObject[] hideWhileOpen;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    /// <summary>Gắn vào OnClick() nút "Cài đặt".</summary>
    public void Open()
    {
        SetOpen(true);
    }

    /// <summary>Gắn vào OnClick() nút Đóng.</summary>
    public void Close()
    {
        SetOpen(false);
    }

    void SetOpen(bool open)
    {
        if (panel == null) return;
        panel.SetActive(open);
        if (hideWhileOpen == null) return;
        foreach (GameObject go in hideWhileOpen)
        {
            if (go != null) go.SetActive(!open);
        }
    }
}
