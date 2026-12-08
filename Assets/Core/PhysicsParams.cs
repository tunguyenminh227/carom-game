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
        /// <summary>
        /// Sau va chạm, bi luôn tách khỏi bi kia hoặc băng ít nhất mức này (m/s). Nếu không, bi
        /// còn trô tì vào vật khác sẽ tạo ra vô số va chạm cực nhỏ.
        /// </summary>
        public const double MinSeparationSpeed = 0.002;

        public double gravity = TableSpec.Gravity;
        public double ballRadius = TableSpec.BallRadius;
        public double slidingFriction = TableSpec.SlidingFriction;
        public double rollingFriction = TableSpec.RollingFriction;
        public double spinningFriction = TableSpec.SpinningFriction;
        public double ballRestitution = TableSpec.BallRestitution;
        public double ballFrictionMin = TableSpec.BallFrictionMin;
        public double ballFrictionRange = TableSpec.BallFrictionRange;
        public double ballFrictionDecay = TableSpec.BallFrictionDecay;
        public double cushionRestitution = TableSpec.CushionRestitution;
        public double cushionFriction = TableSpec.CushionFriction;
        public double cushionNoseHeight = TableSpec.CushionNoseHeight;
        public double cushionNoseRadius = TableSpec.CushionNoseRadius;
        public double maxBallX = TableSpec.MaxBallX;
        public double maxBallZ = TableSpec.MaxBallZ;

        /// <summary>Tốc độ giảm của xoáy đứng, rad/s².</summary>
        public double SpinDeceleration() => 5 * spinningFriction * gravity / (2 * ballRadius);

        /// <summary>Ma sát giữa hai bi khi hai mặt bi trượt lên nhau với tốc độ đã cho (m/s).</summary>
        public double BallFriction(double slipSpeed)
        {
            return ballFrictionMin + ballFrictionRange * Math.Exp(-ballFrictionDecay * slipSpeed);
        }

        /// <summary>Độ chếch lên của pháp tuyến băng: sin của góc từ tâm bi lên tâm mép bo.</summary>
        public double CushionNormalSin()
        {
            return (cushionNoseHeight - ballRadius) / (ballRadius + cushionNoseRadius);
        }
    }
}
