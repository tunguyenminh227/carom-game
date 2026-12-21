using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Một thẻ trong lưới màn Cây cơ (task 61): ảnh cây đứng dọc, tên, trạng thái (Đang dùng, Đã có,
/// giá coin hoặc bậc rank cần đạt kèm ổ khoá), dấu ✓ ở góc khi đang dùng. Bấm thẻ để xem trước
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
    [Tooltip("Ổ khoá (cây cần rank) hoặc đồng coin (cây mua bằng coin) trước chữ trạng thái")]
    [SerializeField] Image statusIcon;
    [SerializeField] Sprite lockIcon;
    [SerializeField] Sprite coinIcon;
    [Tooltip("Dấu ✓ góc trên phải khi đang dùng")]
    [SerializeField] GameObject equippedBadge;

    public string CueId => cueId;

    public void Refresh(bool selected)
    {
        CueCatalog.Cue cue = CueCatalog.Find(cueId);
        if (cue == null) return;
        bool equipped = cue == CueCatalog.Equipped;
        bool owned = CueCatalog.IsOwned(cue);

        if (plate != null) plate.sprite = selected && selectedPlateSprite != null ? selectedPlateSprite : plateSprite;
        if (cueImage != null)
        {
            Sprite preview = CueCatalog.LoadPreview(cue);
            if (preview != null) cueImage.sprite = preview;
        }
        if (nameText != null) nameText.text = cue.Name;
        if (equippedBadge != null) equippedBadge.SetActive(equipped);

        Sprite icon = null;
        if (statusText != null)
        {
            if (equipped) { statusText.text = UiText.Pick("Equipped", "Đang dùng"); statusText.color = EquippedColor; }
            else if (owned) { statusText.text = UiText.Pick("Owned", "Đã có"); statusText.color = OwnedColor; }
            else
            {
                statusText.text = CueCatalog.UnlockShort(cue);
                bool coins = cue.Unlock == CueCatalog.Unlock.Coins;
                statusText.color = coins ? PriceColor : LockedColor;
                icon = coins ? coinIcon : lockIcon;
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
        if (panel != null) panel.Select(cueId);
    }
}
