using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Một thẻ trong lưới màn Cây cơ (task 61): ảnh cây đứng dọc, tên, trạng thái (Đang dùng, Đã có,
/// số mảnh cơ để đổi hoặc bậc rank cần đạt kèm ổ khoá), dấu ✓ ở góc khi đang dùng. Bấm thẻ để xem trước
/// cây đó ở tấm lớn phía trên; dùng cây bằng nút ở tấm lớn.
/// </summary>
public class CueCardButton : MonoBehaviour
{
    static readonly Color EquippedColor = new Color32(0x7F, 0xCB, 0x9A, 0xFF);
    static readonly Color OwnedColor = new Color32(0xD9, 0xB9, 0x8A, 0xFF);
    static readonly Color PriceColor = new Color32(0xFF, 0xE3, 0xA3, 0xFF);
    static readonly Color LockedColor = new Color32(0x9B, 0x96, 0x8C, 0xFF);

    [SerializeField] string cueId;
    [SerializeField] CueSelectPanel panel;
    [SerializeField] Image plate;
    [SerializeField] Sprite plateSprite;
    [Tooltip("Tấm viền sáng cho thẻ đang xem")]
    [SerializeField] Sprite selectedPlateSprite;
    [SerializeField] Image cueImage;
    [SerializeField] TextMeshProUGUI nameText;
    [SerializeField] TextMeshProUGUI statusText;
    [Tooltip("Ổ khoá trước chữ trạng thái khi chưa mở")]
    [SerializeField] Image statusIcon;
    [SerializeField] Sprite lockIcon;
    [Tooltip("Chưa dùng: để dành cho giá coin khi có cửa hàng")]
    [SerializeField] Sprite coinIcon;
    [Tooltip("Dấu ✓ góc trên phải khi đang dùng")]
    [SerializeField] GameObject equippedBadge;

    public string CueId => cueId;

    /// <summary>Mã pattern của cây trên thẻ, 0 khi cây không có pattern. Mỗi cây Legend cùng loại là một thẻ riêng.</summary>
    public int Pattern { get; private set; }

    /// <summary>Thẻ đang dùng ảnh vân gốc tạm, chờ <see cref="LoadImage"/>.</summary>
    public bool NeedsImage => CueCatalog.Find(cueId) is CueCatalog.Cue cue && !CueThumbnail.IsReady(cue, Pattern);

    public void Bind(string id, int pattern)
    {
        cueId = id;
        Pattern = pattern;
    }

    /// <summary>Chụp ảnh đúng vân của cây này, tốn một lần vẽ.</summary>
    public void LoadImage()
    {
        if (cueImage != null) cueImage.sprite = CueThumbnail.Get(CueCatalog.Find(cueId), Pattern);
    }

    public void Refresh(bool selected)
    {
        CueCatalog.Cue cue = CueCatalog.Find(cueId);
        if (cue == null) return;
        bool equipped = CueCatalog.IsEquipped(cue, Pattern);
        bool owned = CueCatalog.IsOwned(cue);

        if (plate != null) plate.sprite = selected && selectedPlateSprite != null ? selectedPlateSprite : plateSprite;
        if (cueImage != null)
        {
            Sprite preview = CueThumbnail.GetReady(cue, Pattern);
            if (preview != null) cueImage.sprite = preview;
        }
        if (nameText != null) nameText.text = cue.Name;
        if (equippedBadge != null) equippedBadge.SetActive(equipped);

        Sprite icon = null;
        if (statusText != null)
        {
            string code = Pattern != 0 ? CuePattern.Label(Pattern) + " · " : "";
            if (equipped) { statusText.text = code + UiText.Pick("Equipped", "Đang dùng"); statusText.color = EquippedColor; }
            else if (owned) { statusText.text = code + UiText.Pick("Owned", "Đã có"); statusText.color = OwnedColor; }
            else
            {
                statusText.text = CueCatalog.UnlockShort(cue);
                statusText.color = PrizeWheelStore.CanAfford(cue) ? PriceColor : LockedColor;
                icon = lockIcon;
            }
        }
        if (statusIcon != null)
        {
            statusIcon.gameObject.SetActive(icon != null);
            statusIcon.sprite = icon;
            statusIcon.color = icon == lockIcon ? LockedColor : Color.white;
            if (icon != null) PlaceIconBeforeText();
        }
        if (icon == null && statusText != null)
            statusText.rectTransform.anchoredPosition = new Vector2(0f, statusText.rectTransform.anchoredPosition.y);
    }

    /// <summary>Icon đứng ngay trước chữ, cả cụm nằm giữa thẻ.</summary>
    void PlaceIconBeforeText()
    {
        statusText.ForceMeshUpdate();
        float textWidth = statusText.preferredWidth;
        var iconRect = statusIcon.rectTransform;
        const float gap = 10f;
        float total = iconRect.sizeDelta.x + gap + textWidth;
        iconRect.anchoredPosition = new Vector2(-total / 2f + iconRect.sizeDelta.x / 2f, iconRect.anchoredPosition.y);
        statusText.rectTransform.anchoredPosition = new Vector2((iconRect.sizeDelta.x + gap) / 2f, statusText.rectTransform.anchoredPosition.y);
    }

    /// <summary>Gắn vào OnClick() của cả thẻ: xem trước cây này.</summary>
    public void OnClicked()
    {
        if (panel != null) panel.Select(cueId, Pattern);
    }
}
