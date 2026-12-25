using System;
using UnityEngine;

/// <summary>
/// Màn mở cơ (task 65): cách nhận cơ nào cũng gọi <see cref="Show"/> sau khi cây ĐÃ được mở khoá và lưu. Màn này chỉ
/// diễn lại, không cấp gì, nên tắt app giữa chừng cây vẫn còn.
///
/// Vòng quay thì nối sẵn ở đây qua <see cref="PrizeWheelStore.PrizeWon"/>: cây mới thì mở màn, trúng trùng hoặc ô
/// Mảnh cơ thì thôi, màn hình của máy đã báo.
/// </summary>
public static class CueReveal
{
    const string PrefabPath = "CueReveal/CueReveal";
    /// <summary>Chờ người chơi đọc kết quả trên máy rồi mới mở màn.</summary>
    const float WheelDelay = 0.7f;

    static CueRevealScreen screen;

    /// <summary>Đang hiện. Màn phía dưới không nhận nút Quay lại của Android lúc này.</summary>
    public static bool IsOpen => screen != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Connect()
    {
        screen = null;
        PrizeWheelStore.PrizeWon -= OnPrizeWon; // PrizeWheelStore xoá sự kiện sớm hơn, ở SubsystemRegistration
        PrizeWheelStore.PrizeWon += OnPrizeWon;
    }

    static void OnPrizeWon(PrizeWheelStore.Prize prize)
    {
        if (prize.IsNew && !prize.IsShardSector) Show(prize.Cue, prize.Pattern, WheelDelay);
    }

    /// <summary>Diễn cảnh mở hộp lấy cây <paramref name="cue"/>. Đang hiện thì bỏ qua.</summary>
    /// <param name="pattern">Mã pattern của cây Legend, 0 là vân gốc.</param>
    /// <param name="delay">Số giây chờ trước khi màn tối đi; trong lúc chờ đã chặn chạm.</param>
    /// <param name="closed">Gọi khi màn đóng xong.</param>
    public static void Show(CueCatalog.Cue cue, int pattern = 0, float delay = 0f, Action closed = null)
    {
        if (cue == null || IsOpen) return;
        var prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("Thiếu Resources/" + PrefabPath + ". Chạy Carom/Cây cơ/Dựng màn mở cơ.");
            return;
        }
        screen = UnityEngine.Object.Instantiate(prefab).GetComponent<CueRevealScreen>();
        screen.name = "CueReveal";
        screen.Play(cue, pattern, delay, closed);
    }
}
