using System;
using System.Collections.Generic;
using System.Linq;
using Carom.Core;
using Xunit;

/// <summary>Vòng quay thưởng (task 63): tỉ lệ, lượt mỗi ngày, lưu và đọc lại, đĩa dừng đúng ô.</summary>
public class PrizeWheelTests
{
    private static readonly string[][] Pool =
    {
        new[] { "c1" }, new[] { "r1", "r2" }, new[] { "e1", "e2" }, new[] { "m1", "m2", "m3" }, new[] { "l1", "l2", "l3", "l4", "l5" }
    };

    // 22/12/2026 12:00 giờ Việt Nam.
    private static readonly DateTime Noon = new DateTime(2026, 12, 22, 5, 0, 0, DateTimeKind.Utc);

    private static PrizeWheelState Reload(PrizeWheelState state)
    {
        Assert.True(PrizeWheelState.TryParse(state.Serialize(), out PrizeWheelState loaded));
        return loaded;
    }

    private static PrizeWheelState SpunAt(DateTime utc)
    {
        var state = new PrizeWheelState();
        Assert.True(state.TrySpin(utc, Pool, new Random(1), out _));
        return state;
    }

    [Theory]
    [InlineData(PrizeTier.Common, 40)]
    [InlineData(PrizeTier.Rare, 30)]
    [InlineData(PrizeTier.Epic, 15)]
    [InlineData(PrizeTier.Mythic, 10)]
    [InlineData(PrizeTier.Legend, 5)]
    public void DiscShowsAgreedOdds(PrizeTier tier, double percent) =>
        Assert.Equal(percent, PrizeWheelRules.Percent(tier), 9);

    [Fact]
    public void NeighbouringSectorsDiffer()
    {
        var s = PrizeWheelRules.Sectors;
        Assert.Equal(20, s.Count);
        for (int i = 0; i < s.Count; i++) Assert.NotEqual(s[i], s[(i + 1) % s.Count]);
    }

    [Fact]
    public void ManySpinsMatchOdds()
    {
        const int spins = 400_000;
        var random = new Random(63);
        var tiers = new int[PrizeWheelRules.TierCount];
        var prizes = new Dictionary<string, int>();
        for (int i = 0; i < spins; i++)
        {
            PrizeSpin spin = PrizeWheelRules.Spin(Pool, random);
            Assert.Equal(PrizeWheelRules.Sectors[spin.Sector], spin.Tier);
            Assert.Contains(spin.PrizeId, Pool[(int)spin.Tier]);
            tiers[(int)spin.Tier]++;
            prizes[spin.PrizeId] = prizes.GetValueOrDefault(spin.PrizeId) + 1;
        }
        // Sai số cho phép 5 lần độ lệch chuẩn: đúng tỉ lệ thì gần như không bao giờ trượt.
        void Near(double p, int count) =>
            Assert.InRange(count, spins * p - 5 * Math.Sqrt(spins * p * (1 - p)), spins * p + 5 * Math.Sqrt(spins * p * (1 - p)));
        for (int t = 0; t < tiers.Length; t++)
        {
            double p = PrizeWheelRules.Percent((PrizeTier)t) / 100;
            Near(p, tiers[t]);
            foreach (string id in Pool[t]) Near(p / Pool[t].Length, prizes[id]);
        }
    }

    [Fact]
    public void EmptyTierIsRejectedAndKeepsTheTurn()
    {
        string[][] broken = Pool.Select(p => p.ToArray()).ToArray();
        broken[4] = Array.Empty<string>();
        var state = new PrizeWheelState();
        Assert.Throws<ArgumentException>(() => state.TrySpin(Noon, broken, new Random(1), out _));
        Assert.Equal(1, state.TurnsLeft(Noon));
    }

    [Fact]
    public void OneTurnPerDay()
    {
        PrizeWheelState state = SpunAt(Noon);
        Assert.Equal(0, state.TurnsLeft(Noon));
        string before = state.Serialize();
        Assert.False(state.TrySpin(Noon.AddHours(1), Pool, new Random(2), out _));
        Assert.Equal(before, state.Serialize());
        Assert.Equal(TimeSpan.FromHours(12), state.UntilNextTurn(Noon));
    }

    [Fact]
    public void NewTurnAtMidnightVietnam()
    {
        PrizeWheelState state = SpunAt(Noon);
        var midnight = new DateTime(2026, 12, 22, 17, 0, 0, DateTimeKind.Utc);
        Assert.Equal(0, state.TurnsLeft(midnight.AddSeconds(-1)));
        Assert.Equal(TimeSpan.FromSeconds(1), state.UntilNextTurn(midnight.AddSeconds(-1)));
        Assert.Equal(1, state.TurnsLeft(midnight));
        Assert.Equal(TimeSpan.Zero, state.UntilNextTurn(midnight));
    }

