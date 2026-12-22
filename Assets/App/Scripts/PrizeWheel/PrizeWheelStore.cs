using System;
using System.Collections.Generic;
using Carom.Core;
using UnityEngine;

/// <summary>
/// Vòng quay thưởng (task 63) phía App: nối luật trong Core (<see cref="PrizeWheelState"/>) với danh sách
/// cây cơ và chỗ lưu PlayerPrefs. Lượt bị trừ và cây trúng được lưu xong rồi đĩa mới quay.
///
/// Chỗ nối cho task 64 (nhận cơ, trúng trùng) và 65 (màn mở cơ): nghe <see cref="PrizeWon"/> để biết
/// "đã trúng cây X" lúc đĩa dừng; các cây trúng chưa trao nằm trong <see cref="Unclaimed"/>, trao xong gọi
/// <see cref="Claim"/>. Hiện chưa có gì gọi <see cref="CueCatalog.Grant"/>, nên trúng cây chưa mở khoá cây đó.
/// </summary>
public static class PrizeWheelStore
{
    const string StateKey = "PrizeWheel.State";

    static PrizeWheelState state;
    static List<string>[] pool;

    /// <summary>Đĩa đã dừng và người chơi thấy mình trúng cây nào.</summary>
    public static event Action<CueCatalog.Cue> PrizeWon;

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
            if (!PrizeWheelState.TryParse(PlayerPrefs.GetString(StateKey, ""), out state))
                Debug.LogWarning("Dữ liệu vòng quay hỏng, bắt đầu lại từ đầu.");
            return state;
        }
    }

    public static int TurnsLeft => State.TurnsLeft(DateTime.UtcNow);
    public static TimeSpan UntilNextTurn => State.UntilNextTurn(DateTime.UtcNow);
    public static int LastSector => State.LastSector;
    public static CueCatalog.Cue LastPrize => CueCatalog.Find(State.LastPrizeId);
    /// <summary>Tắt app lúc đĩa đang quay: lần mở sau cho xem kết quả luôn.</summary>
    public static bool HasUnseenResult => !State.LastRevealed && LastPrize != null;
    /// <summary>Id các cây đã trúng mà chưa trao, có thể trùng nhau.</summary>
    public static IReadOnlyList<string> Unclaimed => State.Unclaimed;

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

    /// <summary>Dùng một lượt: bốc thưởng và lưu ngay. Hết lượt thì trả về false.</summary>
    public static bool TrySpin(out PrizeSpin spin)
    {
        var random = new System.Random(Guid.NewGuid().GetHashCode());
        if (!State.TrySpin(DateTime.UtcNow, Pool, random, out spin)) return false;
        Save();
        return true;
    }

    /// <summary>Gọi khi người chơi đã thấy kết quả lượt gần nhất. Báo <see cref="PrizeWon"/> đúng một lần mỗi lượt.</summary>
    public static void RevealLast()
    {
        if (State.LastRevealed) return;
        State.MarkRevealed();
        Save();
        if (LastPrize != null) PrizeWon?.Invoke(LastPrize);
    }

    /// <summary>Bỏ cây khỏi <see cref="Unclaimed"/> sau khi đã trao.</summary>
    public static bool Claim(string cueId)
    {
        if (!State.Claim(cueId)) return false;
        Save();
        return true;
    }

    static void Save()
    {
        PlayerPrefs.SetString(StateKey, State.Serialize());
        PlayerPrefs.Save();
    }

    /// <summary>Xoá mọi dữ liệu vòng quay, chỉ dùng khi thử trong Editor.</summary>
    public static void ResetForTesting()
    {
        PlayerPrefs.DeleteKey(StateKey);
        PlayerPrefs.Save();
        state = null;
    }
}
