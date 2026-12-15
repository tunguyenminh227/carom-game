using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Đổi hình nền (và chữ, nếu có) của một viên thuốc (Pill) theo trạng thái bật/tắt của
/// <see cref="Toggle"/> đi kèm, theo docs/menu-ui-style.md ("Viên thuốc... nền đỏ rượu hoặc
/// vàng khi đang chọn"). Dùng cho dòng Vệt đường bi (chữ đổi Bật/Tắt) và cặp nút chọn ngôn
/// ngữ (chỉ đổi màu nền, giữ nguyên chữ).
/// </summary>
[RequireComponent(typeof(Toggle))]
public class PillToggleVisual : MonoBehaviour
{
    [SerializeField] Image background;
    [SerializeField] Sprite onSprite;
    [SerializeField] Sprite offSprite;
    [SerializeField] TextMeshProUGUI label;
    [SerializeField] string onText = "";
    [SerializeField] string offText = "";
    [SerializeField] Color onTextColor = Color.white;
    [SerializeField] Color offTextColor = Color.white;

    Toggle toggle;

    void Awake()
    {
        toggle = GetComponent<Toggle>();
        toggle.onValueChanged.AddListener(Apply);
    }

    void OnEnable() => Apply(toggle.isOn);

    void Apply(bool isOn)
    {
        if (background != null) background.sprite = isOn ? onSprite : offSprite;
        if (label == null) return;
        if (!string.IsNullOrEmpty(onText)) label.text = isOn ? onText : offText;
        label.color = isOn ? onTextColor : offTextColor;
    }
}
