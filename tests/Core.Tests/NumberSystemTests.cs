using System;
using System.Linq;
using Carom.Core;
using Carom.Shared;
using Xunit;

/// <summary>Bảng số của các bộ (task 73) còn đúng với vật lý hiện tại. Hỏng vì đổi vật lý thì chạy lại
/// tools/NumberSystems rồi sửa bảng bù và docs/bo-so.md.</summary>
public class NumberSystemTests
{
    private static NumberSystem Find(string id) =>
        NumberCatalog.All.Single(s => s.id == id);

    /// <summary>Đường mẫu: điểm đánh tính theo bảng đã bù phải đưa bi tới điểm trúng, lệch không quá 0,15 nút.</summary>
    [Theory]
    [InlineData("bo-50", 40, 20, 20)]
    [InlineData("bo-50", 45, 25, 20)]
    [InlineData("bo-50", 50, 20, 31.5)]
    [InlineData("bo-50", 50, 30, 20)]
    [InlineData("bo-50", 50, 40, 6)]
    [InlineData("bo-50", 60, 20, 40)]
    [InlineData("bo-50", 60, 35, 23)]
    [InlineData("bo-50", 70, 30, 40)]
    [InlineData("chia-doi", 4, 1, 4)]
    [InlineData("chia-doi", 5, 2, 3)]
    [InlineData("chia-doi", 6, 1.5, 5)]
    [InlineData("chia-doi", 6, 3, 2)]
    [InlineData("chia-doi", 7, 0.5, 8)]
    [InlineData("0-3-6", 2, 5, -3)]
    [InlineData("0-3-6", 4, 2, 2)]
    [InlineData("0-3-6", 5, 4, 1)]
    [InlineData("0-3-6", 6, 2, 4)]
    [InlineData("0-3-6", 8, 6, 1.5)]
    [InlineData("tuzul", 5, 5, 11)]
    [InlineData("tuzul", 10, 10, 10.5)]
    [InlineData("tuzul", 15, 7.5, 19)]
    [InlineData("tuzul", 20, 12.5, 16.5)]
    [InlineData("tuzul", 25, 10, 24)]
    [InlineData("plus", 20, 60, 44)]
    [InlineData("plus", 30, 60, 30)]
    [InlineData("plus", 40, 65, 25)]
    [InlineData("plus", 45, 70, 25)]
    [InlineData("a-bang-ngan-dai", 2, 4, 9.2)]
    [InlineData("a-bang-ngan-dai", 2.5, 3.5, 10.25)]
    [InlineData("a-bang-ngan-dai", 3, 3, 10.5)]
    [InlineData("a-bang-3-dai", 1, 4, 2)]
    [InlineData("a-bang-3-dai", 2, 5, 3)]
    [InlineData("a-bang-3-dai", 1, 7, 3)]
    [InlineData("cup-be", 5, 5.5, 27.25)]
    [InlineData("cup-be", 6, 6, 35.7)]
    [InlineData("cup-be", 7, 6, 41.65)]
    [InlineData("cup-be-nghich", 6, 6, 30.7)]
    [InlineData("cup-be-nghich", 7, 5.5, 34.15)]
    [InlineData("dao", 4, 10, 37)]
    [InlineData("dao", 6, 7.5, 41)]
    [InlineData("dao", 8, 15, 102)]
    [InlineData("bo-50-bang-4", 50, 30, 24)]
    [InlineData("bo-50-bang-4", 60, 35, 32)]
    [InlineData("bo-50-bang-4", 70, 40, 39)]
    [InlineData("lang-5-bang", 45, 35, 9)]
    [InlineData("lang-5-bang", 50, 30, 20)]
    [InlineData("lang-5-bang", 60, 35, 28)]
    [InlineData("lang-5-bang", 70, 40, 35)]
    public void Duong_mau_toi_dung_diem_trung(string id, double start, double arrive, double aim)
    {
        NumberSystem system = Find(id);
        Assert.Equal(aim, system.gameAim(start, arrive), 9);
        // NodesOff đo theo chỗ trên băng, vì băng 4 và 5 có 15–20 số mỗi nút.
        Assert.InRange(system.NodesOff(NumberRunner.Arrival(system, start, aim, system.stroke), arrive), 0, 0.15);
    }

