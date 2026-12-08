using System;
using Carom.Core;
using Carom.Shared;
using Xunit;

public class SimulatorTests
{
    private const double R = TableSpec.BallRadius;

    // Bàn rất rộng để chỉ thử va chạm giữa các bi.
    private readonly PhysicsParams physics = new PhysicsParams { maxBallX = 1000, maxBallZ = 1000 };

    [Fact]
    public void Tim_dung_thoi_diem_cham()
    {
        // (t − 1)(t − 2)(t − 3)(t − 4): chạm ở 1, rời ở 2.
        double[] gap = { 24, -50, 35, -10, 1 };

        Assert.Equal(1, Polynomial.FirstContact(gap, 10, 0), 12);
        Assert.Equal(double.PositiveInfinity, Polynomial.FirstContact(gap, 0.9, 0));
    }

    [Fact]
    public void Dang_cham_ma_tach_ra_thi_cho_lan_cham_sau()
    {
        // t(2 − t)
        Assert.Equal(2, Polynomial.FirstContact(new double[] { 0, 2, -1 }, 10, 0), 12);
        Assert.Equal(0, Polynomial.FirstContact(new double[] { 0, -2, 1 }, 10, 0));
    }

    [Theory]
    [InlineData(0.999999, true)]
    [InlineData(1.000001, false)]
    public void Bi_nhanh_cham_rat_mong_van_bat_duoc(double offset, bool hit)
    {
        var red = new Vec3(1.5, 0, 2 * R * offset);
        var simulator = Simulate(new Vec3(6, 0, 0), new Vec3(-5, 0, 0), red);
        simulator.Run();

        Assert.Equal(hit ? 1 : 0, simulator.collisions.Count);
    }

    [Fact]
    public void Ghi_lai_va_cham_dung_thoi_gian_vi_tri_va_do_manh()
    {
        // Bi đang lăn, cách điểm chạm đúng 0.5 m.
        var velocity = new Vec3(1, 0, 0);
        var white = new BallState { velocity = velocity, spin = BallMotion.RollingSpin(velocity, R) };
        var simulator = new Simulator(white, At(-5, 0), At(0.5 + 2 * R, 0), physics);
        simulator.Run();

        double friction = physics.rollingFriction * physics.gravity;
        double speed = Math.Sqrt(1 - 2 * friction * 0.5);
        ShotCollision collision = simulator.collisions[0];
        Assert.Equal((1 - speed) / friction, collision.time, 6);
        Assert.Equal(BallId.White, collision.ball);
        Assert.Equal(CollisionKind.Ball, collision.kind);
        Assert.Equal(BallId.Red, collision.otherBall);
        Assert.Equal(0.5, collision.position.x, 6);
        Assert.Equal(speed, collision.strength, 6);
    }

    [Fact]
    public void Bi_dinh_nhau_truyen_luc_qua_bi_giua()
    {
        var simulator = Simulate(new Vec3(2, 0, 0), new Vec3(0.5, 0, 0), new Vec3(0.5 + 2 * R, 0, 0));
        simulator.Run();

        Assert.True(simulator.balls[2].position.x > simulator.balls[1].position.x + 2 * R);
        Assert.True(simulator.balls[2].position.x > 1);
    }

    [Fact]
    public void Bi_tro_ti_vao_bi_dinh_khong_lam_treo()
    {
        // Bi trắng gần như đứng yên, xoáy trô mạnh, dính sẵn bi đỏ.
        var white = new BallState { velocity = new Vec3(0.01, 0, 0), spin = new Vec3(0, 0, -200) };
        var simulator = new Simulator(white, At(-5, 0), At(2 * R, 0), physics);
        simulator.Run();

        Assert.True(simulator.balls[2].position.x > 0.1);
    }

    [Fact]
    public void Cu_ngau_nhien_luon_dung_va_bi_khong_chong_len_nhau()
    {
        var random = new Random(1);
        double Next(double max) => (random.NextDouble() * 2 - 1) * max;
        int hits = 0;
        for (int i = 0; i < 5000; i++)
        {
            var layout = new BallLayout(new Vec3(Next(0.3), 0, Next(0.3)), new Vec3(Next(0.3), 0, Next(0.3)), new Vec3(Next(0.3), 0, Next(0.3)));
            if (!layout.IsValid()) continue;

            var white = new BallState
            {
                position = layout.white,
                velocity = new Vec3(Next(4), 0, Next(4)),
                spin = new Vec3(Next(200), Next(200), Next(200))
            };
            var simulator = new Simulator(white, At(layout.yellow.x, layout.yellow.z), At(layout.red.x, layout.red.z), physics);
            do
            {
                for (int a = 0; a < 3; a++)
                {
                    for (int b = a + 1; b < 3; b++)
                    {
                        double distance = (simulator.balls[a].position - simulator.balls[b].position).Length();
                        Assert.True(distance > 2 * R - 1e-9, $"Cú {i}: hai bi chồng lên nhau {2 * R - distance} m");
                    }
                }
            } while (simulator.Step());

            hits += simulator.collisions.Count;
        }

        Assert.True(hits > 500);
    }

    private Simulator Simulate(Vec3 whiteVelocity, Vec3 yellow, Vec3 red)
    {
        return new Simulator(new BallState { velocity = whiteVelocity }, At(yellow.x, yellow.z), At(red.x, red.z), physics);
    }

    private static BallState At(double x, double z) => new BallState { position = new Vec3(x, 0, z) };
}
