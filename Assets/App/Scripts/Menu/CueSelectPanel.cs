using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn Cây cơ (task 61), theo prototype màn 8 (docs/menu-ui/prototype/anh/CueEn.webp): tấm đỏ xem
/// trước cây đang chọn (tên, độ hiếm, mô tả, model 3D cây tự xoay, nút Dùng), hàng thẻ cuộn ngang. Mở từ nút "Cây cơ" ở
/// Menu chính, đóng về đó; [Back] của Android cũng về Menu chính.
///
/// Cây chưa mở mà đủ mảnh cơ (task 64) thì nút lớn đổi được, bấm hai lần để tránh đổi nhầm. Thiếu mảnh, hoặc cây
/// thưởng rank, thì nút ghi cách mở và không bấm được. Số mảnh đang có nằm ở góc trên bên phải.
///
/// Cây Legend có mã pattern (task 65): mỗi cây một thẻ, thẻ thêm được nhân bản lúc chạy từ thẻ có sẵn trong scene. Có từ hai
/// cây cùng loại thì hiện thêm nút Phân tách dưới nút Dùng, cũng bấm hai lần.
/// </summary>
public class CueSelectPanel : MonoBehaviour
{
    static readonly Color OnGold = new Color32(0x2B, 0x18, 0x0A, 0xFF);
    static readonly Color OnWood = new Color32(0xF5, 0xEF, 0xE4, 0xFF);
    /// <summary>Chữ trên huy hiệu đỏ rượu #5E212B, tương phản 8,9:1.</summary>
    static readonly Color OnBadge = new Color32(0xE8, 0xE0, 0xD0, 0xFF);

    [SerializeField] GameObject panel;
    [SerializeField] CueCardButton[] cards;
    [Tooltip("Hàng thẻ cuộn ngang")]
    [SerializeField] ScrollRect cardScroll;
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
    [SerializeField] Sprite woodPlate;
    [Tooltip("Huy hiệu phẳng khi không bấm được: đang dùng, chưa mở")]
    [SerializeField] Sprite badgePlate;
    [SerializeField] Sprite checkIcon;
    [SerializeField] Sprite lockIcon;

    string selectedId;
    int selectedPattern;
    /// <summary>Đã bấm Đổi một lần cho cây đang xem, lần bấm sau mới đổi thật.</summary>
    bool confirmingTrade;
    /// <summary>Đã bấm Phân tách một lần cho cây đang xem.</summary>
    bool confirmingDismantle;

    readonly List<CueCardButton> shownCards = new List<CueCardButton>();
    readonly List<CueCardButton> extraCards = new List<CueCardButton>();
    Coroutine loadingImages;
    Button dismantleButton;
    Image dismantlePlate;
    TextMeshProUGUI dismantleText;
    float previewRight;
    /// <summary>Mép trái nút Phân tách lúc nghỉ; đọc thẳng từ nút thì dính phần lún khi đang ấn.</summary>
    float dismantleLeft;
    TextMeshProUGUI shardText;