    [Fact]
    public void SkippedDaysDoNotStack()
    {
        PrizeWheelState state = SpunAt(Noon);
        DateTime later = Noon.AddDays(5);
        Assert.Equal(1, state.TurnsLeft(later));
        Assert.True(state.TrySpin(later, Pool, new Random(3), out _));
        Assert.Equal(0, state.TurnsLeft(later));
    }

    [Fact]
    public void ReopeningAppGivesNoTurn()
    {
        PrizeWheelState state = Reload(Reload(SpunAt(Noon)));
        Assert.Equal(0, state.TurnsLeft(Noon.AddMinutes(1)));
    }

    [Fact]
    public void TurningClockBackGivesNoTurn()
    {
        PrizeWheelState state = Reload(SpunAt(Noon));
        foreach (int days in new[] { 1, 30, 400, 4000 }) Assert.Equal(0, state.TurnsLeft(Noon.AddDays(-days)));
    }

    [Fact]
    public void TurningClockForwardOnlyBorrowsLaterTurns()
    {
        // Mỗi ngày thật đều thử tua tới 3 ngày rồi trả lại: tổng lượt không nhiều hơn số ngày cộng phần mượn.
        var state = new PrizeWheelState();
        int spins = 0;
        for (int day = 0; day < 30; day++)
            foreach (int ahead in new[] { 0, 1, 2, 3, 0 })
                if (state.TrySpin(Noon.AddDays(day + ahead), Pool, new Random(day), out _)) spins++;
        Assert.Equal(33, spins);
    }

    [Fact]
    public void ClockBeforeEpochStillGivesOnlyOneTurn()
    {
        var old = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        PrizeWheelState state = SpunAt(old);
        Assert.Equal(0, state.TurnsLeft(old.AddDays(10)));
        Assert.Equal(1, state.TurnsLeft(Noon));
    }

    [Fact]
    public void ResultIsStoredBeforeReveal()
    {
        var state = new PrizeWheelState();
        Assert.True(state.TrySpin(Noon, Pool, new Random(5), out PrizeSpin spin));
        PrizeWheelState loaded = Reload(state); // tắt app lúc đĩa đang quay
        Assert.False(loaded.LastRevealed);
        Assert.Equal(spin.Sector, loaded.LastSector);
        Assert.Equal(spin.PrizeId, loaded.LastPrizeId);
        Assert.Equal(new[] { spin.PrizeId }, loaded.Unclaimed);
        loaded.MarkRevealed();
        Assert.True(Reload(loaded).LastRevealed);
    }

    [Fact]
    public void UnclaimedPrizesKeepDuplicatesUntilClaimed()
    {
        string[][] one = { new[] { "x-1" }, new[] { "x-1" }, new[] { "x-1" }, new[] { "x-1" }, new[] { "x-1" } };
        var state = new PrizeWheelState();
        for (int d = 0; d < 3; d++) Assert.True(state.TrySpin(Noon.AddDays(d), one, new Random(d), out _));
        Assert.Equal(3, Reload(state).Unclaimed.Count);
    }

    [Theory]
    [InlineData("rac")]
    [InlineData("2|1|1|a|1|")]
    [InlineData("1|x|1|a|1|")]
    [InlineData("1|5|20|a|1|")]
    [InlineData("1|5|3|a|1")]
    [InlineData("2|5|3|a|1||x||0")]
    [InlineData("2|5|3|a|1||-5||0")]
    [InlineData("2|5|3|a|1||99999999999||0")]
    [InlineData("2|5|3|a|1||10|r1")]
    [InlineData("3|5|3|a|1||10|r1|0")]
    public void BrokenSaveIsReported(string text) => Assert.False(PrizeWheelState.TryParse(text, out _));

    [Fact]
    public void EmptySaveIsNewPlayer()
    {
        Assert.True(PrizeWheelState.TryParse("", out PrizeWheelState state));
        Assert.Equal(1, state.TurnsLeft(Noon));
        Assert.True(state.LastRevealed);
    }

    [Fact]
    public void DiscStopsOnChosenSector()
    {
        double angle = 0;
        for (int sector = 0; sector < 20; sector++)
            foreach (double offset in new[] { -9.0, -5, 0, 3.3, 5, 9 })
            {
                double stop = PrizeWheelMotion.StopAngle(angle, sector, offset, 5);
                Assert.Equal(sector, PrizeWheelMotion.SectorAt(stop));
                Assert.InRange(angle - stop, 5 * 360 - 1e-9, 6 * 360 + 1e-9);
                angle = stop;
            }
    }

    [Fact]
    public void ProgressRunsForwardAndSlowsDown()
    {
        Assert.Equal(0, PrizeWheelMotion.Progress(0));
        Assert.Equal(1, PrizeWheelMotion.Progress(1));
        double last = 0, lastStep = double.MaxValue;
        for (int i = 1; i <= 1000; i++)
        {
            double p = PrizeWheelMotion.Progress(i / 1000.0), step = p - last;
            Assert.True(step >= 0);
            if (i > 82) Assert.True(step <= lastStep + 1e-12);
            last = p; lastStep = step;
        }
        Assert.InRange(lastStep, 0, 1e-6);
    }
}
