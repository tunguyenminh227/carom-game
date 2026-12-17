using UnityEngine;

/// <summary>
/// Đặt cột điều khiển giữa khung theo chiều dọc. Màn thấp quá, cột chạm khung xem hai bi ở
/// góc trên thì đẩy cột xuống vừa đủ. Gắn trên khung cha để nhận sự kiện đổi kích thước.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ControlColumnPlacement : MonoBehaviour
{
    [SerializeField] RectTransform column;
    [Tooltip("Khoảng phải chừa trống ở trên cùng khung, đơn vị Canvas")]
    [SerializeField] float topReserved;

    void OnEnable() => Place();
    void OnRectTransformDimensionsChange() => Place();

    void Place()
    {
        if (column == null) return;
        float spare = (((RectTransform)transform).rect.height - column.rect.height) / 2f;
        // Không đẩy quá mép dưới của khung.
        float down = Mathf.Clamp(topReserved - spare, 0f, Mathf.Max(0f, spare));
        column.anchoredPosition = new Vector2(column.anchoredPosition.x, -down);
    }
}
