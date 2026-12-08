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

        /// <summary>Tốc độ giảm của xoáy đứng, rad/s².</summary>
        public double SpinDeceleration() => 5 * spinningFriction * gravity / (2 * ballRadius);
    }
}
