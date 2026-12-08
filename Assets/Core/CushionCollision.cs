using System;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>
    /// Va chạm giữa bi và băng, theo Han (2005). Mép băng cao hơn tâm bi nên pháp tuyến chếch
    /// lên: băng vừa đẩy bi ra vừa ép bi xuống vải.
    /// </summary>
    internal static class CushionCollision
    {
        // Khoảng hở dưới mức này (m) coi như đang chạm.
        private const double TouchingEpsilon = 1e-12;

        /// <summary>Số giây tới lúc bi chạm băng, hoặc vô hạn nếu không chạm trong khoảng end.</summary>
        public static double TimeToContact(in BallMotion motion, CushionId cushion, PhysicsParams physics, double end)
        {
            Vec3 outward = Outward(cushion);
            bool isShortSide = cushion == CushionId.Left || cushion == CushionId.Right;

            Span<double> gap = stackalloc double[3];
            gap[0] = (isShortSide ? physics.maxBallX : physics.maxBallZ) - VecMath.Dot(motion.start.position, outward);
            gap[1] = -VecMath.Dot(motion.start.velocity, outward);
            gap[2] = -VecMath.Dot(motion.acceleration, outward) / 2;
            return Polynomial.FirstContact(gap, end, TouchingEpsilon);
        }

        /// <summary>Đổi vận tốc và xoáy của bi đang chạm băng. Trả về vận tốc lao vào băng, m/s.</summary>
        public static double Resolve(ref BallState ball, CushionId cushion, PhysicsParams physics)
        {
            double radius = physics.ballRadius;
            Vec3 outward = Outward(cushion);
            double approach = VecMath.Dot(ball.velocity, outward);

            double sin = physics.CushionNormalSin();
            Vec3 normal = outward * Math.Sqrt(1 - sin * sin) + VecMath.Up * sin;

            // Xung lực tính trên một đơn vị khối lượng.
            double push = (1 + physics.cushionRestitution) * VecMath.Dot(ball.velocity, normal);

            Vec3 arm = normal * radius;
            Vec3 slip = ball.velocity + VecMath.Cross(ball.spin, arm);
            slip -= normal * VecMath.Dot(slip, normal);
            double slipSpeed = slip.Length();

            var drag = new Vec3();
            if (slipSpeed > 0)
            {
                // 2/7 độ trượt là vừa đủ để hết trượt; ma sát không thể đẩy ngược lại.
                double amount = Math.Min(physics.cushionFriction * push, slipSpeed * 2 / 7);
                drag = slip * (-amount / slipSpeed);
            }

            ball.velocity += drag - normal * push;
            // Bản đầu bi không nảy khỏi vải.
            ball.velocity.y = 0;
            ball.spin += VecMath.Cross(arm, drag) * (5 / (2 * radius * radius));

            double missing = PhysicsParams.MinSeparationSpeed + VecMath.Dot(ball.velocity, outward);
            if (missing > 0) ball.velocity -= outward * missing;

            return approach;
        }

        /// <summary>Hướng từ trong bàn ra băng.</summary>
        private static Vec3 Outward(CushionId cushion)
        {
            switch (cushion)
            {
                case CushionId.Top: return new Vec3(0, 0, 1);
                case CushionId.Bottom: return new Vec3(0, 0, -1);
                case CushionId.Left: return new Vec3(-1, 0, 0);
                case CushionId.Right: return new Vec3(1, 0, 0);
                default: throw new ArgumentOutOfRangeException(nameof(cushion));
            }
        }
    }
}
