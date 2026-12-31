using System;
using System.Collections;
using System.Collections.Generic;
using Carom.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Vòng quay thưởng ở Menu (task 63): nút bánh xe ở góc Menu, camera lướt từ góc menu tới máy và về, chạm nút
/// trên máy để quay, bảng tỉ lệ. Không có màn 2D riêng: nền vẫn là phòng 3D, UI chỉ có nút Quay lại và
/// Bảng tỉ lệ. [Back] của Android đóng bảng tỉ lệ rồi mới về Menu.
/// </summary>
public class PrizeWheelPanel : MonoBehaviour
{
    [SerializeField] PrizeWheelMachine machine;
    [SerializeField] Camera menuCamera;
    [Tooltip("UI khi đứng trước máy")]
    [SerializeField] GameObject panel;
    [Tooltip("Ẩn khi rời góc menu (nút Menu chính)")]
    [SerializeField] GameObject[] hideWhileOpen;

    [Tooltip("Nút quay ở mép dưới")]
    [SerializeField] UnityEngine.UI.Button spinButton;
    [SerializeField] TextMeshProUGUI spinLabel;

    [Header("Bảng tỉ lệ")]
    [SerializeField] GameObject oddsPanel;
    [SerializeField] TextMeshProUGUI[] oddsNames;
    [SerializeField] TextMeshProUGUI[] oddsCounts;
    [SerializeField] TextMeshProUGUI[] oddsPercents;

    [Header("Camera ở trước máy")]
    [Tooltip("Tính theo máy (mét, -Z là phía trước máy) nên dời máy thì camera vẫn vào chính giữa")]
    [SerializeField] Vector3 viewFrom = new Vector3(0f, 1.62f, -1.9f);
    [SerializeField] Vector3 viewTarget = new Vector3(0f, 1.5f, -0.3f);
    [SerializeField] float viewFov = 50f;
    [Tooltip("Hai điểm uốn của đường lướt, tính từ điểm đầu và điểm cuối")]
    [SerializeField] Vector3 leaveBend = new Vector3(1.5f, 0.3f, -0.1f);
    [SerializeField] Vector3 arriveBend = new Vector3(-1.4f, 0.05f, 0f);
    [SerializeField] float glideSeconds = 1.6f;

    enum Place { Menu, Moving, Machine }

    Place place = Place.Menu;
    Vector3 homePosition;
    Quaternion homeRotation;
    float homeFov;
    bool showResult;
    float nextRefresh;
    readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    public bool IsAtMachine => place == Place.Machine;

    void Awake()
    {
        if (menuCamera == null) menuCamera = Camera.main;
        homePosition = menuCamera.transform.position;
        homeRotation = menuCamera.transform.rotation;
        homeFov = menuCamera.fieldOfView;
        if (panel != null) panel.SetActive(false);
        if (oddsPanel != null) oddsPanel.SetActive(false);
    }

    void OnEnable()
    {
        UiText.Changed += Refresh;
        Refresh();
    }

    void OnDisable() => UiText.Changed -= Refresh;

    void Update()
    {
        if (Time.unscaledTime >= nextRefresh) Refresh(); // đồng hồ đếm lùi
        if (place == Place.Moving || CueReveal.IsOpen) return;
        if (place == Place.Menu)
        {
            // Bấm thẳng vào máy trong phòng cũng tới máy, trừ khi đang mở màn khác của Menu.
            if (MenuVisible() && PressedInScene(out Ray menuRay) && machine.HitsBody(menuRay)) Open();
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (oddsPanel != null && oddsPanel.activeSelf) CloseOdds();
            else Close();
            return;
        }

        if (PressedInScene(out Ray ray) && machine.HitsButton(ray)) PressMachineButton();
    }

    bool MenuVisible()
    {
        foreach (GameObject go in hideWhileOpen) if (go == null || !go.activeInHierarchy) return false;
        return true;
    }

