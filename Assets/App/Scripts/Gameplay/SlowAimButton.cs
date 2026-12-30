using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nút bật/tắt xoay cơ chậm (<see cref="AimController.SlowAim"/>). Đang bật thì đồng xu chuyển sang vàng và có
/// quầng sáng nhẹ phía sau.
/// </summary>
public class SlowAimButton : MonoBehaviour
{
    [SerializeField] AimController aim;
    [SerializeField] Image coin, icon, halo;
    [SerializeField] Sprite offCoin, onCoin;
    [SerializeField] Color offIconColor, onIconColor;

    void OnEnable() => Draw();

    /// <summary>Nút bấm gọi hàm này.</summary>
    public void Toggle()
    {
        aim.SlowAim = !aim.SlowAim;
        Draw();
    }

    void Draw()
    {
        bool on = aim.SlowAim;
        coin.sprite = on ? onCoin : offCoin;
        icon.color = on ? onIconColor : offIconColor;
        halo.enabled = on;
    }

    void Update()
    {
        if (!halo.enabled) return;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI / 1.8f);
        Color color = halo.color;
        color.a = 0.2f + 0.25f * pulse;
        halo.color = color;
        float scale = 1.08f + 0.06f * pulse;
        halo.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }
}
