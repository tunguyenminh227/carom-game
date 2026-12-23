using System;
using System.Collections.Generic;
using Carom.Core;
using UnityEngine;

/// <summary>
/// Vòng quay thưởng (task 63) phía App: nối luật trong Core (<see cref="PrizeWheelState"/>) với danh sách
/// cây cơ và chỗ lưu PlayerPrefs. Lượt bị trừ, cây mở khoá và mảnh cơ (task 64) được lưu trong một lần ghi, xong
/// rồi đĩa mới quay; tắt app lúc nào cũng không mất thưởng và không nhận hai lần.
///
/// Chỗ nối cho task 65 (màn mở cơ có hiệu ứng): nghe <see cref="PrizeWon"/>, báo lúc đĩa dừng, kèm cây mới hay
/// trùng, số mảnh được bù và mã pattern. Lúc đó cây đã mở khoá xong, màn đó chỉ diễn lại.
/// </summary>
public static class PrizeWheelStore
{
    const string StateKey = "PrizeWheel.State";
    /// <summary>Bản sao chuỗi hỏng, vì chuỗi này giữ cả cây đã trúng: còn giữ thì còn cứu được.</summary>
    const string BrokenStateKey = "PrizeWheel.State.Broken";

    static PrizeWheelState state;
    static List<string>[] pool;

    /// <summary>Thứ người chơi nhận được ở một lượt quay.</summary>
    public readonly struct Prize
    {
        public readonly CueCatalog.Cue Cue;
        /// <summary>Số mảnh được bù khi đã có cây; 0 là cây mới.</summary>
        public readonly int Shards;
        /// <summary>Mã pattern của cây Legend, 0 ở các tier khác.</summary>
        public readonly int Pattern;
        public bool IsNew => Shards == 0;
        /// <summary>Trúng ô Mảnh cơ: chỉ nói số mảnh, không nhắc tên cây.</summary>
        public bool IsShardSector => TryGetTier(Cue.Rarity, out PrizeTier tier) && PrizeWheelStore.IsShardSector(tier);

        public Prize(CueCatalog.Cue cue, int shards, int pattern = 0) { Cue = cue; Shards = shards; Pattern = pattern; }
    }

