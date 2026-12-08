using System;

namespace Carom.Shared
{
    /// <summary>Một cú đánh. Core nhận kiểu này, App tạo ra nó từ thao tác của người chơi.</summary>
    [Serializable]
    public struct Shot
    {
        /// <summary>Trắng hoặc vàng.</summary>
        public BallId cueBall;
        /// <summary>Hướng đánh, radian trong [0, 2π). 0 là +x, tăng về phía +z.</summary>
        public double angle;
        /// <summary>Vận tốc ban đầu của bi cái, m/s.</summary>
        public double speed;
        /// <summary>Điểm chạm trái (−) phải (+), tính theo bán kính bi.</summary>
        public double sideSpin;
        /// <summary>Điểm chạm dưới (−, cúp) trên (+, trô), tính theo bán kính bi.</summary>
        public double topSpin;
        /// <summary>Độ nghiêng cơ, radian. Bản đầu luôn bằng 0.</summary>
        public double elevation;

        public bool IsValid()
        {
            const double maxOffset = TableSpec.MaxSpinOffset + TableSpec.PhysicsEpsilon;
            return (cueBall == BallId.White || cueBall == BallId.Yellow)
                && angle >= 0 && angle < 2 * Math.PI
                && speed > 0 && speed <= TableSpec.MaxSpeed
                && sideSpin * sideSpin + topSpin * topSpin <= maxOffset * maxOffset
                && elevation == 0;
        }
    }

    /// <summary>Dữ liệu để xem lại một cú đánh: Core tính lại từ đây, không lưu đường đi.</summary>
    [Serializable]
    public struct ShotRecord
    {
        public int physicsVersion;
        public BallLayout layout;
        public Shot shot;
    }
}
