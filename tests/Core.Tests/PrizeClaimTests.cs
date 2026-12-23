using System;
using System.Collections.Generic;
using System.Linq;
using Carom.Core;
using Xunit;

/// <summary>Nhận thưởng vòng quay (task 64): mở cây mới, bù mảnh cơ khi trùng, đổi mảnh, và nhận đúng một lần
/// dù tắt app ở bất kỳ lúc nào.</summary>
public class PrizeClaimTests
{
    private static readonly string[][] Pool =
    {
        new[] { "c1" }, new[] { "r1", "r2" }, new[] { "e1", "e2" }, new[] { "m1", "m2", "m3" }, new[] { "l1", "l2", "l3", "l4", "l5" }
    };

    private static readonly Random Rng = new Random(65);

    private static readonly DateTime Noon = new DateTime(2026, 12, 22, 5, 0, 0, DateTimeKind.Utc);

    private static PrizeTier? TierOf(string id)
    {
        for (int t = 0; t < Pool.Length; t++) if (Pool[t].Contains(id)) return (PrizeTier)t;
        return null;
    }

    /// <summary>Cây có sẵn ngoài vòng quay, như Walnut Classic.</summary>
    private static bool Default(string id) => id == "c1";

    private static PrizeWheelState Load(string text)
    {
        Assert.True(PrizeWheelState.TryParse(text, out PrizeWheelState state));
        return state;
    }

    /// <summary>Bản lưu của task 63 với các cây đang chờ.</summary>
    private static string Pending(params string[] ids) =>
        "1|355|3|" + (ids.Length > 0 ? ids[^1] : "") + "|1|" + string.Join(",", ids);

    [Theory]
    [InlineData(PrizeTier.Common, 10, 100)]
    [InlineData(PrizeTier.Rare, 20, 100)]
    [InlineData(PrizeTier.Epic, 40, 200)]
    [InlineData(PrizeTier.Mythic, 60, 300)]
    [InlineData(PrizeTier.Legend, 100, 500)]
    public void AgreedShardTable(PrizeTier tier, int duplicate, int price)
    {
        Assert.Equal(duplicate, PrizeWheelRules.DuplicateShards(tier));
        Assert.Equal(price, PrizeWheelRules.ShardPrice(tier));
    }

    [Fact]
    public void NewCueIsUnlockedAndKept()
    {
        PrizeWheelState state = Load(Pending("m2"));
        PrizeClaim claim = Assert.Single(state.ClaimAll(TierOf, Default, Rng));
        Assert.True(claim.IsNew);
        Assert.Equal(PrizeTier.Mythic, claim.Tier);
        PrizeWheelState loaded = Load(state.Serialize());
        Assert.True(loaded.Owns("m2"));
        Assert.False(loaded.Owns("m1"));
        Assert.Equal(0, loaded.Shards);
        Assert.Equal(0, loaded.LastShards);
        Assert.Empty(loaded.Unclaimed);
    }

    [Fact]
    public void CueOwnedElsewhereGivesShards()
    {
        PrizeWheelState state = Load(Pending("c1"));
        PrizeClaim claim = Assert.Single(state.ClaimAll(TierOf, Default, Rng));
        Assert.False(claim.IsNew);
        PrizeWheelState loaded = Load(state.Serialize());
        Assert.Equal(10, loaded.Shards);
        Assert.Equal(10, loaded.LastShards);
        Assert.False(loaded.Owns("c1"));
    }

    [Fact]
    public void SameCueTwiceInARowUnlocksThenPaysShards()
    {
        PrizeWheelState state = Load(Pending("m3", "m3"));
        List<PrizeClaim> claims = state.ClaimAll(TierOf, Default, Rng);
        Assert.Equal(new[] { 0, 60 }, claims.Select(c => c.Shards));
        Assert.True(state.Owns("m3"));
        Assert.Equal(60, state.Shards);
        Assert.Equal(60, state.LastShards);
    }

    [Fact]
    public void ManyPendingPrizesFromTheEarlierVersionAreAllClaimedInOrder()
    {
        PrizeWheelState state = Load(Pending("c1", "r1", "e2", "r1", "c1", "m1"));
        List<PrizeClaim> claims = state.ClaimAll(TierOf, Default, Rng);
        Assert.Equal(new[] { "c1", "r1", "e2", "r1", "c1", "m1" }, claims.Select(c => c.PrizeId));
        Assert.Equal(40, state.Shards);
        Assert.All(new[] { "r1", "e2", "m1" }, id => Assert.True(state.Owns(id)));
        Assert.Equal(0, state.LastShards);
        Assert.Empty(state.ClaimAll(TierOf, Default, Rng));
        Assert.Equal(40, state.Shards);
    }

    [Fact]
    public void UnknownCueWaitsWithoutBlockingOthers()
    {
        PrizeWheelState state = Load(Pending("cay-la", "", "r2"));
        Assert.Equal("r2", Assert.Single(state.ClaimAll(TierOf, Default, Rng)).PrizeId);
        Assert.Equal(new[] { "cay-la" }, Load(state.Serialize()).Unclaimed);
        Assert.False(state.Owns("cay-la"));
    }

