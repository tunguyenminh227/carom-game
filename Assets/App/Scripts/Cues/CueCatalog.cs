using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Các cây cơ của game: 6 cây theo prototype màn 8 (task 61, docs/menu-ui/prototype/nguon/CueEn.dc.html)
/// và 8 cây task 62: 5 cây vân đá quý, kim loại, 3 cây họa tiết nổi (Gothic, Viking, thần thoại Hy Lạp).
/// Các cây chỉ khác hình, cùng vật lý: không có số nào ở đây đi vào Core hay <c>Shot</c>.
///
/// Prefab và ảnh của cây đọc bằng <see cref="Resources"/> theo id, nên không phải nối tham chiếu
/// trong scene: <c>Resources/Cues/Cue_&lt;Asset&gt;</c> và <c>Resources/Cues/T_UI_Cue_&lt;Asset&gt;</c>,
/// do menu Carom/Cây cơ/Dựng prefab và ảnh (CueSkinBuilder) tạo ra.
///
/// Chỉ <see cref="DefaultId"/> mở sẵn. Cây trúng ở vòng quay hay đổi bằng mảnh cơ (task 64) lưu cùng vòng quay
/// ở <see cref="PrizeWheelStore"/>; cây mở bằng cách khác (cửa hàng coin, rank, việc 59, chưa có) đi qua
/// <see cref="Grant"/> và lưu PlayerPrefs ở đây. <see cref="IsOwned"/> gộp cả hai.
///
/// Cây Legend trúng ở vòng quay có mã pattern (task 65), có thể có nhiều cây cùng loại: xem <see cref="Patterns"/>.
/// </summary>
public static class CueCatalog
{
    /// <summary>Tier từ thấp đến cao. <see cref="Undecided"/>: chưa chốt, màn Cây cơ không hiện viên độ hiếm.</summary>
    public enum Rarity { Common, Rare, Epic, Mythic, Legend, Undecided }

