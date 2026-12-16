using System;
using System.Linq;
using Carom.Core;
using Carom.Shared;
using Xunit;

public class CushionCollisionTests
{
    private const double R = TableSpec.BallRadius;
    private const double Degree = Math.PI / 180;

    private readonly PhysicsParams physics = new PhysicsParams();

    [Fact]
    public void Do_bo_mep_bang_khop_khoang_cach_cham_cua_model()
    {
        double sin = physics.CushionNormalSin();
        double distance = (R + physics.cushionNoseRadius) * Math.Sqrt(1 - sin * sin) - physics.cushionNoseRadius;

        Assert.Equal(TableSpec.CushionContactDistance, distance, 6);
    }

    /// <summary>
    /// So với bản viết riêng bằng Python theo phương trình của Mathavan (2010), chia 200.000 bước.
    /// Bi 2 m/s lao vào băng trên. roll = 1 là bi đang lăn; side là ép phê theo bán kính bi.
    /// Cột sau: vận tốc dọc băng, vào băng, và ba xoáy nhân bán kính theo trục của bài gốc.
    /// </summary>
    [Theory]
    [InlineData(0, 0, 0, 0, -1.6883, -0.3036, 0, 0)]
    [InlineData(0, 0, 1, 0, -1.7205, -0.3094, 0, 0)]
    [InlineData(45, 0, 1, 0.9426, -1.2720, -0.2432, 1.2002, 1.1613)]
    [InlineData(45, 0.5, 1, 1.6380, -1.2299, -0.2212, 1.5222, 1.9435)]
    [InlineData(45, -0.5, 1, 0.7760, -1.2681, -0.7201, 1.1010, -0.9086)]
    [InlineData(30, 0.3, -0.5, 1.0297, -1.4979, -0.2694, -0.0251, 1.0422)]
    public void Khop_cong_thuc_Mathavan(double incoming, double side, double roll, double vx, double vy, double wx, double wy, double wz)
    {
        physics.cushionRestitution = 0.9;
        physics.cushionFriction = 0.25;
        physics.slidingFriction = 0.2;
        Vec3 velocity = Angles.ToDirection((90 - incoming) * Degree) * 2;
        var ball = new BallState
        {
            velocity = velocity,
            spin = BallMotion.RollingSpin(velocity, R) * roll + new Vec3(0, -side * 5 * 2 / (2 * R), 0)
        };
        double strength = CushionCollision.Resolve(ref ball, CushionId.Top, physics);

        // Chia thô để chạy nhanh nên lệch tới 2% tốc độ bi.
        const double tolerance = 0.04;
        Assert.Equal(velocity.z, strength, 9);
        Assert.Equal(0, ball.velocity.y);
        Assert.Equal(vx, ball.velocity.x, tolerance);
        Assert.Equal(vy, ball.velocity.z, tolerance);
        Assert.Equal(wx, -ball.spin.x * R, tolerance);
        Assert.Equal(wy, -ball.spin.z * R, tolerance);
        Assert.Equal(wz, -ball.spin.y * R, tolerance);
    }

    [Fact]
    public void Bi_dang_lan_cham_bang_khong_bi_nhieu_lam_tron()
    {
        // Bi lăn có độ trượt trên vải gần bằng 0; hướng ma sát không được lấy từ nhiễu.
        Vec3 velocity = Angles.ToDirection(0.7) * 2;
        BallState Hit(double noise)
        {
            var ball = new BallState { velocity = velocity + new Vec3(noise, 0, -noise), spin = BallMotion.RollingSpin(velocity, R) };
            CushionCollision.Resolve(ref ball, CushionId.Top, physics);
            return ball;
        }

        BallState plain = Hit(0);
        foreach (double noise in new[] { 1e-15, -1e-15, 1e-13, -1e-13 })
        {
            BallState noisy = Hit(noise);
            Assert.True((plain.velocity - noisy.velocity).Length() < 1e-9);
            Assert.True((plain.spin - noisy.spin).Length() * R < 1e-9);
        }
    }

