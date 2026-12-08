using System;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>Va chạm giữa hai bi cùng khối lượng, có mất lực và ma sát (throw, truyền xoáy).</summary>
    internal static class BallCollision
    {
        /// <summary>
        /// Sau va chạm hai bi luôn tách ra ít nhất mức này (m/s). Nếu không, bi còn trô tì vào
        /// bi khác sẽ tạo ra vô số va chạm cực nhỏ.
        /// </summary>
        public const double MinSeparationSpeed = 0.002;

        // Bình phương khoảng cách lệch dưới mức này (m²) coi như đang chạm.
        private const double TouchingEpsilon = 1e-13;

        /// <summary>Số giây tới lúc hai bi chạm nhau, hoặc vô hạn nếu không chạm trong khoảng end.</summary>
        public static double TimeToContact(in BallMotion a, in BallMotion b, double radius, double end)
        {
            Vec3 d = b.start.position - a.start.position;
            Vec3 v = b.start.velocity - a.start.velocity;
            Vec3 h = (b.acceleration - a.acceleration) * 0.5;

            // |d + v·t + h·t²|² − (2R)²
            Span<double> gap = stackalloc double[5];
            gap[0] = VecMath.Dot(d, d) - 4 * radius * radius;
            gap[1] = 2 * VecMath.Dot(d, v);
            gap[2] = VecMath.Dot(v, v) + 2 * VecMath.Dot(d, h);
            gap[3] = 2 * VecMath.Dot(v, h);
            gap[4] = VecMath.Dot(h, h);
            return Polynomial.FirstContact(gap, end, TouchingEpsilon);
        }

        /// <summary>Đổi vận tốc và xoáy của hai bi đang chạm. Trả về vận tốc lao vào nhau, m/s.</summary>
        public static double Resolve(ref BallState a, ref BallState b, PhysicsParams physics)
        {
            double radius = physics.ballRadius;
            Vec3 normal = b.position - a.position;
            normal *= 1 / normal.Length();
            double approach = VecMath.Dot(a.velocity - b.velocity, normal);

            // Xung lực tính trên một đơn vị khối lượng.
            double push = (1 + physics.ballRestitution) / 2 * approach;

            Vec3 arm = normal * radius;
            Vec3 slip = a.velocity + VecMath.Cross(a.spin, arm) - b.velocity + VecMath.Cross(b.spin, arm);
            slip -= normal * VecMath.Dot(slip, normal);
            double slipSpeed = slip.Length();

            var drag = new Vec3();
            if (slipSpeed > 0)
            {
                // slipSpeed / 7 là vừa đủ để hết trượt; ma sát không thể đẩy ngược lại.
                double amount = Math.Min(physics.BallFriction(slipSpeed) * push, slipSpeed / 7);
                drag = slip * (-amount / slipSpeed);
            }

            a.velocity += drag - normal * push;
            b.velocity += normal * push - drag;
            // Bản đầu bi không nảy khỏi vải.
            a.velocity.y = 0;
            b.velocity.y = 0;

            // Hai bi chịu lực ngược chiều ở hai phía đối diện nên xoáy đổi như nhau.
            Vec3 spinChange = VecMath.Cross(arm, drag) * (5 / (2 * radius * radius));
            a.spin += spinChange;
            b.spin += spinChange;

            double missing = MinSeparationSpeed - VecMath.Dot(b.velocity - a.velocity, normal);
            if (missing > 0)
            {
                a.velocity -= normal * (missing / 2);
                b.velocity += normal * (missing / 2);
            }

            return approach;
        }
    }
}
