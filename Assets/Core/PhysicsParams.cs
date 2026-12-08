using System;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>
    /// Thông số vật lý cho một lần tính. Mặc định lấy từ <see cref="TableSpec"/>; test và việc
    /// chỉnh theo cú đánh thật có thể thay từng số.
    /// </summary>
    internal sealed class PhysicsParams
    {
        public double gravity = TableSpec.Gravity;
        public double ballRadius = TableSpec.BallRadius;
        public double slidingFriction = TableSpec.SlidingFriction;
        public double rollingFriction = TableSpec.RollingFriction;
        public double spinningFriction = TableSpec.SpinningFriction;
        public double ballRestitution = TableSpec.BallRestitution;
        public double ballFrictionMin = TableSpec.BallFrictionMin;
        public double ballFrictionRange = TableSpec.BallFrictionRange;
        public double ballFrictionDecay = TableSpec.BallFrictionDecay;

        /// <summary>Tốc độ giảm của xoáy đứng, rad/s².</summary>
        public double SpinDeceleration() => 5 * spinningFriction * gravity / (2 * ballRadius);

        /// <summary>Ma sát giữa hai bi khi hai mặt bi trượt lên nhau với tốc độ đã cho (m/s).</summary>
        public double BallFriction(double slipSpeed)
        {
            return ballFrictionMin + ballFrictionRange * Math.Exp(-ballFrictionDecay * slipSpeed);
        }
    }
}
