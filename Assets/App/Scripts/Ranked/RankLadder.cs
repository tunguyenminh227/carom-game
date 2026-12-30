using UnityEngine;

/// <summary>
/// Bậc rank tính từ điểm hạng: Bronze III tới Diamond I mỗi bậc 100 điểm, từ 2080 là Master.
/// Mốc là số tạm theo prototype (task 66). Elo chốt ở task 23 và 59 thì chỉ sửa <see cref="FirstRating"/>
/// và <see cref="Step"/>.
/// </summary>
public static class RankLadder
{
    const int FirstRating = 580, Step = 100;

    static readonly string[] TiersEn = { "Bronze", "Silver", "Gold", "Platinum", "Diamond" };
    static readonly string[] TiersVi = { "Đồng", "Bạc", "Vàng", "Bạch Kim", "Kim Cương" };
    static readonly string[] Divisions = { "III", "II", "I" };

    /// <summary>Số bậc: 5 hạng × 3 và Master.</summary>
    public const int Count = 16;
    public const int Master = Count - 1;

    /// <summary>Bậc của mức điểm này, 0 là Bronze III, <see cref="Master"/> là cao nhất.</summary>
    public static int For(int rating) => Mathf.Clamp(Mathf.FloorToInt((rating - FirstRating) / (float)Step), 0, Master);

    /// <summary>Điểm thấp nhất của bậc.</summary>
    public static int Start(int rank) => FirstRating + rank * Step;

    /// <summary>Bậc theo tên tiếng Anh như <see cref="CueCatalog"/> ghi, ví dụ "Gold II". Không có thì -1.</summary>
    public static int Find(string nameEn)
    {
        for (int i = 0; i < Count; i++) if (Key(i).Replace('_', ' ') == nameEn) return i;
        return -1;
    }

    /// <summary>Tên trong file ảnh ở Art/UI/Ranks, ví dụ "Gold_II".</summary>
    public static string Key(int rank) => rank >= Master ? "Master" : TiersEn[rank / 3] + "_" + Divisions[rank % 3];

    /// <summary>Tên hạng trong file ảnh thanh treo cờ, ví dụ "Gold".</summary>
    public static string TierKey(int rank) => rank >= Master ? "Master" : TiersEn[rank / 3];

    public static string Name(int rank) => rank >= Master
        ? UiText.Pick("Master", "Cao Thủ")
        : UiText.Pick(TiersEn[rank / 3], TiersVi[rank / 3]) + " " + Divisions[rank % 3];

    /// <summary>Số điểm đã có trong bậc hiện tại, 0..100. Master luôn là 100.</summary>
    public static int Progress(int rating)
    {
        int rank = For(rating);
        return rank >= Master ? Step : Mathf.Clamp(rating - Start(rank), 0, Step);
    }

    /// <summary>1268 thành "1 268".</summary>
    public static string Format(int value) => value >= 1000 ? value / 1000 + " " + (value % 1000).ToString("000") : value.ToString();
}
