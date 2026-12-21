using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn Cây cơ (task 61), theo prototype màn 8 (docs/menu-ui/prototype/anh/CueEn.webp): tấm đỏ xem
/// trước cây đang chọn (tên, độ hiếm, mô tả, model 3D cây tự xoay, nút Dùng), lưới 6 thẻ. Mở từ nút "Cây cơ" ở
/// Menu chính, đóng về đó; [Back] của Android cũng về Menu chính.
///
/// Chưa có coin và rank: cây chưa mở thì nút ghi cách mở và không bấm được, không có nút mua.
/// </summary>
public class CueSelectPanel : MonoBehaviour
{
    static readonly Color GoldButtonText = new Color32(0x2A, 0x14, 0x08, 0xFF);
    static readonly Color DimButtonText = new Color32(0x9B, 0x96, 0x8C, 0xFF);

    [SerializeField] GameObject panel;
    [SerializeField] CueCardButton[] cards;
    [Tooltip("Ẩn khi panel mở (nút Menu chính)")]
    [SerializeField] GameObject[] hideWhileOpen;

    [Header("Tấm xem trước")]
    [SerializeField] TextMeshProUGUI nameText;
    [SerializeField] TextMeshProUGUI descriptionText;
    [SerializeField] Image rarityPill;
    [SerializeField] TextMeshProUGUI rarityText;
    [Tooltip("Model 3D cây đang chọn, tự xoay chậm. Không có thì dùng ảnh chụp ở previewImage")]
    [SerializeField] CuePreview3D preview3D;
    [SerializeField] Image previewImage;

    [Header("Nút Dùng")]
    [SerializeField] Button equipButton;
    [SerializeField] Image equipPlate;
    [SerializeField] TextMeshProUGUI equipText;
    [Tooltip("✓ khi đang dùng, ổ khoá khi chưa mở")]
    [SerializeField] Image equipIcon;
    [SerializeField] Sprite goldPlate;
    [SerializeField] Sprite dimPlate;
    [SerializeField] Sprite checkIcon;
    [SerializeField] Sprite lockIcon;

    string selectedId;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    void OnEnable()
    {
        UiText.Changed += Refresh;
        CueCatalog.Changed += Refresh;
    }

    void OnDisable()
    {
        UiText.Changed -= Refresh;
        CueCatalog.Changed -= Refresh;
    }

    void Update()
    {
        // Nút quay lại của Android (Esc trong Editor).
        if (IsOpen && UnityEngine.InputSystem.Keyboard.current != null
            && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    public void Open()
    {
        if (panel == null) return;
        selectedId = CueCatalog.Equipped.Id;
        panel.SetActive(true);
        SetHidden(true);
        Refresh();
    }

    /// <summary>Gắn vào OnClick() nút "Quay lại".</summary>
    public void Close()
    {
        if (panel != null) panel.SetActive(false);
        SetHidden(false);
    }

    void SetHidden(bool hidden)
    {
        if (hideWhileOpen == null) return;
        foreach (GameObject go in hideWhileOpen) if (go != null) go.SetActive(!hidden);
    }

    /// <summary>Xem trước cây <paramref name="cueId"/> (bấm thẻ).</summary>
    public void Select(string cueId)
    {
        if (CueCatalog.Find(cueId) == null) return;
        selectedId = cueId;
        Refresh();
    }

    /// <summary>Gắn vào OnClick() nút Dùng: dùng cây đang xem nếu đã mở.</summary>
    public void OnEquipClicked()
    {
        CueCatalog.Equip(CueCatalog.Find(selectedId));
    }

    void Refresh()
    {
        if (!IsOpen) return;
        CueCatalog.Cue cue = CueCatalog.Find(selectedId) ?? CueCatalog.Equipped;
        selectedId = cue.Id;

        if (cards != null) foreach (CueCardButton card in cards) if (card != null) card.Refresh(card.CueId == selectedId);

        if (nameText != null) nameText.text = cue.Name;
        if (descriptionText != null) descriptionText.text = cue.Description;
        if (rarityText != null) rarityText.text = CueCatalog.RarityLabel(cue.Rarity);
        ApplyRarityColors(cue.Rarity);
        if (preview3D != null) preview3D.Show(cue);
        else if (previewImage != null)
        {
            Sprite preview = CueCatalog.LoadPreview(cue);
            if (preview != null) previewImage.sprite = preview;
        }

        bool equipped = cue == CueCatalog.Equipped;
        bool owned = CueCatalog.IsOwned(cue);
        bool canEquip = owned && !equipped;
        string label = equipped ? UiText.Pick("Equipped", "Đang dùng")
            : owned ? UiText.Pick("Equip", "Dùng")
            : CueCatalog.UnlockLong(cue);
        Sprite icon = equipped ? checkIcon : owned ? null : lockIcon;

        if (equipButton != null) equipButton.interactable = canEquip;
        if (equipPlate != null) equipPlate.sprite = canEquip ? goldPlate : dimPlate;
        if (equipText != null)
        {
            equipText.text = label;
            equipText.color = canEquip ? GoldButtonText : DimButtonText;
        }
        if (equipIcon != null)
        {
            equipIcon.gameObject.SetActive(icon != null);
            equipIcon.sprite = icon;
            equipIcon.color = DimButtonText;
            PlaceEquipIcon(icon != null);
        }
    }

    /// <summary>Icon và chữ nằm giữa nút như một cụm.</summary>
    void PlaceEquipIcon(bool withIcon)
    {
        if (equipText == null) return;
        RectTransform textRect = equipText.rectTransform;
        if (!withIcon)
        {
            textRect.anchoredPosition = new Vector2(0f, textRect.anchoredPosition.y);
            return;
        }
        equipText.ForceMeshUpdate();
        RectTransform iconRect = equipIcon.rectTransform;
        const float gap = 12f;
        float iconWidth = iconRect.sizeDelta.x;
        float total = iconWidth + gap + equipText.preferredWidth;
        iconRect.anchoredPosition = new Vector2(-total / 2f + iconWidth / 2f, iconRect.anchoredPosition.y);
        textRect.anchoredPosition = new Vector2((iconWidth + gap) / 2f, textRect.anchoredPosition.y);
    }

    // Màu viên độ hiếm theo prototype: nền, chữ, viền.
    void ApplyRarityColors(CueCatalog.Rarity rarity)
    {
        Color background, text;
        switch (rarity)
        {
            case CueCatalog.Rarity.Rare: background = new Color32(0x23, 0x41, 0x5F, 0xFF); text = new Color32(0xCF, 0xE3, 0xFF, 0xFF); break;
            case CueCatalog.Rarity.Epic: background = new Color32(0x4A, 0x24, 0x62, 0xFF); text = new Color32(0xEC, 0xD2, 0xFF, 0xFF); break;
            case CueCatalog.Rarity.Legend: background = new Color32(0xE0, 0xB8, 0x6E, 0xFF); text = new Color32(0x2A, 0x14, 0x08, 0xFF); break;
            default: background = new Color(0f, 0f, 0f, 0.35f); text = new Color32(0xE2, 0xC4, 0x8A, 0xFF); break;
        }
        if (rarityPill != null) rarityPill.color = background;
        if (rarityText != null) rarityText.color = text;
    }
}
