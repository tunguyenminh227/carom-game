using System;
using Carom.Core;
using Carom.Shared;
using Xunit;

public class BallMotionTests
{
    private const double R = TableSpec.BallRadius;
    private const double Tolerance = TableSpec.PhysicsEpsilon;

    private readonly PhysicsParams physics = new PhysicsParams();

    [Theory]
    [InlineData(0.3, 0)]
    [InlineData(1, 0.7)]
    [InlineData(2, 2.5)]
    [InlineData(6, 5.1)]
    public void Bi_khong_xoay_truot_roi_lan_roi_dung_dung_quang_duong(double speed, double angle)
    {
        Vec3 direction = Angles.ToDirection(angle);
        var sliding = Motion(direction * speed, new Vec3());
        Assert.Equal(MotionPhase.Sliding, sliding.phase);

        var rolling = new BallMotion(sliding.At(sliding.duration), physics);
        Assert.Equal(MotionPhase.Rolling, rolling.phase);
        // Kết quả kinh điển: bắt đầu lăn khi còn 5/7 vận tốc.
        AssertNear(direction * (speed * 5 / 7), rolling.start.velocity);

        var resting = new BallMotion(rolling.At(rolling.duration), physics);
        Assert.Equal(MotionPhase.Resting, resting.phase);

        double slide = 12 * speed * speed / (49 * physics.slidingFriction * physics.gravity);
        double roll = Math.Pow(speed * 5 / 7, 2) / (2 * physics.rollingFriction * physics.gravity);
        AssertNear(direction * (slide + roll), resting.start.position);
    }

    [Fact]
    public void Bi_co_xoay_lan_thi_lan_ngay()
    {
        var velocity = new Vec3(1.2, 0, -0.8);
        var motion = Motion(velocity, BallMotion.RollingSpin(velocity, R));

        Assert.Equal(MotionPhase.Rolling, motion.phase);
        double distance = VecMath.Dot(velocity, velocity) / (2 * physics.rollingFriction * physics.gravity);
        Assert.Equal(distance, motion.At(motion.duration).position.Length(), 6);
    }

    [Fact]
    public void Chieu_quay_khi_lan_dung_quy_uoc_Unity()
    {
        // Trong Unity, bi lăn về +z quay thuận quanh +x, bi lăn về +x quay ngược quanh +z.
        AssertNear(new Vec3(1 / R, 0, 0), BallMotion.RollingSpin(new Vec3(0, 0, 1), R));
        AssertNear(new Vec3(0, 0, -1 / R), BallMotion.RollingSpin(new Vec3(1, 0, 0), R));
    }

    [Fact]
    public void Xoay_cup_manh_keo_bi_lui_lai()
    {
        var velocity = new Vec3(0.5, 0, 0);
        var motion = Motion(velocity, BallMotion.RollingSpin(velocity, R) * -4);

        // Vận tốc khi lăn = (5·v + 2·R·xoáy)/7 = (5 − 8)/7 · 0.5.
        AssertNear(new Vec3(-1.5 / 7, 0, 0), motion.At(motion.duration).velocity);
    }

    [Fact]
    public void Xoay_tro_du_lam_bi_nhanh_len()
    {
        var velocity = new Vec3(0.5, 0, 0);
        var motion = Motion(velocity, BallMotion.RollingSpin(velocity, R) * 2);

        AssertNear(new Vec3(4.5 / 7, 0, 0), motion.At(motion.duration).velocity);
    }

    [Fact]
    public void Xoay_lech_huong_lam_bi_di_cong()
    {
        // Chạy về +x nhưng xoáy như đang lăn về +z, giống bi cái vừa chạm bi khác.
        var velocity = new Vec3(1, 0, 0);
        var motion = Motion(velocity, BallMotion.RollingSpin(new Vec3(0, 0, 1), R));
        BallState middle = motion.At(motion.duration / 2);
        BallState end = motion.At(motion.duration);

        AssertNear(new Vec3(5.0 / 7, 0, 2.0 / 7), end.velocity);
        // Nửa đầu cong ít hơn nửa sau.
        Assert.True(middle.position.z > 0);
        Assert.True(middle.position.z / middle.position.x < end.position.z / end.position.x);
    }

    [Fact]
    public void Xoay_dung_giam_deu_ve_0_va_khong_doi_duong_di()
    {
        var velocity = new Vec3(1, 0, 0);
        Vec3 roll = BallMotion.RollingSpin(velocity, R);
        double deceleration = physics.SpinDeceleration();
        var plain = Motion(velocity, roll);
        var spun = Motion(velocity, roll + new Vec3(0, -deceleration, 0));

        Assert.Equal(-deceleration / 2, spun.At(0.5).spin.y, 6);
        Assert.Equal(0, spun.At(1.5).spin.y);
        AssertNear(plain.At(1.5).position, spun.At(1.5).position);
    }

    [Fact]
    public void Bi_xoay_tai_cho_khong_di_chuyen()
    {
        var motion = Motion(new Vec3(), new Vec3(0, 50, 0));

        Assert.Equal(MotionPhase.Resting, motion.phase);
        Assert.Equal(double.PositiveInfinity, motion.duration);
        AssertNear(new Vec3(), motion.At(100).position);
        Assert.Equal(0, motion.At(100).spin.y);
    }

    [Fact]
    public void Cat_doan_o_giua_khong_doi_ket_qua()
    {
        // Lõi sẽ cắt đoạn mỗi khi bi khác va chạm, nên tính tiếp từ giữa phải ra như cũ.
        var random = new Random(1);
        for (int i = 0; i < 1000; i++)
        {
            double Next(double max) => (random.NextDouble() * 2 - 1) * max;
            var whole = Motion(new Vec3(Next(6), 0, Next(6)), new Vec3(Next(200), Next(200), Next(200)));
            double cut = whole.duration * random.NextDouble();
            var rest = new BallMotion(whole.At(cut), physics);

            BallState expected = whole.At(whole.duration);
            BallState actual = rest.At(rest.duration);
            Assert.Equal(whole.duration - cut, rest.duration, 6);
            AssertNear(expected.position, actual.position);
            AssertNear(expected.velocity, actual.velocity);
            AssertNear(expected.spin, actual.spin);
        }
    }

    private BallMotion Motion(Vec3 velocity, Vec3 spin)
    {
        return new BallMotion(new BallState { velocity = velocity, spin = spin }, physics);
    }

    private static void AssertNear(Vec3 expected, Vec3 actual)
    {
        double distance = (expected - actual).Length();
        Assert.True(distance <= Tolerance,
            $"Lệch {distance}: cần ({expected.x}, {expected.y}, {expected.z}), được ({actual.x}, {actual.y}, {actual.z})");
    }
}