    [Fact]
    public void HugeSavedShardCountDoesNotOverflow()
    {
        PrizeWheelState state = Load("2|355|3|m1|1|m1|2147483647|m1|0");
        state.ClaimAll(TierOf, Default, Rng);
        Assert.Equal(1000000, state.Shards);
    }

    [Fact]
    public void ExchangeTakesShardsOnce()
    {
        PrizeWheelState state = Load("2|355|3|c1|1||300||10");
        Assert.False(state.TryExchange("l1", PrizeTier.Legend, false, Rng)); // thiếu mảnh
        Assert.False(state.TryExchange("c1", PrizeTier.Common, true, Rng)); // đã có sẵn
        Assert.Equal(300, state.Shards);
        Assert.True(state.TryExchange("m1", PrizeTier.Mythic, false, Rng)); // vừa đủ
        PrizeWheelState loaded = Load(state.Serialize());
        Assert.Equal(0, loaded.Shards);
        Assert.True(loaded.Owns("m1"));
        Assert.False(Load("2|355|3|c1|1||300|m1|0").TryExchange("m1", PrizeTier.Mythic, false, Rng));
    }

    [Fact]
    public void ExchangedCueThenWonIsADuplicate()
    {
        PrizeWheelState state = Load("2|355|3|m1|1|m1|300||0");
        Assert.True(state.TryExchange("m1", PrizeTier.Mythic, false, Rng));
        Assert.Equal(60, Assert.Single(state.ClaimAll(TierOf, Default, Rng)).Shards);
    }

    [Fact]
    public void EveryLegendWinIsAnotherCueWithItsOwnPattern()
    {
        PrizeWheelState state = Load(Pending("l1", "l1", "l1", "l2"));
        List<PrizeClaim> claims = state.ClaimAll(TierOf, Default, Rng);
        Assert.All(claims, c => { Assert.True(c.IsNew); Assert.InRange(c.Pattern, 1, 999); });
        PrizeWheelState loaded = Load(state.Serialize());
        Assert.Equal(claims.Take(3).Select(c => c.Pattern), loaded.Patterns("l1"));
        Assert.Equal(3, loaded.Patterns("l1").Distinct().Count());
        Assert.Equal(claims[3].Pattern, loaded.LastPattern);
        Assert.Equal(0, loaded.Shards);
    }

    [Fact]
    public void OnlyLegendHasPatterns()
    {
        PrizeWheelState state = Load(Pending("m1", "e1", "r1"));
        Assert.All(state.ClaimAll(TierOf, Default, Rng), c => Assert.Equal(0, c.Pattern));
        Assert.Empty(state.Patterns("m1"));
        Assert.False(state.TryDismantle("m1", 0, PrizeTier.Mythic));
    }

    [Fact]
    public void LegendFromTheEarlierVersionGetsOnePatternAndKeepsIt()
    {
        PrizeWheelState state = Load("2|355|19|l1|0||20|m1,l1|0");
        Assert.True(state.AssignMissingPatterns(TierOf, Rng));
        int code = Assert.Single(state.Patterns("l1"));
        Assert.Equal(code, state.LastPattern);
        PrizeWheelState loaded = Load(state.Serialize());
        Assert.False(loaded.AssignMissingPatterns(TierOf, Rng));
        Assert.Equal(code, Assert.Single(loaded.Patterns("l1")));
        Assert.True(loaded.Owns("m1"));
        Assert.Equal(20, loaded.Shards);
    }

    [Fact]
    public void DismantleTakesTheChosenCueAndKeepsTheLastOne()
    {
        PrizeWheelState state = Load("3|355|19|l1|1||0|l1:7,l1:42,l2:42|0|42");
        Assert.False(state.TryDismantle("l1", 8, PrizeTier.Legend)); // không có mã này
        Assert.False(state.TryDismantle("l2", 42, PrizeTier.Legend)); // cây duy nhất
        Assert.Equal(0, state.Shards);
        Assert.True(state.TryDismantle("l1", 7, PrizeTier.Legend));
        PrizeWheelState loaded = Load(state.Serialize());
        Assert.Equal(100, loaded.Shards);
        Assert.Equal(new[] { 42 }, loaded.Patterns("l1"));
        Assert.False(loaded.TryDismantle("l1", 7, PrizeTier.Legend));
        Assert.False(loaded.TryDismantle("l1", 42, PrizeTier.Legend));
    }

    [Fact]
    public void ExchangedLegendHasAPattern()
    {
        PrizeWheelState state = Load("3|355|3|c1|1||500||10|0");
        Assert.True(state.TryExchange("l4", PrizeTier.Legend, false, Rng));
        Assert.InRange(Assert.Single(Load(state.Serialize()).Patterns("l4")), 1, 999);
    }

    [Fact]
    public void AllPatternsTakenPaysShards()
    {
        string all = string.Join(",", Enumerable.Range(1, 999).Select(i => "l1:" + i));
        PrizeWheelState state = Load("3|355|19|l1|1|l1|0|" + all + "|0|0");
        Assert.Equal(100, Assert.Single(state.ClaimAll(TierOf, Default, Rng)).Shards);
    }