    public bool IsOpen => panel != null && panel.activeSelf;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
        CreateDismantleButton();
        CreateShardCounter();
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
        loadingImages = null; // tắt object thì coroutine cũng dừng
    }

    void Update()
    {
        // Nút quay lại của Android (Esc trong Editor).
        if (IsOpen && !CueReveal.IsOpen && UnityEngine.InputSystem.Keyboard.current != null
            && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    public void Open()
    {
        if (panel == null) return;
        selectedId = CueCatalog.Equipped.Id;
        selectedPattern = CueCatalog.EquippedPattern;
        confirmingTrade = confirmingDismantle = false;
        panel.SetActive(true);
        SetHidden(true);
        Refresh();
        ScrollToSelected();
    }

    /// <summary>Cuộn hàng thẻ để thẻ đang chọn nằm giữa khung (không vượt hai đầu hàng).</summary>
    void ScrollToSelected()
    {
        if (cardScroll == null || cards == null) return;
        Canvas.ForceUpdateCanvases();
        RectTransform content = cardScroll.content;
        float viewWidth = ((RectTransform)cardScroll.transform).rect.width;
        float room = content.rect.width - viewWidth;
        cardScroll.StopMovement();
        foreach (CueCardButton card in shownCards)
        {
            if (!IsSelected(card)) continue;
            var rect = (RectTransform)card.transform;
            float center = rect.anchoredPosition.x + rect.rect.width / 2f;
            float x = room > 0f ? Mathf.Clamp(center - viewWidth / 2f, 0f, room) : room / 2f;
            content.anchoredPosition = new Vector2(-x, content.anchoredPosition.y);
        }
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

    bool IsSelected(CueCardButton card) => card.CueId == selectedId && card.Pattern == selectedPattern;

    /// <summary>Mỗi cây một thẻ: cây chưa có và cây thường dùng thẻ có sẵn, cây Legend thứ hai trở đi dùng thẻ nhân bản, đứng
    /// ngay sau cây cùng loại.</summary>
    void LayoutCards()
    {
        shownCards.Clear();
        if (cards == null || cards.Length == 0) return;
        int extra = 0;
        foreach (CueCardButton card in cards)
        {
            if (card == null || CueCatalog.Find(card.CueId) == null) continue;
            List<int> patterns = CueCatalog.Patterns(CueCatalog.Find(card.CueId));
            card.Bind(card.CueId, patterns[0]);
            shownCards.Add(card);
            for (int i = 1; i < patterns.Count; i++, extra++)
            {
                if (extra == extraCards.Count) extraCards.Add(Instantiate(card, card.transform.parent));
                extraCards[extra].Bind(card.CueId, patterns[i]);
                extraCards[extra].name = card.name + "_" + patterns[i];
                extraCards[extra].gameObject.SetActive(true);
                shownCards.Add(extraCards[extra]);
            }
        }
        for (int i = extra; i < extraCards.Count; i++) extraCards[i].gameObject.SetActive(false);

        // Khoảng cách theo bề rộng thẻ và khe của CueSelectBuilder.
        const float gap = 24f;
        float x = 0f;
        foreach (CueCardButton card in shownCards)
        {
            var rect = (RectTransform)card.transform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
            x += rect.sizeDelta.x + gap;
        }
        if (cardScroll != null) cardScroll.content.sizeDelta = new Vector2(x - gap, cardScroll.content.sizeDelta.y);
    }

    /// <summary>Chụp ảnh các thẻ có pattern, mỗi khung hình một thẻ để màn không khựng lúc mở.</summary>
    IEnumerator LoadImages()
    {
        CueCardButton card;
        while ((card = shownCards.Find(c => c.NeedsImage)) != null)
        {
            yield return null;
            card.LoadImage();
        }
        loadingImages = null;
    }

    /// <summary>Nút Phân tách nhân bản từ nút Dùng, nằm ngay dưới. Tạo lúc chạy để không phải sửa scene Menu.</summary>
    void CreateDismantleButton()
    {
        if (equipButton == null || dismantleButton != null) return;
        dismantleButton = Instantiate(equipButton, equipButton.transform.parent);
        dismantleButton.name = "DismantleButton";
        dismantleButton.onClick = new Button.ButtonClickedEvent();
        dismantleButton.onClick.AddListener(OnDismantleClicked);
        dismantlePlate = dismantleButton.GetComponent<Image>();
        dismantleText = dismantleButton.GetComponentInChildren<TextMeshProUGUI>(true);
        dismantleText.enableAutoSizing = true;
        dismantleText.fontSizeMin = 22f;
        dismantleText.fontSizeMax = 34f;
        dismantleText.rectTransform.offsetMin = new Vector2(30f, 0f);
        dismantleText.rectTransform.offsetMax = new Vector2(-30f, 0f);
        Transform icon = dismantleButton.transform.Find("Icon");
        if (icon != null) icon.gameObject.SetActive(false);
        var rect = (RectTransform)dismantleButton.transform;
        rect.anchoredPosition += new Vector2(0f, -rect.sizeDelta.y - 14f);
        dismantleLeft = rect.anchoredPosition.x - rect.sizeDelta.x;
        if (preview3D != null) previewRight = ((RectTransform)preview3D.transform).offsetMax.x;
        dismantleButton.gameObject.SetActive(false);
    }

    /// <summary>Viên số mảnh cơ ở góc trên bên phải, thẳng hàng nút Quay lại. Là prefab tạo lúc chạy để không phải sửa scene Menu.</summary>
    void CreateShardCounter()
    {
        SafeArea safeArea = panel != null ? panel.GetComponentInChildren<SafeArea>(true) : null;
        var prefab = Resources.Load<GameObject>("Cues/ShardCounter");
        if (safeArea == null || prefab == null) return;
        shardText = Instantiate(prefab, safeArea.transform, false).GetComponentInChildren<TextMeshProUGUI>(true);
    }

    void OnDismantleClicked()
    {
        CueCatalog.Cue cue = CueCatalog.Find(selectedId);
        if (!PrizeWheelStore.HasSpare(cue, selectedPattern) || CueCatalog.IsEquipped(cue, selectedPattern)) return;
        bool confirmed = confirmingDismantle;
        confirmingDismantle = !confirmed;
        confirmingTrade = false;
        if (confirmed) PrizeWheelStore.TryDismantle(cue, selectedPattern); // báo CueCatalog.Changed nên màn này tự vẽ lại
        else Refresh();
    }

    void RefreshDismantle(CueCatalog.Cue cue)
    {
        if (dismantleButton == null) return;
        bool shown = PrizeWheelStore.HasSpare(cue, selectedPattern);
        bool canPress = shown && !CueCatalog.IsEquipped(cue, selectedPattern);
        dismantleButton.gameObject.SetActive(shown);
        dismantleButton.interactable = canPress;
        SetPlate(dismantlePlate, dismantleText, !canPress ? badgePlate : confirmingDismantle ? goldPlate : woodPlate);
        dismantleText.text = !canPress ? UiText.Pick("Equipped, can't break down", "Đang dùng, chưa tách được")
            : confirmingDismantle ? UiText.Pick("Tap to Confirm", "Bấm để xác nhận")
            : UiText.Pick("Break Down +", "Phân tách +") + PrizeWheelStore.DismantleShards(cue) + UiText.Pick(" shards", " mảnh");
        // Nhường chỗ bên phải cho nút.
        if (preview3D == null) return;
        var previewRect = (RectTransform)preview3D.transform;
        previewRect.offsetMax = new Vector2(shown ? dismantleLeft - 30f : previewRight, previewRect.offsetMax.y);
    }

    /// <summary>Xem trước cây <paramref name="cueId"/> có mã <paramref name="pattern"/> (bấm thẻ).</summary>
    public void Select(string cueId, int pattern = 0)
    {
        if (CueCatalog.Find(cueId) == null) return;
        selectedId = cueId;
        selectedPattern = pattern;
        confirmingTrade = confirmingDismantle = false;
        Refresh();
    }

    /// <summary>Gắn vào OnClick() nút Dùng: dùng cây đang xem nếu đã mở, chưa mở thì đổi bằng mảnh cơ.</summary>
    public void OnEquipClicked()
    {
        CueCatalog.Cue cue = CueCatalog.Find(selectedId);
        if (CueCatalog.IsOwned(cue))
        {
            confirmingDismantle = false;
            CueCatalog.Equip(cue, selectedPattern);
            return;
        }
        if (!PrizeWheelStore.CanAfford(cue)) return;
        bool confirmed = confirmingTrade;
        confirmingTrade = !confirmed;
        if (confirmed)
        {
            // TryTrade tự báo CueCatalog.Changed nên màn này vẽ lại; rồi mở hộp như khi trúng ở vòng quay (task 65).
            if (PrizeWheelStore.TryTrade(cue, out int pattern)) CueReveal.Show(cue, pattern);
        }
        else Refresh();
    }

    void Refresh()
    {
        if (!IsOpen) return;
        CueCatalog.Cue cue = CueCatalog.Find(selectedId) ?? CueCatalog.Equipped;
        selectedId = cue.Id;

        // Cây đang xem vừa phân tách, hoặc vừa đổi được và có mã mới: chuyển sang cây cùng loại còn lại.
        List<int> patterns = CueCatalog.Patterns(cue);
        if (!patterns.Contains(selectedPattern))
        {
            selectedPattern = patterns[0];
            confirmingDismantle = false;
        }

        LayoutCards();
        foreach (CueCardButton card in shownCards) card.Refresh(IsSelected(card));
        if (loadingImages == null && shownCards.Exists(c => c.NeedsImage)) loadingImages = StartCoroutine(LoadImages());

        if (nameText != null) nameText.text = cue.Name;
        if (descriptionText != null) descriptionText.text = cue.Description;
        if (shardText != null) shardText.text = CueCatalog.FormatNumber(PrizeWheelStore.Shards);
        if (rarityText != null) rarityText.text = CueCatalog.RarityLabel(cue.Rarity) + (selectedPattern != 0 ? " · " + CuePattern.Label(selectedPattern) : "");
        ApplyRarityColors(cue.Rarity);
        if (preview3D != null) preview3D.Show(cue, selectedPattern);
        else if (previewImage != null)
        {
            Sprite preview = CueCatalog.LoadPreview(cue);
            if (preview != null) previewImage.sprite = preview;
        }

        RefreshDismantle(cue);

        bool equipped = CueCatalog.IsEquipped(cue, selectedPattern);
        bool owned = CueCatalog.IsOwned(cue);
        bool canTrade = PrizeWheelStore.CanAfford(cue);
        bool canPress = (owned && !equipped) || canTrade;
        string label = equipped ? UiText.Pick("Equipped", "Đang dùng")
            : owned ? UiText.Pick("Equip", "Dùng")
            : canTrade && confirmingTrade ? UiText.Pick("Tap to Confirm", "Bấm để xác nhận")
            : canTrade ? UiText.Pick("Trade ", "Đổi ") + CueCatalog.UnlockShort(cue)
            : CueCatalog.UnlockLong(cue);
        Sprite icon = equipped ? checkIcon : owned || canTrade ? null : lockIcon;

        if (equipButton != null) equipButton.interactable = canPress;
        if (equipText != null)
        {
            equipText.text = label;
            if (equipPlate != null) SetPlate(equipPlate, equipText, canPress ? goldPlate : badgePlate);
        }
        if (equipIcon != null)
        {
            equipIcon.gameObject.SetActive(icon != null);
            equipIcon.sprite = icon;
            equipIcon.color = OnBadge;
            PlaceEquipIcon(icon != null);
        }
    }

    /// <summary>Nút nổi (vàng, gỗ) có bóng đổ, huy hiệu thì phẳng. Chữ theo màu nền.</summary>
    void SetPlate(Image plate, TextMeshProUGUI label, Sprite sprite)
    {
        plate.sprite = sprite;
        label.color = sprite == goldPlate ? OnGold : sprite == woodPlate ? OnWood : OnBadge;
        if (plate.TryGetComponent(out Shadow shadow)) shadow.enabled = sprite != badgePlate;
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
        if (rarityPill != null) rarityPill.gameObject.SetActive(rarity != CueCatalog.Rarity.Undecided);
        Color background, text;
        switch (rarity)
        {
            case CueCatalog.Rarity.Rare: background = new Color32(0x23, 0x41, 0x5F, 0xFF); text = new Color32(0xCF, 0xE3, 0xFF, 0xFF); break;
            case CueCatalog.Rarity.Epic: background = new Color32(0x4A, 0x24, 0x62, 0xFF); text = new Color32(0xEC, 0xD2, 0xFF, 0xFF); break;
            case CueCatalog.Rarity.Mythic: background = new Color32(0xC2, 0x55, 0x14, 0xFF); text = new Color32(0xFF, 0xF3, 0xE0, 0xFF); break;
            case CueCatalog.Rarity.Legend: background = new Color32(0xE0, 0xB8, 0x6E, 0xFF); text = new Color32(0x2A, 0x14, 0x08, 0xFF); break;
            default: background = new Color(0f, 0f, 0f, 0.35f); text = new Color32(0xE2, 0xC4, 0x8A, 0xFF); break;
        }
        if (rarityPill != null) rarityPill.color = background;
        if (rarityText != null) rarityText.color = text;
    }
}
