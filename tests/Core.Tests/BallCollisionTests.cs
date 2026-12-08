using System;
using Carom.Core;
using Carom.Shared;
using Xunit;

public class BallCollisionTests
{
    private const double R = TableSpec.BallRadius;
    private const double Degree = Math.PI / 180;

    private readonly PhysicsParams physics = new PhysicsParams();

    [Fact]
    public void Dong_luong_giu_nguyen_va_nang_luong_khong_tang()
    {
        var random = new Random(1);
        double Next(double max) => (random.NextDouble() * 2 - 1) * max;
        for (int i = 0; i < 1000; i++)
        {
            Vec3 normal = Angles.ToDirection(Next(Math.PI));
            var a = new BallState { velocity = new Vec3(Next(6), 0, Next(6)), spin = new Vec3(Next(200), Next(200), Next(200)) };
            var b = new BallState { velocity = new Vec3(Next(6), 0, Next(6)), spin = new Vec3(Next(200), Next(200), Next(200)), position = normal * (2 * R) };
            if (VecMath.Dot(a.velocity - b.velocity, normal) < 0.1) continue;

            Vec3 momentum = a.velocity + b.velocity;
            double energy = Energy(a) + Energy(b);
            BallCollision.Resolve(ref a, ref b, physics);

            Assert.True((momentum - (a.velocity + b.velocity)).Length() < TableSpec.PhysicsEpsilon);
            Assert.True(Energy(a) + Energy(b) <= energy + TableSpec.PhysicsEpsilon);
        }
    }

    [Theory]
    [InlineData(15)]
    [InlineData(30)]
    [InlineData(60)]
    public void Bi_khong_xoay_khong_mat_luc_tach_dung_90_do(double cut)
    {
        MakeIdeal();
        var (cue, target) = Hit(cut, 2, 0);

        Assert.Equal(90, AngleOf(target.velocity) - AngleOf(cue.velocity), 6);
        Assert.Equal(2 * Math.Cos(cut * Degree), target.velocity.Length(), 6);
        Assert.Equal(2 * Math.Sin(cut * Degree), cue.velocity.Length(), 6);
    }

    [Fact]
    public void Mat_luc_lam_goc_tach_nho_hon_90_do()
    {
        physics.ballFrictionMin = physics.ballFrictionRange = 0;
        var (cue, target) = Hit(30, 2, 0);

        Assert.InRange(AngleOf(target.velocity) - AngleOf(cue.velocity), 80, 89);
    }

    [Fact]
    public void Danh_thang_khong_xoay_truyen_gan_het_van_toc()
    {
        var (cue, target) = Hit(0, 2, 0);

        Assert.Equal(2 * (1 - physics.ballRestitution) / 2, cue.velocity.x, 6);
        Assert.Equal(2 * (1 + physics.ballRestitution) / 2, target.velocity.x, 6);
    }

    [Fact]
    public void Bi_lan_lech_nhieu_nhat_33_7_do_khi_cat_28_1_do()
    {
        // Kết quả của Coriolis cho bi lăn, va chạm lý tưởng.
        MakeIdeal();
        double largest = 0;
        double atCut = 0;
        for (double cut = 1; cut < 80; cut += 0.1)
        {
            var (cue, _) = Hit(cut, 1, 1);
            var motion = new BallMotion(cue, physics);
            double deflection = Math.Abs(AngleOf(motion.At(motion.duration).velocity));
            if (deflection <= largest) continue;
            largest = deflection;
            atCut = cut;
        }

        Assert.Equal(33.7, largest, 1);
        Assert.InRange(atCut, 27.9, 28.3);
    }

    [Fact]
    public void Ep_phe_phai_day_bi_muc_tieu_sang_trai_va_truyen_xoay_nguoc()
    {
        // Đánh về +x: trái là +z. Ép phê phải là xoáy y âm.
        var cue = new BallState { velocity = new Vec3(1, 0, 0), spin = new Vec3(0, -30, 0) };
        var target = new BallState { position = new Vec3(2 * R, 0, 0) };
        BallCollision.Resolve(ref cue, ref target, physics);

        Assert.True(target.velocity.z > 0);
        Assert.True(target.spin.y > 0);
        Assert.InRange(AngleOf(target.velocity), 0.5, 6);
    }

    [Fact]
    public void Ma_sat_khong_lam_hai_mat_bi_truot_nguoc()
    {
        // Xoáy rất ít: ma sát dừng ngay khi hai mặt bi hết trượt.
        var cue = new BallState { velocity = new Vec3(3, 0, 0), spin = new Vec3(0, -1, 0) };
        var target = new BallState { position = new Vec3(2 * R, 0, 0) };
        BallCollision.Resolve(ref cue, ref target, physics);

        double slip = cue.velocity.z - target.velocity.z - (cue.spin.y + target.spin.y) * R;
        Assert.Equal(0, slip, 9);
    }

    private void MakeIdeal()
    {
        physics.ballRestitution = 1;
        physics.ballFrictionMin = physics.ballFrictionRange = 0;
    }

    /// <summary>Bi cái chạy về +x, chạm bi đứng yên với góc cắt đã cho (độ). roll = 1 là đang lăn.</summary>
    private (BallState cue, BallState target) Hit(double cut, double speed, double roll)
    {
        var velocity = new Vec3(speed, 0, 0);
        var cue = new BallState { velocity = velocity, spin = BallMotion.RollingSpin(velocity, R) * roll };
        var target = new BallState { position = Angles.ToDirection(cut * Degree) * (2 * R) };
        BallCollision.Resolve(ref cue, ref target, physics);
        return (cue, target);
    }

    private static double AngleOf(Vec3 v) => Math.Atan2(v.z, v.x) / Degree;

    private static double Energy(BallState s)
    {
        return VecMath.Dot(s.velocity, s.velocity) / 2 + VecMath.Dot(s.spin, s.spin) * R * R / 5;
    }
}
