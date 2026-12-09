using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Carom.Core;
using Carom.Shared;
using Xunit;

public class ShotSimulatorTests
{
    private const double R = TableSpec.BallRadius;
    private const double Degree = Math.PI / 180;

    private static readonly BallLayout Opening = new BallLayout(new Vec3(-0.71, 0, -0.1825), new Vec3(-0.71, 0, 0), new Vec3(0.71, 0, 0));

    [Fact]
    public void The_khai_cuoc_co_loi_giai()
    {
        var scored = new List<Shot>();
        for (double degrees = 3; degrees < 12; degrees += 0.25)
        {
            foreach (double side in new[] { 0, 0.2, 0.4 })
            {
                var shot = new Shot { angle = degrees * Degree, speed = 3.5, sideSpin = side, topSpin = 0.2 };
                if (ShotSimulator.Run(Opening, shot, false).scored) scored.Add(shot);
            }
        }

        Assert.NotEmpty(scored);
        ShotResult result = ShotSimulator.Run(Opening, scored[0]);
        Assert.True(result.scored);
        Assert.Equal(MissReason.None, result.missReason);
    }

    [Fact]
    public void Cung_dau_vao_cho_cung_ket_qua()
    {
        var options = new JsonSerializerOptions { IncludeFields = true };
        var shot = new Shot { angle = 0.1, speed = 4, sideSpin = 0.3, topSpin = 0.2 };
        string first = JsonSerializer.Serialize(ShotSimulator.Run(Opening, shot), options);
        ShotResult noPaths = ShotSimulator.Run(Opening, shot, false);

        Assert.Equal(first, JsonSerializer.Serialize(ShotSimulator.Run(Opening, shot), options));
        Assert.Empty(noPaths.whitePath);
        Assert.Equal(ShotSimulator.Run(Opening, shot).finalLayout, noPaths.finalLayout);
    }

    [Fact]
    public void Duong_di_cach_deu_va_ket_thuc_dung_cho_bi_dung()
    {
        ShotResult result = ShotSimulator.Run(Opening, new Shot { angle = 5.5 * Degree, speed = 3.5, sideSpin = 0.4, topSpin = 0.2 });

        foreach (BallId ball in new[] { BallId.White, BallId.Yellow, BallId.Red })
        {
            PathPoint[] path = result.GetPath(ball);
            Assert.Equal(0, path[0].time);
            Assert.Equal(Opening.Get(ball), path[0].position);
            Assert.Equal(result.finalLayout.Get(ball), path[path.Length - 1].position);
            for (int i = 0; i < path.Length - 1; i++)
            {
                Assert.Equal(i / 60.0, path[i].time, 9);
                double step = path[i + 1].time - path[i].time;
                Assert.InRange(step, 0, 1 / 60.0 + 1e-9);
                // Không bi nào nhảy xa hơn vận tốc tối đa cho phép.
                Assert.True((path[i + 1].position - path[i].position).Length() <= 3.6 * step + 1e-9);
            }
        }

        Assert.True(result.whitePath.Length > 100);
    }

    [Fact]
    public void Bi_khong_bi_cham_chi_co_mot_diem()
    {
        // Đánh ra xa hai bi kia, rất nhẹ.
        ShotResult result = ShotSimulator.Run(Opening, new Shot { angle = Math.PI, speed = 0.2 });

        Assert.Single(result.yellowPath);
        Assert.Single(result.redPath);
        Assert.Equal(MissReason.NoBallHit, result.missReason);
    }

    [Fact]
    public void Bi_lan_xoay_dung_goc_theo_quang_duong()
    {
        // Lăn về +z: quay thuận quanh +x một góc bằng quãng đường chia bán kính.
        var layout = new BallLayout(new Vec3(0, 0, -0.5), new Vec3(1, 0, 0), new Vec3(1.2, 0, 0));
        ShotResult result = ShotSimulator.Run(layout, new Shot { angle = Math.PI / 2, speed = 0.3, topSpin = 0.4 });

        Assert.Empty(result.collisions);
        foreach (PathPoint point in result.whitePath)
        {
            double half = (point.position.z + 0.5) / R / 2;
            double match = point.rotation.x * Math.Sin(half) + point.rotation.w * Math.Cos(half);
            Assert.Equal(1, Math.Abs(match), 6);
        }
    }

    [Fact]
    public void Danh_bang_bi_vang()
    {
        ShotResult result = ShotSimulator.Run(Opening, new Shot { cueBall = BallId.Yellow, angle = 0, speed = 3 });

        Assert.Equal(BallId.Yellow, result.collisions[0].ball);
        Assert.Equal(BallId.Red, result.collisions[0].otherBall);
        Assert.Equal(Opening.white, result.whitePath[0].position);
        Assert.True(result.yellowPath.Length > 1);
    }

    [Fact]
    public void Danh_noi_tiep_nhieu_cu_tu_vi_tri_dung()
    {
        // Vị trí dừng của cú trước luôn dùng được cho cú sau, kể cả khi bi dính nhau.
        var random = new Random(1);
        BallLayout layout = Opening;
        for (int i = 0; i < 2000; i++)
        {
            layout = ShotSimulator.Run(layout, new Shot
            {
                cueBall = (BallId)(i % 2),
                angle = random.NextDouble() * 2 * Math.PI,
                speed = 0.1 + random.NextDouble() * 5.9,
                sideSpin = random.NextDouble() * 0.7 - 0.35,
                topSpin = random.NextDouble() * 0.7 - 0.35
            }, i % 10 == 0).finalLayout;
        }
    }

    [Fact]
    public void Dau_vao_sai_thi_bao_loi()
    {
        var shot = new Shot { speed = 1 };
        BallLayout overlap = Opening;
        overlap.yellow = overlap.white + new Vec3(R, 0, 0);
        BallLayout outside = Opening;
        outside.red.x = 1.5;
        BallLayout notANumber = Opening;
        notANumber.red.z = double.NaN;

        Assert.Throws<ArgumentException>(() => ShotSimulator.Run(overlap, shot));
        Assert.Throws<ArgumentException>(() => ShotSimulator.Run(outside, shot));
        Assert.Throws<ArgumentException>(() => ShotSimulator.Run(notANumber, shot));
        Assert.Throws<ArgumentException>(() => ShotSimulator.Run(Opening, new Shot()));
        Assert.Throws<ArgumentException>(() => ShotSimulator.Run(Opening, new Shot { cueBall = BallId.Red, speed = 1 }));
        Assert.ThrowsAny<ArgumentException>(() => ShotSimulator.Run(Opening, new Shot { cueBall = (BallId)9, speed = 1 }));
    }
}
