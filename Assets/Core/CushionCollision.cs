using System;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>
    /// Va chạm giữa bi và băng, theo Mathavan (2010). Mép băng cao hơn tâm bi nên pháp tuyến
    /// chếch lên: băng vừa đẩy bi ra vừa ép bi xuống vải. Xung lực được chia nhỏ vì trong lúc
    /// chạm, hướng trượt ở băng và ở vải đổi liên tục.
    /// </summary>
    internal static class CushionCollision
    {
        // Khoảng hở dưới mức này (m) coi như đang chạm.
        private const double TouchingEpsilon = 1e-12;

        // Số bước của pha nén. 12 bước lệch tối đa khoảng 0,4% vận tốc và 3% xoáy; nhiều hơn thì
        // bộ giải chậm mà đường bi không khớp bàn thật hơn.
        private const int Steps = 12;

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
            Vec3 outward = Outward(cushion);
            double approach = VecMath.Dot(ball.velocity, outward);

            // Trục của bài gốc: x dọc băng, y vào băng, z lên trên. Bài dùng hệ trục tay phải,
            // còn game dùng tay trái, nên xoáy đổi dấu.
            var along = new Vec3(outward.z, 0, -outward.x);
            double radius = physics.ballRadius;
            var contact = new Contact
            {
                vx = VecMath.Dot(ball.velocity, along),
                vy = approach,
                wx = -VecMath.Dot(ball.spin, along) * radius,
                wy = -VecMath.Dot(ball.spin, outward) * radius,
                wz = -ball.spin.y * radius
            };
            Press(ref contact, physics);

            ball.velocity = along * contact.vx + outward * contact.vy;
            ball.spin = along * (-contact.wx / radius) + outward * (-contact.wy / radius) + VecMath.Up * (-contact.wz / radius);

            double missing = PhysicsParams.MinSeparationSpeed + VecMath.Dot(ball.velocity, outward);
            if (missing > 0) ball.velocity -= outward * missing;

            return approach;
        }

        /// <summary>Vận tốc tâm bi, và xoáy nhân bán kính bi (đều m/s), theo trục của bài gốc.</summary>
        private struct Contact
        {
            public double vx, vy, wx, wy, wz;
        }

        /// <summary>
        /// Tăng dần xung lực của băng. Pha nén kéo dài tới khi bi hết lao vào; pha nở kết thúc khi
        /// băng trả lại e² công đã nén. Công và xung lực tính trên một đơn vị khối lượng.
        /// </summary>
        private static void Press(ref Contact ball, PhysicsParams physics)
        {
            double sin = physics.CushionNormalSin();
            double cos = Math.Sqrt(1 - sin * sin);
            if (ball.vy <= 0) return;

            double step = ball.vy / Steps;
            double work = 0;
            while (ball.vy > 0)
            {
                double part = step;
                Contact next = Advance(ball, part, sin, cos, physics);
                if (next.vy <= 0)
                {
                    part = step * ball.vy / (ball.vy - next.vy);
                    next = Advance(ball, part, sin, cos, physics);
                    next.vy = 0;
                }

                work += part * cos * (ball.vy + next.vy) / 2;
                ball = next;
            }

            double left = work * physics.cushionRestitution * physics.cushionRestitution;
            while (left > 0)
            {
                Contact next = Advance(ball, step, sin, cos, physics);
                double speed = -ball.vy * cos;
                double gain = -next.vy * cos - speed;
                double done = step * (speed + gain / 2);
                if (done >= left)
                {
                    // Vận tốc tăng gần như đều trong một bước, nên phần bước còn thiếu là nghiệm bậc 2.
                    double part = 2 * left / (speed + Math.Sqrt(speed * speed + 2 * gain * left / step));
                    ball = Advance(ball, part, sin, cos, physics);
                    return;
                }

                left -= done;
                ball = next;
            }
        }

        /// <summary>Đẩy bi thêm một xung lực nhỏ, lấy hướng trượt ở giữa bước để sai số nhỏ hơn.</summary>
        private static Contact Advance(in Contact ball, double push, double sin, double cos, PhysicsParams physics)
        {
            Contact middle = Push(ball, ball, push / 2, sin, cos, physics);
            return Push(ball, middle, push, sin, cos, physics);
        }

        /// <summary>Cộng vào bi xung lực push của băng, với hướng trượt lấy theo trạng thái at.</summary>
        private static Contact Push(Contact ball, in Contact at, double push, double sin, double cos, PhysicsParams physics)
        {
            ball.vy -= cos * push;

            // Ma sát tại mép băng. y ở đây là hướng vuông góc với x và với pháp tuyến, chếch lên.
            Friction(at.vx + at.wy * sin - at.wz * cos, at.wx - at.vy * sin,
                ball.vx + ball.wy * sin - ball.wz * cos, ball.wx - ball.vy * sin,
                physics.cushionFriction * push, out double fx, out double fy);
            ball.vx += fx;
            ball.vy -= sin * fy;
            ball.wx += 2.5 * fy;
            ball.wy += 2.5 * sin * fx;
            ball.wz -= 2.5 * cos * fx;

            // Băng ép bi xuống vải nên vải cũng sinh ma sát. Khi ma sát của băng kéo bi lên mạnh
            // hơn thì vải thôi đỡ, chứ không hút bi xuống. Bản đầu bi không nảy khỏi vải.
            double load = Math.Max(0, sin * push - cos * fy);
            Friction(at.vx - at.wy, at.vy + at.wx, ball.vx - ball.wy, ball.vy + ball.wx,
                physics.slidingFriction * load, out fx, out fy);
            ball.vx += fx;
            ball.vy += fy;
            ball.wx += 2.5 * fy;
            ball.wy -= 2.5 * fx;
            return ball;
        }

        /// <summary>
        /// Xung lực ma sát (fx, fy) ngược chiều trượt, lớn nhất là most. rest là độ trượt còn lại
        /// nếu không có ma sát; 2/7 của nó là vừa đủ để hết trượt, nên khi đó bi bám luôn.
        /// </summary>
        private static void Friction(double slipX, double slipY, double restX, double restY, double most, out double fx, out double fy)
        {
            const double ToStop = 2.0 / 7;
            double rest = Math.Sqrt(restX * restX + restY * restY);
            double scale = ToStop;
            if (rest * ToStop <= most)
            {
                slipX = restX;
                slipY = restY;
            }
            else
            {
                // Bi đang lăn thì slip chỉ còn nhiễu làm tròn. Thêm chút rest để hướng khi đó là
                // hướng bi sắp trượt, không phải hướng của nhiễu.
                slipX += restX * 1e-6;
                slipY += restY * 1e-6;
                scale = most / Math.Sqrt(slipX * slipX + slipY * slipY);
            }

            fx = -slipX * scale;
            fy = -slipY * scale;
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
