using System;

namespace Carom.Core
{
    /// <summary>Đa thức c[0] + c[1]·t + c[2]·t² + …, dùng để tìm thời điểm va chạm.</summary>
    internal static class Polynomial
    {
        /// <summary>
        /// Lần đầu trong [0, end] mà khoảng hở f(t) từ dương thành âm, hoặc vô hạn nếu không có.
        /// Đang chạm sẵn (f(0) ≤ touching) mà còn tiến vào nhau thì trả về 0; đang chạm mà tách
        /// ra thì bỏ qua lần chạm này.
        /// </summary>
        public static double FirstContact(ReadOnlySpan<double> c, double end, double touching)
        {
            if (c[0] <= touching && c[1] < 0) return 0;

            // Giữa hai cực trị liền nhau f chỉ tăng hoặc chỉ giảm, nên không bỏ sót lần chạm
            // nào, kể cả khi bi chỉ sượt qua nhau rất mỏng.
            Span<double> turns = stackalloc double[c.Length];
            int count = TurningPoints(c, end, turns);
            turns[count] = end;

            double from = 0;
            double gapFrom = c[0];
            for (int i = 0; i <= count; i++)
            {
                double to = turns[i];
                double gapTo = Evaluate(c, to);
                if (gapTo < 0 && gapTo < gapFrom)
                {
                    return gapFrom <= 0 ? from : Bisect(c, from, to);
                }

                from = to;
                gapFrom = gapTo;
            }

            return double.PositiveInfinity;
        }

        public static double Evaluate(ReadOnlySpan<double> c, double t)
        {
            double value = 0;
            for (int i = c.Length - 1; i >= 0; i--) value = value * t + c[i];
            return value;
        }

        /// <summary>Các nghiệm của đạo hàm trong (0, end), tăng dần.</summary>
        private static int TurningPoints(ReadOnlySpan<double> c, double end, Span<double> result)
        {
            if (c.Length <= 2) return 0;

            Span<double> derivative = stackalloc double[c.Length - 1];
            for (int i = 1; i < c.Length; i++) derivative[i - 1] = c[i] * i;

            // Nghiệm của đạo hàm lại nằm giữa các cực trị của chính nó.
            Span<double> turns = stackalloc double[derivative.Length];
            int turnCount = TurningPoints(derivative, end, turns);
            turns[turnCount] = end;

            int count = 0;
            double from = 0;
            double valueFrom = derivative[0];
            for (int i = 0; i <= turnCount; i++)
            {
                double to = turns[i];
                double valueTo = Evaluate(derivative, to);
                if ((valueFrom < 0 && valueTo > 0) || (valueFrom > 0 && valueTo < 0))
                {
                    result[count++] = Bisect(derivative, from, to);
                }
                else if (valueTo == 0 && to < end)
                {
                    result[count++] = to;
                }

                from = to;
                valueFrom = valueTo;
            }

            return count;
        }

        /// <summary>Điểm đổi dấu giữa from và to. Trả về phía còn cùng dấu với from.</summary>
        private static double Bisect(ReadOnlySpan<double> c, double from, double to)
        {
            bool positive = Evaluate(c, from) > 0;
            while (true)
            {
                double middle = from + (to - from) / 2;
                if (middle <= from || middle >= to) return from;
                double value = Evaluate(c, middle);
                if (positive ? value > 0 : value < 0) from = middle;
                else to = middle;
            }
        }
    }
}
