using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bài học (task 26): vòng sáng nhấp nháy sau nút người mới cần dùng ở bước đang làm (chấm điểm
/// chạm hoặc thanh lực, theo <see cref="Carom.Core.LessonStep.pointAt"/>), để không cần ai giải
/// thích. Chỉ hiện lúc đang ngắm và chưa đánh cú nào ở bước đó.
///
/// Tạo lúc chạy (PuzzleLoader thêm khi vào bài học), tự tìm nút trong scene, nên không phải sửa
/// scene CaromTable. Vòng sáng là bản sao hình của chính nút, tô vàng, nằm ngay sau nút, cùng
/// CanvasGroup nên ẩn theo cụm điều khiển.
/// </summary>
public class LessonPointer : MonoBehaviour
{
    const int PointContact = 1, PointPower = 2;
    static readonly Color Glow = new Color32(0xF0, 0xCF, 0x86, 0xFF);

    PuzzleSession session;
    ShotPlayer shotPlayer;
    RectTransform contactTarget, powerTarget;
    Image contactHalo, powerHalo;

    public void Init(PuzzleSession owner)
    {
        session = owner;
        shotPlayer = FindAnyObjectByType<ShotPlayer>();

        var picker = FindAnyObjectByType<ContactPointPicker>();
        if (picker != null)
        {
            // Picker nằm trên vùng chạm trong suốt; hình quả bi là cha của nó.
            contactTarget = picker.transform.parent is RectTransform ball && ball.GetComponent<Image>() != null
                ? ball : (RectTransform)picker.transform;
            contactHalo = CreateHalo(contactTarget);
        }

        var bar = FindAnyObjectByType<PowerPullBar>();
        if (bar != null)
        {
            powerTarget = (RectTransform)bar.transform;
            powerHalo = CreateHalo(powerTarget);
        }
    }

    static Image CreateHalo(RectTransform target)
    {
        var source = target.GetComponent<Image>();
        if (source == null || target.parent == null) return null;

        var go = new GameObject(target.name + "LessonHalo", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(target.parent, false);
        go.transform.SetSiblingIndex(target.GetSiblingIndex()); // ngay sau nút: vẽ trước nút
        var image = go.GetComponent<Image>();
        image.sprite = source.sprite;
        image.type = source.type;
        image.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
        image.raycastTarget = false;
        go.SetActive(false);
        return image;
    }

    void LateUpdate()
    {
        int pointAt = 0;
        bool aiming = session != null && session.IsLesson
            && session.CurrentPhase == PuzzleSession.Phase.Aiming
            && session.AttemptsUsed == 0 && !session.ShowingHint
            && (shotPlayer == null || !shotPlayer.IsPlaying);
        if (aiming) pointAt = session.Step.pointAt;

        // Nhấp nháy 1,2 giây một nhịp, dùng thời gian thật để vẫn nhịp đều khi Time.timeScale đổi.
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI / 1.2f);
        Follow(contactHalo, contactTarget, pointAt == PointContact, 1.18f + 0.14f * pulse, pulse);
        Follow(powerHalo, powerTarget, pointAt == PointPower, 1.10f + 0.06f * pulse, pulse);
    }

    static void Follow(Image halo, RectTransform target, bool show, float grow, float pulse)
    {
        if (halo == null || target == null) return;
        if (halo.gameObject.activeSelf != show) halo.gameObject.SetActive(show);
        if (!show) return;

        // Chép vị trí, cỡ của nút mỗi khung hình vì quả bi điểm chạm phóng to khi giữ tay.
        RectTransform rect = halo.rectTransform;
        rect.anchorMin = target.anchorMin;
        rect.anchorMax = target.anchorMax;
        rect.pivot = target.pivot;
        rect.sizeDelta = target.sizeDelta;
        rect.anchoredPosition = target.anchoredPosition;
        rect.localRotation = target.localRotation;
        Vector3 scale = target.localScale;
        rect.localScale = new Vector3(scale.x * grow, scale.y * grow, 1f);
        halo.color = new Color(Glow.r, Glow.g, Glow.b, 0.35f + 0.45f * pulse);
    }

    void OnDestroy()
    {
        if (contactHalo != null) Destroy(contactHalo.gameObject);
        if (powerHalo != null) Destroy(powerHalo.gameObject);
    }
}