    [Fact]
    public void Bon_bang_nay_giong_nhau()
    {
        // Cùng một cú so với băng, xoay theo từng băng thì kết quả cũng phải xoay theo.
        Vec3[] results = new[] { (CushionId.Right, 0.0), (CushionId.Top, 90.0), (CushionId.Left, 180.0), (CushionId.Bottom, 270.0) }
            .Select(c =>
            {
                double turn = c.Item2 * Degree;
                Vec3 velocity = Angles.ToDirection(turn + 0.6) * 2;
                var ball = new BallState { velocity = velocity, spin = BallMotion.RollingSpin(velocity, R) + new Vec3(0, 40, 0) };
                CushionCollision.Resolve(ref ball, c.Item1, physics);
                return new Vec3(VecMath.Dot(ball.velocity, Angles.ToDirection(turn)),
                    VecMath.Dot(ball.velocity, Angles.ToDirection(turn + Math.PI / 2)), ball.spin.y);
            }).ToArray();

        Assert.All(results, r => Assert.True((r - results[0]).Length() < TableSpec.PhysicsEpsilon));
    }

    [Fact]
    public void Nang_luong_khong_tang()
    {
        var random = new Random(1);
        double Next(double max) => (random.NextDouble() * 2 - 1) * max;
        for (int i = 0; i < 1000; i++)
        {
            var ball = new BallState
            {
                velocity = new Vec3(0.1 + random.NextDouble() * 6, 0, Next(6)),
                spin = new Vec3(Next(200), Next(200), Next(200))
            };
            double energy = Energy(ball);
            CushionCollision.Resolve(ref ball, CushionId.Right, physics);

            Assert.True(ball.velocity.x < 0);
            Assert.True(Energy(ball) <= energy + TableSpec.PhysicsEpsilon);
        }
    }

    [Theory]
    [InlineData(20, 5)]
    [InlineData(45, 0.5)]
    public void Ep_phe_thuan_mo_goc_ep_phe_nguoc_thu_goc(double incoming, double least)
    {
        double reverse = OutgoingAngle(incoming, -0.5);
        double none = OutgoingAngle(incoming, 0);
        double running = OutgoingAngle(incoming, 0.5);

        Assert.True(reverse + least < none, $"ngược {reverse}, không {none}");
        Assert.True(none + least < running, $"không {none}, thuận {running}");
    }

    [Fact]
    public void Nay_3_bang_ly_tuong_nhu_guong()
    {
        // Băng thấp ngang tâm bi, không ma sát, không mất lực: góc ra bằng góc tới.
        physics.cushionNoseHeight = R;
        physics.cushionRestitution = 1;
        physics.cushionFriction = 0;
        physics.slidingFriction = 1e-9;
        double x = physics.maxBallX;
        double z = physics.maxBallZ;
        Simulator simulator = Alone(new Vec3(0, 0, 0), new Vec3(x, 0, z / 2), new Vec3());
        while (simulator.collisions.Count < 3) simulator.Step();

        ShotCollision[] hits = simulator.collisions.ToArray();
        Assert.Equal(new[] { CushionId.Right, CushionId.Top, CushionId.Left }, hits.Select(h => h.cushion));
        AssertNear(new Vec3(x, 0, z / 2), hits[0].position);
        AssertNear(new Vec3(0, 0, z), hits[1].position);
        AssertNear(new Vec3(-x, 0, z / 2), hits[2].position);
        Assert.All(hits, h => Assert.Equal(CollisionKind.Cushion, h.kind));
        Assert.Equal(new[] { 1.0, 2.0, 3.0 }, hits.Select(h => Math.Round(h.time, 6)));
    }

    [Fact]
    public void Nay_3_bang_that_cham_dan_va_dung_trong_ban()
    {
        // Cú vòng bàn quen thuộc: băng dài, băng ngắn, băng dài.
        Vec3 velocity = Angles.ToDirection(40 * Degree) * 3.5;
        Simulator simulator = Alone(new Vec3(-0.9, 0, -0.5), velocity, BallMotion.RollingSpin(velocity, R));
        simulator.Run();

        ShotCollision[] hits = simulator.collisions.ToArray();
        Assert.True(hits.Length >= 3, $"chỉ chạm {hits.Length} băng");
        Assert.Equal(new[] { CushionId.Top, CushionId.Right, CushionId.Bottom }, hits.Take(3).Select(h => h.cushion));
        Vec3 end = simulator.balls[0].position;
        Assert.True(Math.Abs(end.x) < physics.maxBallX && Math.Abs(end.z) < physics.maxBallZ);
    }

    [Fact]
    public void Bi_tro_ti_vao_bang_khong_lam_treo()
    {
        var spin = new Vec3(0, 0, -200);
        Simulator simulator = Alone(new Vec3(physics.maxBallX, 0, 0), new Vec3(), spin);
        simulator.Run();

        Assert.InRange(simulator.balls[0].position.x, physics.maxBallX - 0.1, physics.maxBallX);
    }

