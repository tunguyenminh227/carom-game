using System;
using UnityEngine;

/// <summary>
/// Sáu cây cơ (task 61), theo prototype màn 8 (docs/menu-ui/prototype/nguon/CueEn.dc.html).
/// Các cây chỉ khác hình, cùng vật lý: không có số nào ở đây đi vào Core hay <c>Shot</c>.
///
/// Prefab và ảnh của cây đọc bằng <see cref="Resources"/> theo id, nên không phải nối tham chiếu
/// trong scene: <c>Resources/Cues/Cue_&lt;Asset&gt;</c> và <c>Resources/Cues/T_UI_Cue_&lt;Asset&gt;</c>,
/// do menu Carom/Cây cơ/Dựng prefab và ảnh (CueSkinBuilder) tạo ra.
///
/// Cây đang dùng và cây đã mở lưu PlayerPrefs. Game chưa có coin và rank (việc 59), nên chỉ
/// <see cref="DefaultId"/> mở sẵn; cây khác mở bằng <see cref="Grant"/> khi có cửa hàng hay rank.
/// </summary>
public static class CueCatalog
{
    public enum Rarity { Common, Rare, Epic, Legend }

    /// <summary>Cách mở một cây. Chưa có coin và rank nên <see cref="Coins"/>, <see cref="Rank"/>
    /// chỉ để hiện chữ, chưa mở được.</summary>
    public enum Unlock { Default, Coins, Rank }

    public sealed class Cue
    {
        public readonly string Id;
        /// <summary>Tên file prefab và ảnh, ví dụ "WalnutClassic".</summary>
        public readonly string Asset;
        public readonly string NameEn, NameVi, DescEn, DescVi;
        public readonly Rarity Rarity;
        public readonly Unlock Unlock;
        /// <summary>Giá coin khi <see cref="Unlock"/> là Coins.</summary>
        public readonly int Price;
        /// <summary>Bậc rank cần đạt khi <see cref="Unlock"/> là Rank, ví dụ "Gold II" / "Vàng II".</summary>
        public readonly string RankEn, RankVi;

        public Cue(string id, string asset, string nameEn, string nameVi, string descEn, string descVi,
            Rarity rarity, Unlock unlock, int price = 0, string rankEn = null, string rankVi = null)
        {
            Id = id; Asset = asset; NameEn = nameEn; NameVi = nameVi; DescEn = descEn; DescVi = descVi;
            Rarity = rarity; Unlock = unlock; Price = price; RankEn = rankEn; RankVi = rankVi;
        }

        public string Name => UiText.Pick(NameEn, NameVi);
        public string Description => UiText.Pick(DescEn, DescVi);
    }

    public const string DefaultId = "walnut-classic";

    // Tên, mô tả, độ hiếm, giá theo prototype. Ivory Crown trong prototype là cây có sẵn (giá 0);
    // trong game thật chưa có nguồn nào cho không, nên tạm để mua bằng coin như các cây RARE khác.
    public static readonly Cue[] All =
    {
        new Cue(DefaultId, "WalnutClassic", "Walnut Classic", "Gỗ óc chó",
            "Dark walnut forearm with ebony points and brass rings.",
            "Thân gỗ óc chó sẫm, mũi nhọn gỗ mun, vòng đồng.",
            Rarity.Common, Unlock.Default),
        new Cue("ivory-crown", "IvoryCrown", "Ivory Crown", "Vương miện ngà",
            "Ivory-white forearm with burgundy points.",
            "Thân trắng ngà, mũi nhọn đỏ rượu.",
            Rarity.Rare, Unlock.Coins, price: 800),
        new Cue("burgundy-velvet", "BurgundyVelvet", "Burgundy Velvet", "Nhung đỏ rượu",
            "Deep wine lacquer with gold spear points.",
            "Sơn mài đỏ rượu, mũi giáo vàng.",
            Rarity.Rare, Unlock.Coins, price: 1200),
        new Cue("emerald-felt", "EmeraldFelt", "Emerald Felt", "Lục bảo",
            "Cloth-green stain with cream inlays.",
            "Màu xanh vải bàn, khảm màu kem.",
            Rarity.Epic, Unlock.Coins, price: 1800),
        new Cue("ebony-night", "EbonyNight", "Ebony Night", "Đêm gỗ mun",
            "Black ebony with silver points and rings.",
            "Gỗ mun đen, mũi nhọn và vòng bạc.",
            Rarity.Epic, Unlock.Coins, price: 2500),
        new Cue("golden-era", "GoldenEra", "Golden Era", "Thời hoàng kim",
            "Gold-leaf forearm. Season 1 reward.",
            "Thân dát vàng lá. Phần thưởng mùa 1.",
            Rarity.Legend, Unlock.Rank, rankEn: "Gold II", rankVi: "Vàng II"),
    };