    /// <summary>Kiểm ở các điểm nằm giữa những điểm đã dùng để lập bảng bù.</summary>
    [Theory]
    [InlineData("bo-50", 0.1, 0.2)]
    [InlineData("chia-doi", 0.1, 0.2)]
    [InlineData("0-3-6", 0.1, 0.2)]
    [InlineData("tuzul", 0.05, 0.1)]
    [InlineData("plus", 0.12, 0.2)]
    [InlineData("a-bang-ngan-dai", 0.12, 0.2)]
    [InlineData("a-bang-3-dai", 0.05, 0.1)]
    [InlineData("cup-be", 0.1, 0.2)]
    [InlineData("cup-be-nghich", 0.1, 0.2)]
    [InlineData("dao", 0.05, 0.1)]
    [InlineData("bo-50-bang-4", 0.1, 0.27)]
    [InlineData("lang-5-bang", 0.1, 0.2)]
    public void Bang_bu_dung_ca_o_diem_moi(string id, double maxRms, double maxWorst)
    {
        NumberSystem s = Find(id);
        double[] Between(double min, double max, double step) =>
            Enumerable.Range(0, (int)Math.Round((max - min) / step)).Select(i => min + (i + 0.5) * step).ToArray();
        foreach (double along in new[] { 0.05, 0.3 })
        {
            Deviation off = Deviation.Measure(s, s.gameAim, Between(s.startMin, s.startMax, s.startStep), Between(s.arriveMin, s.arriveMax, s.arriveStep), along, s.stroke);
            Assert.True(off.shots >= 10 && off.missed == 0 && off.rms < maxRms && off.worst < maxWorst, off.ToString());
        }
    }

    [Fact]
    public void Ep_phe_doi_diem_trung_cua_ba_bang_con()
    {
        // Ngắm nửa số nút: ép 0,15 về khoảng nửa nút, 0,30 về một nút, dù bi đứng ở đâu.
        NumberSystem half = NumberCatalog.Half;
        foreach (double start in new double[] { 2, 3, 4, 5, 6, 7 })
        {
            Assert.InRange(NumberRunner.Arrival(half, start, start, new Stroke(3, 0.15, 0.2)), 0.45, 0.65);
            Assert.InRange(NumberRunner.Arrival(half, start, start, half.stroke), 0.9, 1.1);
        }
    }

    [Fact]
    public void A_bang_3_dai_danh_vuong_goc()
    {
        // 4,5 m/s, ngắm thẳng nút đối diện: ép 0,30 về 3 nút, 0,45 về 4 nút.
        foreach (double start in new double[] { 1, 2, 3 })
        {
            Assert.InRange(NumberRunner.Arrival(NumberCatalog.ThreeLong, start, start, new Stroke(4.5, 0.30, 0.2)) - start, 2.85, 3.15);
            Assert.InRange(NumberRunner.Arrival(NumberCatalog.ThreeLong, start, start, new Stroke(4.5, 0.45, 0.2)) - start, 3.9, 4.25);
        }
    }

    [Fact]
    public void Lang_du_5_bang_tu_2_met_moi_giay()
    {
        NumberSystem s = NumberCatalog.FiftyFifth;
        foreach (double start in new double[] { 40, 50, 60, 70 })
            foreach (double arrive in new double[] { 25, 35 })
            {
                Assert.True(NumberRunner.Shoot(s, start, s.gameAim(start, arrive), new Stroke(2, 0.3, 0.2)).cushions.Count >= 5);
                Assert.True(NumberRunner.Shoot(s, start, s.gameAim(start, arrive), new Stroke(1.5, 0.3, 0.2)).cushions.Count < 5);
            }
    }

    [Fact]
    public void Ep_nghich_lam_bi_bat_thang_ra()
    {
        // Băng ngắn: 1, 2, 3 ép khử góc 1,1; 2,5; 3 nút. Băng dài: 0,6; 1,25; 1,55 nút.
        foreach ((bool longRail, double reverse, double nodes) in new[] { (false, 0.15, 1.15), (false, 0.3, 2.45), (false, 0.45, 3.0), (true, 0.15, 0.6), (true, 0.3, 1.25), (true, 0.45, 1.55) })
            Assert.InRange(OneRail.StraightOut(longRail, reverse), nodes - 0.1, nodes + 0.1);
    }