    [Fact]
    public void Bi_vao_goc_ban_van_nay_ra()
    {
        Simulator simulator = Alone(new Vec3(physics.maxBallX - 0.2, 0, physics.maxBallZ - 0.2), new Vec3(3, 0, 3), new Vec3());
        simulator.Run();

        // Chạm hai băng gần như cùng lúc, băng nào trước cũng được.
        Assert.Equal(new[] { CushionId.Top, CushionId.Right }, simulator.collisions.Take(2).Select(h => h.cushion).OrderBy(c => c));
        Assert.True(simulator.balls[0].position.x < physics.maxBallX - 0.2);
    }

    [Fact]
    public void Cu_ngau_nhien_luon_dung_khong_xuyen_bang_khong_xuyen_bi()
    {
        var random = new Random(1);
        double Next(double max) => (random.NextDouble() * 2 - 1) * max;
        Vec3 Position() => new Vec3(Next(physics.maxBallX), 0, Next(physics.maxBallZ));
        int mostSteps = 0;
        for (int i = 0; i < 5000; i++)
        {
            var layout = new BallLayout(Position(), Position(), Position());
            if (!layout.IsValid()) continue;

            Vec3 velocity = Angles.ToDirection(Next(Math.PI)) * (random.NextDouble() * TableSpec.MaxSpeed);
            var white = new BallState { position = layout.white, velocity = velocity, spin = new Vec3(Next(150), Next(150), Next(150)) };
            var simulator = new Simulator(white, new BallState { position = layout.yellow }, new BallState { position = layout.red }, physics);
            int steps = 0;
            do
            {
                for (int a = 0; a < 3; a++)
                {
                    Vec3 p = simulator.balls[a].position;
                    Assert.True(Math.Abs(p.x) < physics.maxBallX + 1e-9 && Math.Abs(p.z) < physics.maxBallZ + 1e-9, $"Cú {i}: bi ra ngoài băng");
                    for (int b = a + 1; b < 3; b++)
                    {
                        Assert.True((p - simulator.balls[b].position).Length() > 2 * R - 1e-9, $"Cú {i}: hai bi chồng lên nhau");
                    }
                }

                Assert.True(++steps < 5000, $"Cú {i}: bị treo");
            } while (simulator.Step());

            mostSteps = Math.Max(mostSteps, steps);
        }

        Assert.True(mostSteps < 2000, $"Cú nhiều bước nhất: {mostSteps}");
    }

    /// <summary>Góc ra so với pháp tuyến băng (độ) của bi đang lăn, sau khi hết trượt. side dương là thuận.</summary>
    private double OutgoingAngle(double incoming, double side)
    {
        // Lao vào băng trên, chếch về +x. Ép phê thuận ở hướng này là ép phê phải, xoáy y âm.
        Vec3 velocity = Angles.ToDirection((90 - incoming) * Degree) * 2;
        var ball = new BallState
        {
            velocity = velocity,
            spin = BallMotion.RollingSpin(velocity, R) + new Vec3(0, -side * 5 * 2 / (2 * R), 0)
        };
        CushionCollision.Resolve(ref ball, CushionId.Top, physics);
        var motion = new BallMotion(ball, physics);
        Vec3 rolling = motion.At(motion.duration).velocity;
        return Math.Atan2(rolling.x, -rolling.z) / Degree;
    }

    /// <summary>Chỉ bi trắng chạy; hai bi kia để ngoài bàn.</summary>
    private Simulator Alone(Vec3 position, Vec3 velocity, Vec3 spin)
    {
        var white = new BallState { position = position, velocity = velocity, spin = spin };
        return new Simulator(white, new BallState { position = new Vec3(50, 0, 0) }, new BallState { position = new Vec3(60, 0, 0) }, physics);
    }

    private static void AssertNear(Vec3 expected, Vec3 actual)
    {
        Assert.True((expected - actual).Length() < TableSpec.PhysicsEpsilon, $"cần ({expected.x}, {expected.z}), được ({actual.x}, {actual.z})");
    }

    private static double Energy(BallState s)
    {
        return VecMath.Dot(s.velocity, s.velocity) / 2 + VecMath.Dot(s.spin, s.spin) * R * R / 5;
    }
}