    const string EquippedKey = "Cue.Equipped";
    static string OwnedKey(string id) => "Cue.Owned." + id;

    /// <summary>Báo khi đổi cây đang dùng hoặc mở thêm cây.</summary>
    public static event Action Changed;

    public static Cue Find(string id)
    {
        foreach (Cue cue in All) if (cue.Id == id) return cue;
        return null;
    }

    public static bool IsOwned(Cue cue) =>
        cue != null && (cue.Unlock == Unlock.Default || PlayerPrefs.GetInt(OwnedKey(cue.Id), 0) != 0);

    /// <summary>Cây đang dùng. Id đã lưu không còn hoặc chưa mở thì về <see cref="DefaultId"/>.</summary>
    public static Cue Equipped
    {
        get
        {
            Cue cue = Find(PlayerPrefs.GetString(EquippedKey, DefaultId));
            return IsOwned(cue) ? cue : Find(DefaultId);
        }
    }

    /// <summary>Dùng cây <paramref name="cue"/>. Cây chưa mở thì bỏ qua, trả về false.</summary>
    public static bool Equip(Cue cue)
    {
        if (!IsOwned(cue)) return false;
        if (cue == Equipped) return true;
        PlayerPrefs.SetString(EquippedKey, cue.Id);
        PlayerPrefs.Save();
        Changed?.Invoke();
        return true;
    }

    /// <summary>Mở khoá một cây. Chỗ cho cửa hàng (coin) và phần thưởng rank (việc 59) gọi sau này.</summary>
    public static void Grant(Cue cue)
    {
        if (cue == null || IsOwned(cue)) return;
        PlayerPrefs.SetInt(OwnedKey(cue.Id), 1);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    /// <summary>Khoá lại mọi cây trừ cây mặc định, dùng khi thử trong Editor.</summary>
    public static void ResetOwnership()
    {
        foreach (Cue cue in All) PlayerPrefs.DeleteKey(OwnedKey(cue.Id));
        PlayerPrefs.DeleteKey(EquippedKey);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static GameObject LoadPrefab(Cue cue) => cue != null ? Resources.Load<GameObject>("Cues/Cue_" + cue.Asset) : null;

    public static Sprite LoadPreview(Cue cue) => cue != null ? Resources.Load<Sprite>("Cues/T_UI_Cue_" + cue.Asset) : null;

    public static string RarityLabel(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.Rare: return UiText.Pick("RARE", "HIẾM");
            case Rarity.Epic: return UiText.Pick("EPIC", "SỬ THI");
            case Rarity.Legend: return UiText.Pick("LEGEND", "HUYỀN THOẠI");
            default: return UiText.Pick("COMMON", "THƯỜNG");
        }
    }

    /// <summary>Cách mở ngắn cho thẻ: "1 200" (coin) hoặc "Reach Gold II".</summary>
    public static string UnlockShort(Cue cue)
    {
        if (cue.Unlock == Unlock.Rank) return UiText.Pick("Reach " + cue.RankEn, "Đạt " + cue.RankVi);
        if (cue.Unlock == Unlock.Coins) return FormatNumber(cue.Price);
        return "";
    }

    /// <summary>Cách mở đầy đủ cho nút lớn: "1 200 coins" hoặc "Reach Gold II".</summary>
    public static string UnlockLong(Cue cue)
    {
        if (cue.Unlock == Unlock.Coins) return FormatNumber(cue.Price) + UiText.Pick(" coins", " xu");
        return UnlockShort(cue);
    }

    /// <summary>Nhóm ba chữ số bằng dấu cách như prototype: 1200 → "1 200".</summary>
    public static string FormatNumber(int n)
    {
        string s = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            if (i > 0 && (s.Length - i) % 3 == 0) sb.Append(' ');
            sb.Append(s[i]);
        }
        return sb.ToString();
    }
}
