using System;
using Carom.Shared;

namespace Carom.Core
{
    internal struct BallState
    {
        public Vec3 position;
        /// <summary>m/s, luôn nằm ngang.</summary>
        public Vec3 velocity;
        /// <summary>rad/s. y là xoáy đứng (ép phê), x và z là xoáy ngang (trô, cúp).</summary>
        public Vec3 spin;
    }

    internal enum MotionPhase
    {
        /// <summary>Không di chuyển, có thể còn xoáy đứng.</summary>
        Resting,
        Rolling,
        Sliding
    }

    /// <summary>
    /// Chuyển động của một bi trên vải khi chưa va vào gì. Gia tốc không đổi trong suốt một đoạn
    /// nên trạng thái ở mọi thời điểm tính thẳng được, không cần bước thời gian.
    /// </summary>
    internal readonly struct BallMotion
    {
        // Dưới mức này (m/s) coi như không trượt hoặc không chạy, để sai số làm tròn
        // không tạo ra các đoạn cực ngắn.
        private const double SpeedEpsilon = 1e-9;

        public readonly BallState start;
        public readonly MotionPhase phase;
        public readonly Vec3 acceleration;
        /// <summary>Giây cho tới khi đổi trạng thái. Vô hạn khi đứng yên.</summary>
        public readonly double duration;

        private readonly PhysicsParams physics;

        public BallMotion(BallState state, PhysicsParams physics)
        {
            this.physics = physics;

            Vec3 slip = ClothSlip(state, physics.ballRadius);
            double slipSpeed = slip.Length();
            double speed = state.velocity.Length();

            if (slipSpeed > SpeedEpsilon)
            {
                double friction = physics.slidingFriction * physics.gravity;
                phase = MotionPhase.Sliding;
                acceleration = slip * (-friction / slipSpeed);
                // Ma sát vừa đổi vận tốc vừa đổi xoáy, nên độ trượt giảm nhanh gấp 7/2 lần.
                duration = 2 * slipSpeed / (7 * friction);
            }
            else if (speed > SpeedEpsilon)
            {
                double friction = physics.rollingFriction * physics.gravity;
                phase = MotionPhase.Rolling;
                acceleration = state.velocity * (-friction / speed);
                duration = speed / friction;
            }
            else
            {
                phase = MotionPhase.Resting;
                acceleration = new Vec3();
                duration = double.PositiveInfinity;
                state.velocity = new Vec3();
                state.spin = new Vec3(0, state.spin.y, 0);
            }

            start = state;
        }

        /// <summary>Trạng thái sau <paramref name="time"/> giây, với 0 ≤ time ≤ duration.</summary>
        public BallState At(double time)
        {
            BallState state = start;
            state.spin.y = SlowDown(start.spin.y, physics.SpinDeceleration() * time);
            if (phase == MotionPhase.Resting) return state;

            state.position = start.position + start.velocity * time + acceleration * (time * time / 2);
            state.velocity = start.velocity + acceleration * time;

            bool ended = time >= duration;
            if (phase == MotionPhase.Rolling && ended) state.velocity = new Vec3();

            double radius = physics.ballRadius;
            Vec3 flatSpin;
            if (phase == MotionPhase.Sliding && !ended)
            {
                // Mô men của lực ma sát tại điểm chạm vải, với quán tính 2/5·m·R².
                Vec3 torque = VecMath.Cross(VecMath.Up * -radius, acceleration);
                flatSpin = start.spin + torque * (5 * time / (2 * radius * radius));
            }
            else
            {
                flatSpin = RollingSpin(state.velocity, radius);
            }

            state.spin.x = flatSpin.x;
            state.spin.z = flatSpin.z;
            return state;
        }

        /// <summary>Vận tốc của mặt bi tại điểm chạm vải. Bằng 0 khi bi lăn.</summary>
        public static Vec3 ClothSlip(BallState state, double radius)
        {
            return state.velocity + VecMath.Cross(state.spin, VecMath.Up * -radius);
        }

        /// <summary>Xoáy ngang của bi đang lăn không trượt với vận tốc đã cho.</summary>
        public static Vec3 RollingSpin(Vec3 velocity, double radius)
        {
            return VecMath.Cross(VecMath.Up, velocity) * (1 / radius);
        }

        private static double SlowDown(double value, double amount)
        {
            return Math.Abs(value) <= amount ? 0 : value - Math.Sign(value) * amount;
        }
    }
}