    [Theory]
    [InlineData("3|355|3|l1|1||0|l1:0|0|0")]
    [InlineData("3|355|3|l1|1||0|l1:1000|0|0")]
    [InlineData("3|355|3|l1|1||0|l1:x|0|0")]
    [InlineData("3|355|3|l1|1||0|l1:5|0|1000")]
    [InlineData("3|355|3|l1|1||0|l1:5|0")]
    public void BrokenPatternIsReported(string text) => Assert.False(PrizeWheelState.TryParse(text, out _));

    [Fact]
    public void TestResetsAreIndependent()
    {
        PrizeWheelState state = Load("2|355|3|m1|0|r1|300|m1|0");
        state.ForgetSpinDay();
        Assert.Equal(1, state.TurnsLeft(Noon));
        Assert.True(state.Owns("m1"));
        Assert.Equal(300, state.Shards);

        state = Load("2|355|3|m1|0|r1|300|m1|0");
        state.ForgetPrizes();
        Assert.Equal(0, state.TurnsLeft(Noon));
        Assert.False(state.Owns("m1"));
        Assert.Equal(0, state.Shards);
        Assert.Empty(state.Unclaimed);
    }

    /// <summary>Chơi như app thật và tắt app ngẫu nhiên ở mọi chỗ, trước hoặc sau từng lần ghi. Sổ riêng của test
    /// chỉ ghi lượt nào đã xuống đĩa; cây và mảnh cuối cùng phải khớp sổ.</summary>
    [Fact]
    public void KillingTheAppAnywhereNeverLosesOrDoublesAPrize()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            var random = new Random(seed);
            // Bắt đầu từ bản cũ còn hai cây chờ, trong đó một cây trùng.
            string disk = Pending("r1", "r1");
            var won = new List<string> { "r1", "r1" };
            int spent = 0;

            for (int day = 0; day < 60; day++)
            {
                // Mỗi ngày mở app tới ba lần; mỗi lần có thể bị tắt trước một lần ghi bất kỳ.
                for (int run = 0; run < 3; run++)
                {
                    bool Killed() => random.Next(3) == 0;

                    PrizeWheelState state = Load(disk);
                    if (state.ClaimAll(TierOf, Default, Rng).Count > 0)
                    {
                        if (Killed()) continue;
                        disk = state.Serialize();
                    }
                    if (Killed()) continue;

                    if (state.TrySpin(Noon.AddDays(day), Pool, random, out PrizeSpin spin))
                    {
                        if (Killed()) continue; // bốc rồi mà chưa ghi: coi như chưa quay
                        state.ClaimAll(TierOf, Default, Rng);
                        if (Killed()) continue;
                        disk = state.Serialize();
                        won.Add(spin.PrizeId);
                        if (Killed()) continue; // đĩa đang quay
                    }
                    if (!state.LastRevealed)
                    {
                        state.MarkRevealed();
                        if (Killed()) continue;
                        disk = state.Serialize();
                    }
                    string wish = Pool[random.Next(1, 5)][0];
                    PrizeTier tier = TierOf(wish)!.Value;
                    if (state.TryExchange(wish, tier, Default(wish), Rng))
                    {
                        if (Killed()) continue;
                        disk = state.Serialize();
                        // Ghi vào sổ như một món mua, đứng đúng thứ tự so với các lượt trúng.
                        won.Add("mua:" + wish);
                        spent += PrizeWheelRules.ShardPrice(tier);
                    }
                    string scrap = Pool[4][random.Next(5)];
                    List<int> codes = state.Patterns(scrap);
                    if (codes.Count > 0 && state.TryDismantle(scrap, codes[random.Next(codes.Count)], PrizeTier.Legend))
                    {
                        if (Killed()) continue;
                        disk = state.Serialize();
                        won.Add("tách:" + scrap);
                    }
                }
            }

            PrizeWheelState final = Load(disk);
            final.ClaimAll(TierOf, Default, Rng);
            var have = new HashSet<string> { "c1" };
            int earned = 0;
            var legends = new Dictionary<string, int>();
            foreach (string entry in won)
            {
                string id = entry.Substring(entry.IndexOf(':') + 1);
                if (TierOf(id) == PrizeTier.Legend)
                {
                    have.Add(id);
                    bool scrapped = entry.StartsWith("tách:");
                    legends[id] = legends.GetValueOrDefault(id) + (scrapped ? -1 : 1);
                    if (scrapped) earned += 100;
                }
                else if (entry.StartsWith("mua:")) Assert.True(have.Add(entry.Substring(4)));
                else if (!have.Add(entry)) earned += PrizeWheelRules.DuplicateShards(TierOf(entry)!.Value);
            }
            Assert.Equal(earned - spent, final.Shards);
            foreach (string id in Pool.SelectMany(p => p)) Assert.Equal(have.Contains(id) && id != "c1", final.Owns(id));
            foreach (string id in Pool[4]) Assert.Equal(legends.GetValueOrDefault(id), final.Patterns(id).Distinct().Count());
            Assert.Empty(final.Unclaimed);
        }
    }
}
