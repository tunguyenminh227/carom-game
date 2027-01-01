using System;
using System.Collections.Generic;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>Mục tiêu một bước bài học (task 26), chấm từ <see cref="ShotResult"/> do Core tính.</summary>
    public enum LessonGoalKind
    {
        /// <summary>Bi cái chạm <see cref="LessonGoal.firstBall"/> trước, sau đó chạm <see cref="LessonGoal.targetBall"/>.</summary>
        BallThenBall = 0,
        /// <summary>Bi cái chạm băng trong khoảng [min, max] lần rồi dừng, không chạm bi nào.</summary>
        CushionCount = 1,
        /// <summary>Bi cái chạm ít nhất <see cref="LessonGoal.minCushions"/> băng rồi mới chạm <see cref="LessonGoal.targetBall"/>
        /// (hoặc bi bất kỳ nếu <see cref="LessonGoal.anyBall"/>).</summary>
        CushionThenBall = 2,
        /// <summary>Bộ số (task 72): bi cái chạm băng thứ <see cref="LessonGoal.cushionIndex"/> ở số trong khoảng
        /// [<see cref="LessonGoal.minNumber"/>, <see cref="LessonGoal.maxNumber"/>]. Có <see cref="LessonGoal.mustScore"/> thì phải ăn điểm nữa.</summary>
        CushionNumber = 3,
        /// <summary>Ăn điểm theo luật 3 băng.</summary>
        Score = 4
    }

    /// <summary>Kết quả chấm một cú trong bài học. App đổi sang lời nhận xét.</summary>
    public enum LessonVerdict
    {
        Success = 0,
        /// <summary>Hướng ngắm lệch khỏi hướng đặt sẵn của bước.</summary>
        AimChanged = 1,
        NeedTopSpin = 2,
        NeedBackSpin = 3,
        NeedRightSpin = 4,
        NeedLeftSpin = 5,
        /// <summary>Bi cái chạm ít băng hơn cần.</summary>
        TooSoft = 6,
        /// <summary>Bi cái chạm nhiều băng hơn cần.</summary>
        TooHard = 7,
        /// <summary>Bi cái không chạm đúng bi phải chạm trước.</summary>
        MissedFirstBall = 8,
        /// <summary>Đúng kỹ thuật nhưng bi cái không tới đích.</summary>
        MissedTarget = 9,
        /// <summary>Bi cái chạm băng ở số nhỏ hơn cần.</summary>
        NumberTooLow = 10,
        /// <summary>Bi cái chạm băng ở số lớn hơn cần.</summary>
        NumberTooHigh = 11,
        /// <summary>Bi cái chưa tới băng cần chạm, hoặc chạm băng không có số.</summary>
        MissedCushion = 12,
        /// <summary>Không ăn điểm theo luật 3 băng.</summary>
        NoScore = 13
    }

    [Serializable]
    public class LessonGoal
    {
        public LessonGoalKind kind;
        public BallId firstBall;
        public BallId targetBall;
        /// <summary><see cref="LessonGoalKind.CushionThenBall"/>: chạm bi nào cũng được, không riêng <see cref="targetBall"/>.</summary>
        public bool anyBall;
        public int minCushions;
        /// <summary>0 là không giới hạn trên.</summary>
        public int maxCushions;
        /// <summary>Điểm chạm dọc bắt buộc: 1 trô, −1 cúp, 0 không bắt buộc.</summary>
        public int topSpin;
        /// <summary>Điểm chạm ngang bắt buộc: 1 phải, −1 trái, 0 không bắt buộc.</summary>
        public int sideSpin;
        /// <summary><see cref="LessonGoalKind.CushionNumber"/>: chấm lần chạm băng thứ mấy, từ 1.</summary>
        public int cushionIndex;
        /// <summary><see cref="LessonGoalKind.CushionNumber"/>: khoảng số cho phép, trên thang có <see cref="ScaleRead.Arrival"/>.</summary>
        public double minNumber;
        public double maxNumber;
        /// <summary><see cref="LessonGoalKind.CushionNumber"/>: còn phải ăn điểm theo luật 3 băng.</summary>
        public bool mustScore;
    }

    /// <summary>Một bước của bài học: một thế bi nhỏ với hướng ngắm đặt sẵn và một mục tiêu.</summary>
    [Serializable]
    public class LessonStep
    {
        public string titleEn = "";
        public string titleVi = "";
        /// <summary>Việc cần làm, hiện trên thẻ đề bài.</summary>
        public string goalEn = "";
        public string goalVi = "";
        /// <summary>Một câu giải thích kỹ thuật, dòng phụ của thẻ đề bài.</summary>
        public string explainEn = "";
        public string explainVi = "";
        public string successEn = "";
        public string successVi = "";
        /// <summary>Nhận xét khi đúng kỹ thuật mà bi không tới đích.</summary>
        public string missEn = "";
        public string missVi = "";
        public BallLayout layout;
        public BallId cueBall;
        /// <summary>Hướng ngắm đặt sẵn, radian. Người chơi chỉ đổi điểm chạm và lực.</summary>
        public double aimAngle;
        /// <summary>Nút cần chỉ cho người mới: 0 không, 1 điểm chạm, 2 thanh lực.</summary>
        public int pointAt;
        public LessonGoal goal = new LessonGoal();
        /// <summary>Một cú đạt mục tiêu, test chạy lại mỗi khi đổi vật lý. Cũng là gợi ý.</summary>
        public Shot solution;

        // Bài bộ số (task 72). Bước kiểu cũ để trống.
        public LessonPart part;
        /// <summary>Phép tính, theo thứ tự hiện trên thẻ. Số hạng có dấu "=" là đáp số.</summary>
        public LessonTerm[] terms = Array.Empty<LessonTerm>();
        /// <summary>Các khung của phần Xem mẫu.</summary>
        public WatchFrame[] frames = Array.Empty<WatchFrame>();
        /// <summary>Các đáp số để chọn ở phần Tự tính.</summary>
        public double[] choices = Array.Empty<double>();

        /// <summary>Đáp số của phép tính, NaN là bước không có phép tính.</summary>
        public double Answer()
        {
            foreach (LessonTerm term in terms) if (term.op == "=") return term.value;
            return double.NaN;
        }
    }

    /// <summary>Một bài học, mỗi bài một file JSON (Assets/App/Resources/Lessons).</summary>
    [Serializable]
    public class Lesson
    {
        public string id = "";
        public int version;
        public int physicsVersion;
        public string nameEn = "";
        public string nameVi = "";
        public LessonStep[] steps = Array.Empty<LessonStep>();
        /// <summary>Các thang số của bộ, chỉ bài bộ số có.</summary>
        public NumberScale[] scales = Array.Empty<NumberScale>();
    }

    /// <summary>Chấm một cú trong bài học. C# thuần để test chạy lại được ngoài Unity.</summary>
    public static class LessonJudge
    {
        /// <summary>Hướng ngắm được lệch tối đa chừng này so với hướng đặt sẵn, radian (3°).</summary>
        public const double AimTolerance = 3 * Math.PI / 180;

        /// <summary>Điểm chạm phải lệch khỏi tâm ít nhất chừng này (theo bán kính bi, tối đa 0.5).</summary>
        public const double MinSpin = 0.1;

        // Như ScoreRule: bi tì vào băng tạo chuỗi va chạm rất nhẹ với cùng một băng, không tính thêm.
        internal const double MinRepeatStrength = 0.05;

        /// <summary>Chấm một cú. Bài bộ số thì người chơi tự ngắm nên không xét hướng, và cần <paramref name="lesson"/> để đọc số.</summary>
        public static LessonVerdict Judge(Lesson lesson, LessonStep step, Shot shot, ShotResult result)
        {
            if (step.part == LessonPart.None) return Judge(step, shot, result);
            LessonGoal goal = step.goal;
            if (goal.kind == LessonGoalKind.CushionNumber)
            {
                double number = LessonNumbers.Arrival(LessonNumbers.Find(lesson, ScaleRead.Arrival), result, step.cueBall, goal.cushionIndex);
                if (double.IsNaN(number)) return LessonVerdict.MissedCushion;
                if (number < goal.minNumber) return LessonVerdict.NumberTooLow;
                if (number > goal.maxNumber) return LessonVerdict.NumberTooHigh;
                return !goal.mustScore || result.scored ? LessonVerdict.Success : LessonVerdict.NoScore;
            }
            return Outcome(goal, step.cueBall, result);
        }

        public static LessonVerdict Judge(LessonStep step, Shot shot, ShotResult result)
        {
            if (AngleGap(shot.angle, step.aimAngle) > AimTolerance) return LessonVerdict.AimChanged;

            LessonGoal goal = step.goal;
            if (goal.topSpin > 0 && shot.topSpin < MinSpin) return LessonVerdict.NeedTopSpin;
            if (goal.topSpin < 0 && shot.topSpin > -MinSpin) return LessonVerdict.NeedBackSpin;
            if (goal.sideSpin > 0 && shot.sideSpin < MinSpin) return LessonVerdict.NeedRightSpin;
            if (goal.sideSpin < 0 && shot.sideSpin > -MinSpin) return LessonVerdict.NeedLeftSpin;

            return Outcome(goal, step.cueBall, result);
        }

        /// <summary>Chỉ chấm đường bi, không xét hướng ngắm và điểm chạm.</summary>
        public static LessonVerdict Outcome(LessonGoal goal, BallId cueBall, ShotResult result)
        {
            var balls = new List<BallId>();
            int cushions = 0, cushionsBeforeTarget = -1, cushionsBeforeFirstBall = -1;
            CushionId? lastCushion = null;
            foreach (ShotCollision hit in result.collisions)
            {
                if (hit.kind == CollisionKind.Cushion)
                {
                    if (hit.ball != cueBall) continue;
                    if (hit.cushion != lastCushion || hit.strength >= MinRepeatStrength) cushions++;
                    lastCushion = hit.cushion;
                    continue;
                }
                if (hit.ball != cueBall && hit.otherBall != cueBall) continue;
                BallId other = hit.ball == cueBall ? hit.otherBall : hit.ball;
                lastCushion = null;
                balls.Add(other);
                if (cushionsBeforeFirstBall < 0) cushionsBeforeFirstBall = cushions;
                if (other == goal.targetBall && cushionsBeforeTarget < 0) cushionsBeforeTarget = cushions;
            }

            switch (goal.kind)
            {
                case LessonGoalKind.BallThenBall:
                    if (balls.Count == 0 || balls[0] != goal.firstBall) return LessonVerdict.MissedFirstBall;
                    return balls.IndexOf(goal.targetBall) > 0 ? LessonVerdict.Success : LessonVerdict.MissedTarget;

                case LessonGoalKind.CushionCount:
                    if (balls.Count > 0) return LessonVerdict.MissedTarget;
                    if (cushions < goal.minCushions) return LessonVerdict.TooSoft;
                    if (goal.maxCushions > 0 && cushions > goal.maxCushions) return LessonVerdict.TooHard;
                    return LessonVerdict.Success;

                case LessonGoalKind.CushionThenBall:
                    int before = goal.anyBall ? cushionsBeforeFirstBall : cushionsBeforeTarget;
                    if (before >= Math.Max(1, goal.minCushions)) return LessonVerdict.Success;
                    return LessonVerdict.MissedTarget;

                case LessonGoalKind.Score:
                    return result.scored ? LessonVerdict.Success : LessonVerdict.NoScore;
            }
            return LessonVerdict.MissedTarget;
        }

        /// <summary>Khoảng cách giữa hai góc, radian trong [0, π].</summary>
        public static double AngleGap(double a, double b)
        {
            double d = Angles.Normalize(a - b);
            return d > Math.PI ? 2 * Math.PI - d : d;
        }
    }
}