    /// <summary>Cách mở một cây. Chưa có coin và rank nên <see cref="Coins"/>, <see cref="Rank"/>
    /// chỉ để hiện chữ, chưa mở được. <see cref="Soon"/>: chưa chốt giá hay cách mở, chỉ ghi "Sắp có".</summary>
    public enum Unlock { Default, Coins, Rank, Soon }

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
    // Thứ tự trong mảng là thứ tự thẻ: xếp theo tier từ thấp đến cao. Đổi thứ tự thì chạy lại "Thêm màn Cây cơ vào Menu".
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
            Rarity.Epic, Unlock.Rank, rankEn: "Gold II", rankVi: "Vàng II"),
        // 3 cây họa tiết nổi (task 62 đợt 3): giá, cách mở chưa chốt.
        new Cue("gothic-rose", "GothicRose", "Gothic Rose", "Hoa hồng Gothic",
            "Embossed silver arches with stained glass on black iron.",
            "Vòm bạc chạm nổi, kính màu trên nền sắt đen.",
            Rarity.Mythic, Unlock.Soon),
        new Cue("norse-serpent", "NorseSerpent", "Norse Serpent", "Rắn thần Bắc Âu",
            "Carved oak, twin bronze serpents and ice-blue runes.",
            "Gỗ sồi chạm, đôi rắn đồng và chữ rune xanh băng.",
            Rarity.Mythic, Unlock.Soon),
        new Cue("olympus-gold", "OlympusGold", "Olympus Gold", "Vàng Olympus",
            "Marble column with raised gold laurel and thunderbolts.",
            "Cột cẩm thạch, nguyệt quế và tia sét vàng nổi.",
            Rarity.Mythic, Unlock.Soon),
        // 5 cây vân đá quý (task 62 đợt 2): giá, cách mở chưa chốt.
        new Cue("sapphire-tide", "SapphireTide", "Sapphire Tide", "Sóng lam ngọc",
            "Icy blue swirls, birdseye maple and chrome rings.",
            "Vân xanh băng, gỗ phong mắt chim, vòng chrome.",
            Rarity.Legend, Unlock.Soon),
        new Cue("ruby-flame", "RubyFlame", "Ruby Flame", "Lửa hồng ngọc",
            "Metallic ruby swirls, roasted maple and bronze rings.",
            "Vân đỏ ánh kim, gỗ phong rang, vòng đồng.",
            Rarity.Legend, Unlock.Soon),
        new Cue("emerald-glow", "EmeraldGlow", "Emerald Glow", "Ánh ngọc lục",
            "Emerald ribbons, matte carbon shaft and gold rings.",
            "Vân dải ngọc lục, thân trên carbon mờ, vòng vàng.",
            Rarity.Legend, Unlock.Soon),
        new Cue("black-pearl", "BlackPearl", "Black Pearl", "Ngọc trai đen",
            "Smoky pearl swirls, dark titanium and violet light.",
            "Vân ngọc trai khói, titan tối, vạch sáng tím.",
            Rarity.Legend, Unlock.Soon),
        new Cue("prism-fade", "PrismFade", "Prism Fade", "Lăng kính",
            "Cosmic colour fade with gold and obsidian rings.",
            "Dải màu vũ trụ, vòng vàng và đá obsidian.",
            Rarity.Legend, Unlock.Soon),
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

    /// <summary>Đã mở cây này chưa, bằng bất kỳ cách nào.</summary>
    public static bool IsOwned(Cue cue) => cue != null && (IsOwnedOutsideWheel(cue) || PrizeWheelStore.Owns(cue.Id));

    /// <summary>Cây có sẵn hoặc mở qua <see cref="Grant"/>. Không gọi sang <see cref="PrizeWheelStore"/>, vì chính
    /// nó dùng hàm này lúc đang đọc dữ liệu.</summary>
    public static bool IsOwnedOutsideWheel(Cue cue) =>
        cue != null && (cue.Unlock == Unlock.Default || PlayerPrefs.GetInt(OwnedKey(cue.Id), 0) != 0);

    /// <summary>Báo <see cref="Changed"/> sau khi vòng quay hoặc đổi mảnh mở thêm cây.</summary>
    public static void NotifyChanged() => Changed?.Invoke();

    /// <summary>Cây đang dùng. Id đã lưu không còn hoặc chưa mở thì về <see cref="DefaultId"/>.</summary>
    public static Cue Equipped
    {
        get
        {
            SplitEquipped(out string id, out _);
            Cue cue = Find(id);
            return IsOwned(cue) ? cue : Find(DefaultId);
        }
    }

    /// <summary>Mã pattern của cây đang dùng, 0 khi cây không có pattern. Mã đã lưu không còn thì lấy cây đầu cùng loại.</summary>
    public static int EquippedPattern
    {
        get
        {
            Cue cue = Equipped;
            List<int> owned = Patterns(cue);
            SplitEquipped(out string id, out int saved);
            return id == cue.Id && owned.Contains(saved) ? saved : owned[0];
        }
    }

    public static bool IsEquipped(Cue cue, int pattern) => cue == Equipped && pattern == EquippedPattern;

    /// <summary>Các cây cùng loại người chơi có, phân biệt bằng mã pattern. Luôn có ít nhất một phần tử; 0 là vân gốc (cây
    /// không có pattern, chưa mở, hoặc mở bằng <see cref="Grant"/>).</summary>
    public static List<int> Patterns(Cue cue)
    {
        List<int> codes = PrizeWheelStore.Patterns(cue.Id);
        if (codes.Count == 0 || IsOwnedOutsideWheel(cue)) codes.Insert(0, 0);
        return codes;
    }

    // Lưu "id" hoặc "id:mã".
    static void SplitEquipped(out string id, out int pattern)
    {
        string saved = PlayerPrefs.GetString(EquippedKey, DefaultId);
        int colon = saved.IndexOf(':');
        id = colon < 0 ? saved : saved.Substring(0, colon);
        pattern = 0;
        if (colon >= 0) int.TryParse(saved.Substring(colon + 1), out pattern);
    }

    /// <summary>Dùng cây <paramref name="cue"/>. Cây chưa mở, hoặc không có mã này, thì bỏ qua, trả về false.</summary>
    public static bool Equip(Cue cue, int pattern = 0)
    {
        if (!IsOwned(cue) || !Patterns(cue).Contains(pattern)) return false;
        if (IsEquipped(cue, pattern)) return true;
        PlayerPrefs.SetString(EquippedKey, pattern == 0 ? cue.Id : cue.Id + ":" + pattern);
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

    /// <summary>Khoá lại mọi cây trừ cây mặc định và xoá mảnh cơ, dùng khi thử trong Editor.</summary>
    public static void ResetOwnership()
    {
        foreach (Cue cue in All) PlayerPrefs.DeleteKey(OwnedKey(cue.Id));
        PlayerPrefs.DeleteKey(EquippedKey);
        PlayerPrefs.Save();
        PrizeWheelStore.ForgetPrizesForTesting();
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
            case Rarity.Mythic: return UiText.Pick("MYTHIC", "THẦN THOẠI");
            case Rarity.Legend: return UiText.Pick("LEGEND", "HUYỀN THOẠI");
            default: return UiText.Pick("COMMON", "THƯỜNG");
        }
    }

    /// <summary>Cách mở ngắn cho thẻ: "300 shards" (mảnh cơ), "Reach Gold II". Giá coin chưa hiện vì chưa có coin.</summary>
    public static string UnlockShort(Cue cue)
    {
        if (PrizeWheelStore.CanTrade(cue)) return FormatNumber(PrizeWheelStore.ShardPrice(cue)) + UiText.Pick(" shards", " mảnh");
        if (cue.Unlock == Unlock.Rank) return UiText.Pick("Reach " + cue.RankEn, "Đạt " + cue.RankVi);
        if (cue.Unlock == Unlock.Coins) return FormatNumber(cue.Price);
        if (cue.Unlock == Unlock.Soon) return UiText.Pick("Coming soon", "Sắp có");
        return "";
    }

    /// <summary>Cách mở đầy đủ cho nút lớn: "Need 300 shards" hoặc "Reach Gold II".</summary>
    public static string UnlockLong(Cue cue)
    {
        if (PrizeWheelStore.CanTrade(cue)) return UiText.Pick("Need ", "Cần ") + UnlockShort(cue);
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
