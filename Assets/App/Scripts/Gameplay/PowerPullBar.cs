using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Thanh lực hình cây cơ (docs/menu-ui.md mục 5): đặt tay vào thanh, kéo xuống để lấy lực, thả
/// tay là bắn. Lực tính theo đoạn kéo từ chỗ đặt tay, nên đặt ở đâu trên thanh cũng được. Đẩy
/// cơ về lại trên cùng rồi thả thì huỷ, không bắn. Hình cơ là cây đang dùng (<see cref="CueCatalog.Equipped"/>).
/// </summary>
public class PowerPullBar : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
{
    [Tooltip("Hình cây cơ, trượt xuống theo ngón tay")]
    [SerializeField] RectTransform cue;
    [Tooltip("Kéo xuống bao nhiêu pixel UI thì đủ lực tối đa")]
    [SerializeField] float travel = 480f;
    [Tooltip("Thả tay khi lực chưa tới mức này thì coi như huỷ, 0..1")]
    [SerializeField] float cancelBelow = 0.05f;
    [Tooltip("Số % lực ở đầu thanh, chỉ hiện khi đã đủ lực để bắn")]
    [SerializeField] TextMeshProUGUI percentLabel;

    /// <summary>Lực đang kéo, 0..1.</summary>
    public float Value { get; private set; }

    public bool IsPulling { get; private set; }

    /// <summary>Lực đặt sẵn, 0..1: kéo tới vạch xanh là hết, thả ở đâu cũng bắn đúng lực này (bài bộ số, task 72).
    /// 0 là kéo tự do.</summary>
    public float FixedPower
    {
        get => fixedPower;
        set
        {
            fixedPower = Mathf.Clamp01(value);
            ShowFixedMark();
        }
    }

    /// <summary>Thả tay khi đã đủ lực. Tham số là lực 0..1.</summary>
    public event Action<float> Released;

    // Ảnh T_UI_Cue_*: 2048 × 128, đầu cơ bên phải; cây cơ chiếm x 20..2028, cán dày 42 pixel.
    const float ArtWidth = 2048f, ArtHeight = 128f, ArtButt = 20f, ArtTip = 2028f, ArtThickness = 42f;
    /// <summary>Bề dày cán trên thanh lực, bằng ảnh cơ gốc của thanh. Dày hơn tỉ lệ thật cho dễ nhìn.</summary>
    const float CueThickness = 24f;

    static readonly Color FixedMarkColor = new Color32(0x8F, 0xDC, 0x93, 0xFF);

    float fixedPower;
    Image fixedMark;
    Image cueSkin;
    RectTransform rect;
    float cueRestY;
    float startY;
    int pointerId;

    void Awake()
    {
        rect = (RectTransform)transform;
        if (cue != null) cueRestY = cue.anchoredPosition.y;
        ResetPull();
    }

    void OnEnable() => ShowCue(CueThumbnail.Get(CueCatalog.Equipped, CueCatalog.EquippedPattern));

    void OnDisable() => ResetPull();

    /// <summary>Vẽ ảnh <paramref name="sprite"/> của cây đang dùng thay cho ảnh cơ có sẵn trong scene. Thiếu ảnh thì giữ ảnh có sẵn.</summary>
    void ShowCue(Sprite sprite)
    {
        if (cue == null || sprite == null) return;
        if (cueSkin == null)
        {
            var go = new GameObject("CueSkin", typeof(RectTransform), typeof(Image));
            var skinRect = (RectTransform)go.transform;
            skinRect.SetParent(cue, false);
            // Ảnh nằm ngang nên xoay 90° cho đầu cơ lên trên, đầu cơ trùng mép trên của cue để vạch lực vẫn đúng.
            skinRect.anchorMin = skinRect.anchorMax = new Vector2(0.5f, 1f);
            skinRect.pivot = new Vector2(ArtTip / ArtWidth, 0.5f);
            skinRect.sizeDelta = new Vector2(cue.rect.height * ArtWidth / (ArtTip - ArtButt), CueThickness * ArtHeight / ArtThickness);
            skinRect.anchoredPosition = Vector2.zero;
            skinRect.localEulerAngles = new Vector3(0f, 0f, 90f);
            cueSkin = go.GetComponent<Image>();
            cueSkin.raycastTarget = false;
            if (cue.TryGetComponent(out Image original)) original.enabled = false;
        }
        cueSkin.sprite = sprite;
    }

    void ShowFixedMark()
    {
        if (cue == null) return;
        if (fixedMark == null)
        {
            if (fixedPower <= 0f) return;
            var go = new GameObject("FixedPowerMark", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(cue.parent, false);
            go.transform.SetSiblingIndex(cue.GetSiblingIndex()); // vẽ sau lưng cây cơ
            fixedMark = go.GetComponent<Image>();
            fixedMark.color = FixedMarkColor;
            fixedMark.raycastTarget = false;
        }
        fixedMark.enabled = fixedPower > 0f;
        RectTransform mark = fixedMark.rectTransform;
        mark.anchorMin = new Vector2(0f, cue.anchorMin.y);
        mark.anchorMax = new Vector2(1f, cue.anchorMax.y);
        mark.pivot = new Vector2(0.5f, 0.5f);
        mark.sizeDelta = new Vector2(0f, 8f);
        // Đầu cơ ở mép trên của cue, nên vạch trùng chỗ đầu cơ khi kéo đúng lực.
        mark.anchoredPosition = new Vector2(0f, cueRestY + (1f - cue.pivot.y) * cue.rect.height - fixedPower * travel);
    }

    // Tạm dừng giữa lúc đang kéo: huỷ, không để lúc thả tay lại bắn.
    void Update()
    {
        if (IsPulling && Time.timeScale == 0f) ResetPull();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsPulling || Time.timeScale == 0f || !TryGetY(eventData, out startY)) return;
        pointerId = eventData.pointerId;
        IsPulling = true;
        SetValue(0f);
    }

    public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

    public void OnDrag(PointerEventData eventData)
    {
        if (!IsPulling || eventData.pointerId != pointerId || !TryGetY(eventData, out float y)) return;
        SetValue((startY - y) / travel);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!IsPulling || eventData.pointerId != pointerId) return;
        float power = Value;
        ResetPull();
        if (power >= cancelBelow) Released?.Invoke(fixedPower > 0f ? fixedPower : power);
    }

    void ResetPull()
    {
        IsPulling = false;
        SetValue(0f);
    }

    void SetValue(float value)
    {
        Value = Mathf.Clamp(value, 0f, fixedPower > 0f ? fixedPower : 1f);
        if (cue != null) cue.anchoredPosition = new Vector2(cue.anchoredPosition.x, cueRestY - Value * travel);

        if (percentLabel == null) return;
        percentLabel.enabled = IsPulling && Value >= cancelBelow;
        percentLabel.text = Mathf.RoundToInt(Value * 100f) + "%";
    }

    bool TryGetY(PointerEventData eventData, out float y)
    {
        bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 local);
        y = local.y;
        return ok;
    }
}
