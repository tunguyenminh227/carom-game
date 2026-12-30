using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chuyển động của thẻ ở hàng trên cùng: mỗi lần bật thì mở ra từ trái sang phải, tắt thì thu lại từ phải
/// về trái như cuộn giấy. Thu hẹp chính tấm nền (cắt 9 mảnh) nên mép phải luôn đủ viền; chữ giữ nguyên chỗ
/// và bị che dần, không xuống dòng lại. Chạy theo Time.deltaTime nên Tạm dừng thì đứng yên.
/// </summary>
public class TopCardMotion : MonoBehaviour
{
    const float OpenSeconds = 0.4f, CloseSeconds = 0.35f;
    // Hẹp nhất là vừa hai mép viền của tấm gỗ (spriteBorder 63 mỗi bên). Hẹp dưới FadeWidth thì mờ dần.
    const float MinWidth = 130f, FadeWidth = 260f;
    // Chữ không được đè lên viền phải trong lúc tấm còn hẹp.
    const float RightFrame = 50f;
    // Khung hình đầu sau khi tải cảnh thường dài, không cho nó nuốt mất hiệu ứng.
    const float MaxStep = 0.05f;

    RectTransform rect;
    CanvasGroup group;
    RectMask2D mask;
    TextMeshProUGUI[] texts;
    // Tấm đang bị thu hẹp bao nhiêu so với cỡ thật.
    float shrink;
    float time, closeAt;
    Action closing;

    void Awake()
    {
        rect = (RectTransform)transform;
        texts = GetComponentsInChildren<TextMeshProUGUI>(true);
        if (!TryGetComponent(out group)) group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = group.interactable = false;
        mask = gameObject.AddComponent<RectMask2D>();
        mask.padding = new Vector4(0f, 0f, RightFrame, 0f);
    }

    void OnEnable() => Open();

    void OnDisable() => RestoreSize();

    void Open()
    {
        time = 0f;
        Stay();
        Draw();
    }

    /// <summary>Thẻ ở lại cho tới khi gọi <see cref="Close"/>. Đang thu lại dở thì mở ra lại.</summary>
    public void Stay()
    {
        bool wasClosing = time >= closeAt;
        closeAt = float.PositiveInfinity;
        closing = null;
        if (wasClosing) Open();
    }

    /// <summary>Mở đủ rồi đứng <paramref name="seconds"/> giây thì thu lại; lúc bắt đầu thu gọi <paramref name="onClosing"/>.</summary>
    public void CloseAfter(float seconds, Action onClosing)
    {
        closeAt = Mathf.Max(time, OpenSeconds) + seconds;
        closing = onClosing;
    }

    /// <summary>Thu lại ngay rồi tự tắt.</summary>
    public void Close()
    {
        if (time >= closeAt) return;
        // Mới mở dở thì thu từ đúng bề rộng đang có: mở theo 1 − (1 − t)³, thu theo 1 − t³.
        float opened = Mathf.Clamp01(time / OpenSeconds), rest = 1f - opened;
        closeAt = time - CloseSeconds * rest;
        closing = null;
    }

    void Update()
    {
        time += Mathf.Min(Time.deltaTime, MaxStep);
        if (time >= closeAt && closing != null)
        {
            Action started = closing;
            closing = null;
            started();
        }
        if (time >= closeAt + CloseSeconds)
        {
            gameObject.SetActive(false);
            return;
        }
        Draw();
    }

    /// <summary>Trả thẻ về cỡ thật để đo và xếp chữ. Xếp xong gọi <see cref="Draw"/>.</summary>
    public void RestoreSize() => SetShrink(0f);

    public void Draw()
    {
        float open;
        if (time < closeAt)
        {
            float rest = 1f - Mathf.Clamp01(time / OpenSeconds);
            open = 1f - rest * rest * rest;
        }
        else
        {
            float t = Mathf.Clamp01((time - closeAt) / CloseSeconds);
            open = 1f - t * t * t;
        }

        float full = rect.rect.width + shrink, width = Mathf.Lerp(MinWidth, full, open);
        SetShrink(full - width);
        mask.enabled = open < 1f;
        group.alpha = Mathf.Clamp01((width - MinWidth) / (FadeWidth - MinWidth));
    }

    void SetShrink(float value)
    {
        float change = value - shrink;
        shrink = value;
        if (change == 0f) return;
        rect.offsetMax -= new Vector2(change, 0f);
        // Chữ neo theo hai mép thẻ, nên nới lại đúng phần vừa thu để không bị xuống dòng.
        foreach (TextMeshProUGUI text in texts) text.rectTransform.offsetMax += new Vector2(change, 0f);
    }
}
