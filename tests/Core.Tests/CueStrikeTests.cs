using System;
using System.Linq;
using Carom.Core;
using Carom.Shared;
using Xunit;

public class CueStrikeTests
{
    private const double R = TableSpec.BallRadius;
    private const double Degree = Math.PI / 180;

    private readonly PhysicsParams physics = new PhysicsParams();

    [Fact]
    public void Danh_giua_bi_khong_tao_xoay()
    {
        BallState ball = CueStrike.Apply(new Vec3(0.1, 0, 0.2), MakeShot(30, 2), physics);

        AssertNear(new Vec3(0.1, 0, 0.2), ball.position);
        AssertNear(Angles.ToDirection(30 * Degree) * 2, ball.velocity);
        AssertNear(new Vec3(), ball.spin);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(77)]
    [InlineData(200)]
    public void Cham_cao_0_4_ban_kinh_thi_bi_lan_ngay(double angle)
    {
        BallState ball = CueStrike.Apply(new Vec3(), MakeShot(angle, 3, top: 0.4), physics);

        Assert.Equal(MotionPhase.Rolling, new BallMotion(ball, physics).phase);
    }

    [Fact]
    public void Cham_phai_lam_bi_xoay_nguoc_kim_dong_ho_nhin_tu_tren()
    {
        // Trong Unity, y dương là thuận kim đồng hồ khi nhìn từ trên.
        BallState right = CueStrike.Apply(new Vec3(), MakeShot(50, 2, side: 0.5), physics);
        BallState left = CueStrike.Apply(new Vec3(), MakeShot(50, 2, side: -0.5), physics);

        AssertNear(new Vec3(0, -2.5 / R, 0), right.spin);
        AssertNear(new Vec3(0, 2.5 / R, 0), left.spin);
    }

    [Fact]
    public void Cu_danh_khong_hop_le_thi_bao_loi()
    {
        Assert.Throws<ArgumentException>(() => CueStrike.Apply(new Vec3(), MakeShot(0, 2, 0.5, 0.5), physics));
        Assert.Throws<ArgumentException>(() => CueStrike.Apply(new Vec3(), MakeShot(0, TableSpec.MaxSpeed + 1), physics));
    }

    [Fact]
    public void Tro_di_toi_cup_lui_lai_sau_khi_cham_bi()
    {
        double follow = CueAfterFullHit(0.4);
        double stun = CueAfterFullHit(-0.12);
        double draw = CueAfterFullHit(-0.5);

        // Bi đỏ ở x = 0.3, nên bi cái chạm nó ở x = 0.3 − 2R.
        double contact = 0.3 - 2 * R;
        Assert.True(follow > contact + 0.2, $"trô dừng ở {follow}");
        Assert.InRange(stun, contact - 0.1, contact + 0.1);
        Assert.True(draw < contact - 0.2, $"cúp dừng ở {draw}");
    }

    [Fact]
    public void Ep_phe_doi_dung_huong_sau_khi_cham_bang()
    {
        // Lao thẳng vào băng trên, hướng +z: phải là +x. Ép phê phải đưa bi sang phải.
        double right = FirstCushionReturn(0.4).x;
        double none = FirstCushionReturn(0).x;
        double left = FirstCushionReturn(-0.4).x;

        Assert.True(right > 0.1, $"phải {right}");
        Assert.Equal(0, none, 9);
        Assert.Equal(-right, left, 9);
    }

    [Fact]
    public void Ep_phe_khong_doi_duong_di_truoc_khi_cham_bang()
    {
        ShotCollision plain = Simulate(new Vec3(), MakeShot(35, 2), Far(0), Far(1)).collisions[0];
        ShotCollision spun = Simulate(new Vec3(), MakeShot(35, 2, side: 0.5), Far(0), Far(1)).collisions[0];

        AssertNear(plain.position, spun.position);
        Assert.Equal(plain.time, spun.time, 9);
    }

    [Fact]
    public void Cu_doi_xung_qua_truc_dai_cho_ket_qua_doi_xung()
    {
        // Lật bàn qua trục x: đổi dấu z, góc và ép phê. Đi qua đủ vải, bi và băng.
        Simulator a = Simulate(new Vec3(-0.71, 0, -0.18), MakeShot(5.5, 3.5, 0.3, 0.2), new Vec3(-0.71, 0, 0.1), new Vec3(0.71, 0, -0.01));
        Simulator b = Simulate(new Vec3(-0.71, 0, 0.18), MakeShot(354.5, 3.5, -0.3, 0.2), new Vec3(-0.71, 0, -0.1), new Vec3(0.71, 0, 0.01));

        Assert.Contains(a.collisions, c => c.kind == CollisionKind.Ball);
        Assert.Contains(a.collisions, c => c.kind == CollisionKind.Cushion);
        Assert.Equal(a.collisions.Select(c => c.kind), b.collisions.Select(c => c.kind));
        for (int i = 0; i < 3; i++)
        {
            Vec3 p = a.balls[i].position;
            AssertNear(new Vec3(p.x, 0, -p.z), b.balls[i].position);
        }
    }

    /// <summary>Chỗ bi cái dừng (x) sau khi đánh thẳng vào bi đỏ cách 0.3 m.</summary>
    private double CueAfterFullHit(double top)
    {
        // Bàn rất rộng để bi đỏ không dội lại.
        physics.maxBallX = physics.maxBallZ = 1000;
        return Simulate(new Vec3(), MakeShot(0, 2, top: top), new Vec3(0, 0, 50), new Vec3(0.3, 0, 0)).balls[0].position.x;
    }

    /// <summary>Vận tốc khi đã lăn lại, sau lần chạm băng đầu tiên.</summary>
    private Vec3 FirstCushionReturn(double side)
    {
        BallState ball = CueStrike.Apply(new Vec3(), MakeShot(90, 2, side, 0.2), physics);
        var simulator = new Simulator(ball, new BallState { position = Far(0) }, new BallState { position = Far(1) }, physics);
        while (simulator.collisions.Count == 0) simulator.Step();
        var motion = new BallMotion(simulator.balls[0], physics);
        return motion.At(motion.duration).velocity;
    }

    private Simulator Simulate(Vec3 white, Shot shot, Vec3 yellow, Vec3 red)
    {
        var simulator = new Simulator(CueStrike.Apply(white, shot, physics),
            new BallState { position = yellow }, new BallState { position = red }, physics);
        simulator.Run();
        return simulator;
    }

    private static Vec3 Far(int index) => new Vec3(50 + index, 0, 0);

    private static Shot MakeShot(double degrees, double speed, double side = 0, double top = 0)
    {
        return new Shot { cueBall = BallId.White, angle = degrees * Degree, speed = speed, sideSpin = side, topSpin = top };
    }

    private static void AssertNear(Vec3 expected, Vec3 actual)
    {
        Assert.True((expected - actual).Length() < TableSpec.PhysicsEpsilon,
            $"cần ({expected.x}, {expected.y}, {expected.z}), được ({actual.x}, {actual.y}, {actual.z})");
    }
}
