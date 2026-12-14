using UnityEngine;

/// <summary>
/// Lớp phủ Cài đặt (task 51 sẽ thêm nội dung thật: âm lượng, vệt bi, ngôn ngữ...). Dùng chung
/// cho Menu chính và Tạm dừng — mở từ đâu thì đóng về đó, chỉ ẩn/hiện, không đổi scene.
/// </summary>
public class SettingsOverlay : MonoBehaviour
{
    [SerializeField] GameObject panel;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    /// <summary>Gắn vào OnClick() nút "Cài đặt".</summary>
    public void Open()
    {
        if (panel != null) panel.SetActive(true);
    }

    /// <summary>Gắn vào OnClick() nút Đóng.</summary>
    public void Close()
    {
        if (panel != null) panel.SetActive(false);
    }
}