    /// <summary>Vừa chạm vào phòng 3D, không phải vào UI.</summary>
    bool PressedInScene(out Ray ray)
    {
        ray = default;
        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame || machine == null) return false;
        Vector2 position = pointer.position.ReadValue();
        if (OverUi(position)) return false;
        ray = menuCamera.ScreenPointToRay(position);
        return true;
    }

    /// <summary>Tự dò thay cho IsPointerOverGameObject: với ngón tay, hàm đó trả lời theo khung hình trước.</summary>
    bool OverUi(Vector2 position)
    {
        if (EventSystem.current == null) return false;
        uiHits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, uiHits);
        return uiHits.Count > 0;
    }

    /// <summary>Gắn vào OnClick() nút bánh xe ở Menu.</summary>
    public void Open()
    {
        if (place != Place.Menu) return;
        SetHidden(true);
        // Lần trước tắt app lúc đĩa đang quay: cho xem luôn kết quả đã lưu.
        if (PrizeWheelStore.HasUnseenResult)
        {
            showResult = true;
            if (machine != null) machine.ShowSector(PrizeWheelStore.LastSector);
        }
        StartCoroutine(Glide(true));
    }

    /// <summary>Gắn vào OnClick() nút "Quay lại". Đĩa đang quay thì chờ dừng đã.</summary>
    public void Close()
    {
        if (place != Place.Machine || (machine != null && machine.IsSpinning)) return;
        CloseOdds();
        if (panel != null) panel.SetActive(false);
        StartCoroutine(Glide(false));
    }

    public void OpenOdds()
    {
        if (oddsPanel != null) oddsPanel.SetActive(true);
        Refresh(); // điền số ngay, không chờ nhịp cập nhật kế tiếp
    }

    public void CloseOdds()
    {
        if (oddsPanel != null) oddsPanel.SetActive(false);
        Refresh(); // nút quay hiện lại ngay
    }

    /// <summary>Bấm nút trên máy: còn lượt thì bốc thưởng, lưu, rồi quay; hết lượt thì nút chỉ lún xuống.</summary>
    public void PressMachineButton()
    {
        if (place != Place.Machine || machine == null || machine.IsSpinning) return;
        if (!PrizeWheelStore.TrySpin(out PrizeSpin spin))
        {
            showResult = false; // đang xem kết quả thì chuyển sang giờ có lượt tiếp
            machine.PressButton();
            Refresh();
            return;
        }
        showResult = false;
        CloseOdds();
        machine.Spin(spin.Sector, OnStopped);
        Refresh();
    }

    void OnStopped()
    {
        showResult = true;
        PrizeWheelStore.RevealLast();
        Refresh();
    }

    IEnumerator Glide(bool toMachine)
    {
        place = Place.Moving;
        for (float t = 0f; t < glideSeconds; t += Time.unscaledDeltaTime)
        {
            float s = t / glideSeconds;
            s = s * s * s * (s * (s * 6f - 15f) + 10f); // êm ở hai đầu
            Pose(toMachine ? s : 1f - s);
            yield return null;
        }
        Pose(toMachine ? 1f : 0f);

        if (toMachine)
        {
            place = Place.Machine;
            if (panel != null) panel.SetActive(true);
            PrizeWheelStore.RevealLast();
        }
        else
        {
            place = Place.Menu;
            showResult = false;
            SetHidden(false);
        }
        Refresh();
    }

    void Pose(float s)
    {
        Transform cam = menuCamera.transform;
        Vector3 end = machine.transform.TransformPoint(viewFrom);
        Quaternion machineRotation = Quaternion.LookRotation(machine.transform.TransformPoint(viewTarget) - end);
        cam.SetPositionAndRotation(PathPoint(s, end), Quaternion.Slerp(homeRotation, machineRotation, s));
        menuCamera.fieldOfView = Mathf.Lerp(homeFov, viewFov, s);
        // Nửa sau quãng lướt mới tối dần hai bên, lúc máy đã gần giữa hình.
        machine.SetFocus(Mathf.InverseLerp(0.6f, 1f, s));
    }

    /// <summary>Điểm trên đường lướt, 0 ở góc menu, 1 ở trước máy.</summary>
    Vector3 PathPoint(float s, Vector3 end)
    {
        float u = 1f - s;
        return u * u * u * homePosition + 3f * u * u * s * (homePosition + leaveBend)
            + 3f * u * s * s * (end + arriveBend) + s * s * s * end;
    }

    /// <summary>Đặt nút quay đè đúng lên nút đỏ của máy ở mọi tỉ lệ màn hình, không thấp hơn mép dưới vùng an toàn.</summary>
    void CoverMachineButton()
    {
        var rect = (RectTransform)spinButton.transform;
        var area = (RectTransform)rect.parent;
        Vector2 screen = menuCamera.WorldToScreenPoint(machine.ButtonPosition);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, null, out Vector2 local)) return;
        float fromBottom = local.y - area.rect.yMin - rect.rect.height / 2f; // nút neo giữa mép dưới, pivot ở đáy
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, Mathf.Max(SpinButtonBottom, fromBottom));
    }

    const float SpinButtonBottom = 20f;

    void SetHidden(bool hidden)
    {
        if (hideWhileOpen == null) return;
        foreach (GameObject go in hideWhileOpen) if (go != null) go.SetActive(!hidden);
    }

    void Refresh()
    {
        nextRefresh = Time.unscaledTime + 0.25f;
        bool hasTurn = PrizeWheelStore.TurnsLeft > 0;
        string wait = hasTurn ? "" : WaitText(PrizeWheelStore.UntilNextTurn);

        if (machine != null)
        {
            machine.SetLocked(!hasTurn);
            PrizeWheelStore.Prize? prize = PrizeWheelStore.LastPrize;
            if (machine.IsSpinning) machine.SetScreen(UiText.Pick("GOOD LUCK", "CHÚC MAY MẮN"), UiText.Pick("Spinning", "Đang quay"));
            else if (showResult && prize != null) ShowPrize(prize.Value);
            else if (hasTurn) machine.SetScreen(UiText.Pick("1 SPIN", "1 LƯỢT"), UiText.Pick("Press to spin", "Bấm nút để quay"));
            else machine.SetScreen(UiText.Pick("0 SPINS", "0 LƯỢT"), UiText.Pick("Next spin in ", "Có lượt mới sau ") + wait);
        }

        bool oddsOpen = oddsPanel != null && oddsPanel.activeSelf;
        if (spinButton != null)
        {
            spinButton.gameObject.SetActive(!oddsOpen); // bảng tỉ lệ che gần hết nút
            if (place == Place.Machine) CoverMachineButton();
            spinButton.interactable = hasTurn && machine != null && !machine.IsSpinning;
            Set(spinLabel, hasTurn ? UiText.Pick("Free Spin", "Quay miễn phí") : UiText.Pick("Spin", "Quay"));
        }

        if (!oddsOpen) return;
        for (int i = 0; i < PrizeWheelRules.TierCount; i++)
        {
            var tier = (PrizeTier)i;
            int count = PrizeWheelStore.PrizeCount(tier);
            bool shardsOnly = PrizeWheelStore.IsShardSector(tier);
            if (i < oddsNames.Length) Set(oddsNames[i], shardsOnly ? UiText.Pick("CUE SHARDS", "MẢNH CƠ") : CueCatalog.RarityLabel(PrizeWheelStore.RarityOf(tier)));
            if (i < oddsCounts.Length) Set(oddsCounts[i], shardsOnly ? "+" + PrizeWheelRules.DuplicateShards(tier)
                : count + UiText.Pick(count == 1 ? " cue" : " cues", " cây"));
            if (i < oddsPercents.Length) Set(oddsPercents[i], PrizeWheelRules.Percent(tier).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%");
        }
    }

    /// <summary>Báo gọn thứ vừa nhận: cây mới, cây đã có kèm mảnh bù, hoặc chỉ mảnh.</summary>
    /// <summary>Máy chỉ ghi bậc: cây nào thì màn mở cơ cho xem.</summary>
    void ShowPrize(PrizeWheelStore.Prize prize)
    {
        if (prize.IsShardSector)
            machine.SetScreen("+" + prize.Shards + UiText.Pick(" SHARDS", " MẢNH CƠ"),
                UiText.Pick("You have ", "Đang có ") + CueCatalog.FormatNumber(PrizeWheelStore.Shards));
        else if (prize.IsNew)
            machine.SetScreen(CueCatalog.RarityLabel(prize.Cue.Rarity), "");
        else
            machine.SetScreen(CueCatalog.RarityLabel(prize.Cue.Rarity), UiText.Pick("Owned · +", "Đã có · +") + prize.Shards + UiText.Pick(" shards", " mảnh cơ"));
    }

    static void Set(TextMeshProUGUI label, string text)
    {
        if (label != null && label.text != text) label.text = text;
    }

    /// <summary>"05:12:40"; quá một ngày (đã chỉnh giờ máy) thì ghi số ngày.</summary>
    static string WaitText(TimeSpan wait)
    {
        if (wait.TotalDays >= 1)
        {
            int days = (int)Math.Ceiling(wait.TotalDays);
            return days + UiText.Pick(" days", " ngày");
        }
        // Làm tròn lên để không hiện 00:00:00 khi chưa có lượt.
        TimeSpan s = TimeSpan.FromSeconds(Math.Ceiling(wait.TotalSeconds));
        return ((int)s.TotalHours).ToString("00") + ":" + s.Minutes.ToString("00") + ":" + s.Seconds.ToString("00");
    }
}
