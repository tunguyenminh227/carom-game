namespace Carom.Shared
{
    /// <summary>
    /// Nguồn duy nhất cho kích thước, thông số vật lý và sai số. Đơn vị: mét, giây, kg.
    /// Đổi số nào làm đường bi thay đổi thì tăng <see cref="PhysicsVersion"/>.
    /// </summary>
    public static class TableSpec
    {
        public const int PhysicsVersion = 2;

        // Kích thước, khớp model trong scene CaromTable.
        public const double Length = 2.84; // theo x, giữa hai mép băng
        public const double Width = 1.42;  // theo z, giữa hai mép băng
        public const double CushionNoseHeight = 0.037; // so với mặt vải
        public const double CushionNoseRadius = 0.004; // độ bo của mép băng
        public const double BallRadius = 0.03075;
        /// <summary>Độ cao tâm bi trong scene khi y = 0.</summary>
        public const double BallCenterHeight = 0.79075;
        /// <summary>Tâm bi cách mép băng khi chạm. Nhỏ hơn bán kính vì mép băng cao hơn tâm bi.</summary>
        public const double CushionContactDistance = 0.030183;

        /// <summary>Tâm bi chạm băng Right/Left khi x = ±MaxBallX.</summary>
        public const double MaxBallX = Length / 2 - CushionContactDistance;
        /// <summary>Tâm bi chạm băng Top/Bottom khi z = ±MaxBallZ.</summary>
        public const double MaxBallZ = Width / 2 - CushionContactDistance;

        // Vật lý. Các hệ số ma sát và độ nảy chỉnh theo 14 cú đánh thật ở task 14, trên một bàn.
        public const double Gravity = 9.81;
        public const double BallMass = 0.21;
        public const double SlidingFriction = 0.24;
        public const double RollingFriction = 0.0055;
        public const double SpinningFriction = 0.005; // xoáy đứng giảm khoảng 4 rad/s²
        // Ma sát giữa hai bi giảm khi hai mặt bi trượt lên nhau nhanh hơn (u, m/s):
        // BallFrictionMin + BallFrictionRange · exp(−BallFrictionDecay · u)
        public const double BallFrictionMin = 0.005;
        public const double BallFrictionRange = 0.115;
        public const double BallFrictionDecay = 0.42;
        public const double BallRestitution = 0.95;
        public const double CushionFriction = 0.27;
        public const double CushionRestitution = 0.89;

        // Giới hạn cú đánh.
        /// <summary>Vận tốc ban đầu tối đa của bi cái. Cú mẫu mạnh nhất đo được 6,5 m/s.</summary>
        public const double MaxSpeed = 8;
        /// <summary>Điểm chạm xa tâm nhất, tính theo bán kính bi.</summary>
        public const double MaxSpinOffset = 0.5;

        /// <summary>Số điểm đường đi mỗi giây.</summary>
        public const int PathPointsPerSecond = 60;

        // Sai số.
        public const double PhysicsEpsilon = 1e-6;
        /// <summary>Khe hở tối thiểu giữa hai bi khi soạn thế.</summary>
        public const double LayoutGap = 1e-4;
    }
}