    /// <summary>Băng non, băng già: các bộ cần bù lực thì bảng bù giữ độ lệch dưới 0,2 nút, bộ khác thì không cần bù.</summary>
    [Theory]
    [InlineData("bo-50", 2.5, 4)]
    [InlineData("chia-doi", 2.5, 4)]
    [InlineData("0-3-6", 2.5, 4)]
    [InlineData("tuzul", 2.5, 4)]
    [InlineData("plus", 2.5, 4)]
    [InlineData("bo-50-bang-4", 2.5, 4)]
    [InlineData("lang-5-bang", 2.5, 4)]
    [InlineData("a-bang-ngan-dai", 2.5, 4.5)]
    [InlineData("cup-be", 3, 4.5)]
    [InlineData("cup-be-nghich", 3, 4.5)]
    [InlineData("dao", 2.5, 4.5)]
    [InlineData("a-bang-3-dai", 3.5, 6)]
    public void Bang_bu_luc(string id, double soft, double hard)
    {
        NumberSystem s = Find(id);
        double[] Five(double min, double max) => Enumerable.Range(0, 5).Select(i => min + i * (max - min) / 4).ToArray();
        foreach (double speed in new[] { soft, hard })
        {
            Deviation off = Deviation.Measure(s, (a, b) => NumberCatalog.AimAtSpeed(s, a, b, speed), Five(s.startMin, s.startMax), Five(s.arriveMin, s.arriveMax), 0.15, new Stroke(speed, s.stroke.side, s.stroke.top));
            Assert.True(off.missed == 0 && off.rms < 0.2, speed + ": " + off);
        }
    }

    [Fact]
    public void Cup_gay_co_bi_cadre_ve_gan_so_2()
    {
        // Ép phê = cadre + trúng − góc. Quanh điểm trúng 2 công thức đúng trong khoảng 0,3 nút.
        foreach (double cadre in new[] { 3.5, 4 })
            foreach (double angle in new double[] { 3, 4, 5 })
                Assert.InRange(BrokenCut.Arrival(cadre, angle, BrokenCut.Spin(cadre, angle, 2), 0.1), 1.7, 2.3);
    }

    [Fact]
    public void Bai_hoc_doc_ra_dung_so_cua_bang()
    {
        // Số đọc theo cách của bài học (LessonNumbers) phải trùng số dùng để đo.
        foreach ((NumberSystem s, double start, double aim) in new[] { (NumberCatalog.Fifty, 40.0, 20.0), (NumberCatalog.Fifty, 50, 20), (NumberCatalog.Half, 5, 3), (NumberCatalog.ZeroThreeSix, 6, 4),
            (NumberCatalog.Tuzul, 15, 20), (NumberCatalog.Plus, 30, 30), (NumberCatalog.ShortLong, 3, 10), (NumberCatalog.ThreeLong, 1, 3), (NumberCatalog.LongLongShort, 7, 41) })
        {
            Vec3 from = NumberRunner.Point(s.StartAt(start), AimLine.Diamond), to = NumberRunner.Point(s.AimAt(aim), AimLine.Diamond);
            Vec3 cue = NumberRunner.Place(from, to, 0.15);
            double angle = Math.Atan2(to.z - from.z, to.x - from.x);
            Assert.Equal(start, LessonNumbers.Behind(s.start, cue, angle), 6);
            Assert.Equal(aim, LessonNumbers.Ahead(s.aim, cue, angle), 6);
        }
    }

    [Fact]
    public void Chay_mot_bi_giong_chay_ca_ban()
    {
        // Công cụ chạy bi cái một mình; ShotSimulator với hai bi đứng ngoài đường bi phải cho cùng chỗ chạm băng.
        NumberSystem s = NumberCatalog.Fifty;
        Vec3 from = NumberRunner.Point(s.StartAt(40), AimLine.Diamond), to = NumberRunner.Point(s.AimAt(20), AimLine.Diamond);
        Vec3 cue = NumberRunner.Place(from, to, 0.15);
        var shot = new Shot { cueBall = BallId.White, angle = Angles.Normalize(Math.Atan2(to.z - from.z, to.x - from.x)), speed = s.stroke.speed, sideSpin = s.stroke.side, topSpin = s.stroke.top };
        ShotResult full = ShotSimulator.Run(new BallLayout(cue, new Vec3(-1.3, 0, 0.6), new Vec3(-1.2, 0, 0.6)), shot, false);
        CueRun alone = NumberRunner.Shoot(s, 40, 20, s.stroke);
        for (int i = 0; i < 3; i++) Assert.Equal(alone.cushions[i].position.x, full.collisions[i].position.x, 9);
    }
}
