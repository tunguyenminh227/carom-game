using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nút bánh xe ở góc Menu (task 63): đĩa tự xoay, đèn chạy quanh viền, hào quang thở nhẹ phía sau. Hào quang
/// luôn có; còn lượt thì sáng và xoay nhanh, hết lượt thì dịu và xoay chậm. Đặt trên một Canvas riêng để việc xoay mỗi
/// khung hình không làm dựng lại lưới của cả Menu.
/// </summary>
public class PrizeWheelIcon : MonoBehaviour
{
    [SerializeField] RectTransform disc;
    [SerializeField] RectTransform bulbs;
    [SerializeField] Image rays;

    [Tooltip("Độ mỗi giây, theo chiều kim đồng hồ")]
    [SerializeField] float discSpeed = 60f;
    [SerializeField] float discSpeedNoTurn = 12f;
    [SerializeField] float raySpeed = 10f;
    [Tooltip("Độ sáng hào quang khi hết lượt, so với lúc còn lượt")]
    [SerializeField] float glowNoTurn = 0.6f;
    [Tooltip("Mỗi chừng này giây đèn nhảy sang bóng kế bên")]
    [SerializeField] float bulbStep = 0.35f;
    [Tooltip("Một nhịp thở của hào quang, giây")]
    [SerializeField] float pulseSeconds = 1.8f;

    const float BulbAngle = 360f / 16f;

    float nextCheck;
    bool hasTurn;

    void OnEnable() => nextCheck = 0f;

    void Update()
    {
        float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
        if (now >= nextCheck)
        {
            nextCheck = now + 1f;
            hasTurn = PrizeWheelStore.TurnsLeft > 0;
        }

        disc.Rotate(0f, 0f, -(hasTurn ? discSpeed : discSpeedNoTurn) * dt);
        float step = hasTurn ? bulbStep : bulbStep * 3f;
        bulbs.localRotation = Quaternion.Euler(0f, 0f, -BulbAngle * (Mathf.FloorToInt(now / step) % 16));

        float pulse = 0.5f + 0.5f * Mathf.Sin(now / pulseSeconds * Mathf.PI * 2f);
        rays.rectTransform.Rotate(0f, 0f, raySpeed * dt);
        rays.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1.06f, pulse);
        rays.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.65f, 1f, pulse) * (hasTurn ? 1f : glowNoTurn));
    }
}