    /// <summary>Đĩa đã dừng và người chơi thấy mình trúng gì.</summary>
    public static event Action<Prize> PrizeWon;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        state = null;
        pool = null;
        PrizeWon = null;
    }

    static PrizeWheelState State
    {
        get
        {
            if (state != null) return state;
            string saved = PlayerPrefs.GetString(StateKey, "");
            if (!PrizeWheelState.TryParse(saved, out state))
            {
                Debug.LogWarning("Dữ liệu vòng quay hỏng, bắt đầu lại từ đầu. Bản hỏng giữ ở " + BrokenStateKey + ".");
                PlayerPrefs.SetString(BrokenStateKey, saved);
                PlayerPrefs.Save();
            }
            // Cây trúng từ bản trước task 64 còn nằm chờ: nhận luôn khi mở app.
            bool claimed = ClaimPending();
            // Cây Legend từ bản trước task 65 chưa có mã pattern.
            if (state.AssignMissingPatterns(TierOf, NewRandom()) || claimed) Save();
            return state;
        }
    }

    static bool ClaimPending() => state.ClaimAll(TierOf, id => CueCatalog.IsOwnedOutsideWheel(CueCatalog.Find(id)), NewRandom()).Count > 0;

    static System.Random NewRandom() => new System.Random(Guid.NewGuid().GetHashCode());

    static PrizeTier? TierOf(string cueId)
    {
        CueCatalog.Cue cue = CueCatalog.Find(cueId);
        return cue != null && TryGetTier(cue.Rarity, out PrizeTier tier) ? tier : (PrizeTier?)null;
    }

    public static int TurnsLeft => State.TurnsLeft(DateTime.UtcNow);
    public static TimeSpan UntilNextTurn => State.UntilNextTurn(DateTime.UtcNow);
    public static int LastSector => State.LastSector;
    static CueCatalog.Cue LastCue => CueCatalog.Find(State.LastPrizeId);
    /// <summary>Phần thưởng lượt gần nhất, null khi chưa quay lần nào.</summary>
    public static Prize? LastPrize => LastCue != null ? new Prize(LastCue, State.LastShards, State.LastPattern) : (Prize?)null;
    /// <summary>Tắt app lúc đĩa đang quay: lần mở sau cho xem kết quả luôn.</summary>
    public static bool HasUnseenResult => !State.LastRevealed && LastPrize != null;
    /// <summary>Cây đã mở nhờ vòng quay hoặc đổi mảnh.</summary>
    public static bool Owns(string cueId) => State.Owns(cueId);

    /// <summary>Mã pattern các cây Legend cùng id đang có, theo thứ tự nhận. Tier khác thì rỗng.</summary>
    public static System.Collections.Generic.List<int> Patterns(string cueId) => State.Patterns(cueId);

    /// <summary>Số mảnh cơ đang có.</summary>
    public static int Shards => State.Shards;

    /// <summary>Id các cây trong vòng quay, theo tier. Cây thưởng rank (Golden Era) không nằm trong vòng.</summary>
    static List<string>[] Pool
    {
        get
        {
            if (pool != null) return pool;
            pool = new List<string>[PrizeWheelRules.TierCount];
            for (int i = 0; i < pool.Length; i++) pool[i] = new List<string>();
            foreach (CueCatalog.Cue cue in CueCatalog.All)
                if (cue.Unlock != CueCatalog.Unlock.Rank && TryGetTier(cue.Rarity, out PrizeTier tier)) pool[(int)tier].Add(cue.Id);
            return pool;
        }
    }

    public static int PrizeCount(PrizeTier tier) => Pool[(int)tier].Count;

    /// <summary>Tier chỉ gồm cây ai cũng có sẵn nên lúc nào cũng ra mảnh (hiện là Common, chỉ có Walnut Classic).
    /// Thêm cây Common mới vào vòng thì tự hết đúng.</summary>
    public static bool IsShardSector(PrizeTier tier)
    {
        foreach (string id in Pool[(int)tier])
            if (CueCatalog.Find(id).Unlock != CueCatalog.Unlock.Default) return false;
        return true;
    }

    /// <summary>Cây chưa có mà đổi được bằng mảnh cơ. Cây thưởng rank thì không.</summary>
    public static bool CanTrade(CueCatalog.Cue cue) =>
        cue != null && cue.Unlock != CueCatalog.Unlock.Rank && TryGetTier(cue.Rarity, out _) && !CueCatalog.IsOwned(cue);

    public static int ShardPrice(CueCatalog.Cue cue) =>
        TryGetTier(cue.Rarity, out PrizeTier tier) ? PrizeWheelRules.ShardPrice(tier) : 0;

    /// <summary>Đủ mảnh để đổi cây này ngay.</summary>
    public static bool CanAfford(CueCatalog.Cue cue) => CanTrade(cue) && Shards >= ShardPrice(cue);

    /// <summary>Đổi mảnh lấy cây và lưu. Thiếu mảnh, đã có, hoặc cây không đổi được thì trả về false.</summary>
    /// <param name="pattern">Mã pattern của cây vừa đổi, 0 khi không phải Legend.</param>
    public static bool TryTrade(CueCatalog.Cue cue, out int pattern)
    {
        pattern = 0;
        if (!CanTrade(cue) || !TryGetTier(cue.Rarity, out PrizeTier tier)) return false;
        if (!State.TryExchange(cue.Id, tier, CueCatalog.IsOwnedOutsideWheel(cue), NewRandom())) return false;
        Save();
        var patterns = Patterns(cue.Id);
        if (patterns.Count > 0) pattern = patterns[patterns.Count - 1];
        CueCatalog.NotifyChanged();
        return true;
    }

    /// <summary>Cây này phân tách được về nguyên tắc: Legend, và còn cây cùng loại khác để giữ lại.</summary>
    public static bool HasSpare(CueCatalog.Cue cue, int pattern) => cue != null && pattern != 0 && Patterns(cue.Id).Count > 1;

    /// <summary>Số mảnh nhận được khi phân tách.</summary>
    public static int DismantleShards(CueCatalog.Cue cue) =>
        TryGetTier(cue.Rarity, out PrizeTier tier) ? PrizeWheelRules.DuplicateShards(tier) : 0;

    /// <summary>Phân tách một cây Legend lấy mảnh cơ và lưu. Cây đang dùng và cây cuối cùng của loại đó thì không được.</summary>
    public static bool TryDismantle(CueCatalog.Cue cue, int pattern)
    {
        if (!HasSpare(cue, pattern) || CueCatalog.IsEquipped(cue, pattern)) return false;
        if (!TryGetTier(cue.Rarity, out PrizeTier tier) || !State.TryDismantle(cue.Id, pattern, tier)) return false;
        Save();
        CueThumbnail.Forget(cue, pattern);
        CueCatalog.NotifyChanged();
        return true;
    }

    static bool TryGetTier(CueCatalog.Rarity rarity, out PrizeTier tier)
    {
        switch (rarity)
        {
            case CueCatalog.Rarity.Common: tier = PrizeTier.Common; return true;
            case CueCatalog.Rarity.Rare: tier = PrizeTier.Rare; return true;
            case CueCatalog.Rarity.Epic: tier = PrizeTier.Epic; return true;
            case CueCatalog.Rarity.Mythic: tier = PrizeTier.Mythic; return true;
            case CueCatalog.Rarity.Legend: tier = PrizeTier.Legend; return true;
            default: tier = PrizeTier.Common; return false;
        }
    }

    public static CueCatalog.Rarity RarityOf(PrizeTier tier)
    {
        switch (tier)
        {
            case PrizeTier.Rare: return CueCatalog.Rarity.Rare;
            case PrizeTier.Epic: return CueCatalog.Rarity.Epic;
            case PrizeTier.Mythic: return CueCatalog.Rarity.Mythic;
            case PrizeTier.Legend: return CueCatalog.Rarity.Legend;
            default: return CueCatalog.Rarity.Common;
        }
    }

    /// <summary>Dùng một lượt: bốc thưởng, nhận thưởng và lưu trong một lần ghi. Hết lượt thì trả về false.</summary>
    public static bool TrySpin(out PrizeSpin spin)
    {
        System.Random random = NewRandom();
        if (!State.TrySpin(DateTime.UtcNow, Pool, random, out spin)) return false;
        ClaimPending();
        Save();
        return true;
    }

    /// <summary>Gọi khi người chơi đã thấy kết quả lượt gần nhất. Báo <see cref="PrizeWon"/> đúng một lần mỗi lượt.</summary>
    public static void RevealLast()
    {
        if (State.LastRevealed) return;
        State.MarkRevealed();
        Save();
        CueCatalog.NotifyChanged(); // chỉ báo khi đã thấy kết quả, để màn khác không lộ trước
        Prize? prize = LastPrize;
        if (prize != null) PrizeWon?.Invoke(prize.Value);
    }

    static void Save()
    {
        PlayerPrefs.SetString(StateKey, State.Serialize());
        PlayerPrefs.Save();
    }

    /// <summary>Cho quay lại ngay hôm nay, giữ cây đã nhận và mảnh cơ. Chỉ dùng khi thử trong Editor.</summary>
    public static void ResetForTesting()
    {
        State.ForgetSpinDay();
        Save();
    }

    /// <summary>Bỏ cây đã nhận và mảnh cơ, giữ ngày đã quay. <see cref="CueCatalog.ResetOwnership"/> gọi.</summary>
    public static void ForgetPrizesForTesting()
    {
        State.ForgetPrizes();
        Save();
    }
}
