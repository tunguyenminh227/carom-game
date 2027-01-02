using System;
using System.Collections.Generic;
using Carom.Shared;

namespace Carom.Core
{
    /// <summary>Phần của một bước bài bộ số (task 72). None là bước kiểu cũ: hướng ngắm đặt sẵn.</summary>
    public enum LessonPart
    {
        None = 0,
        /// <summary>Xem mẫu: từng khung trong <see cref="LessonStep.frames"/>, người chơi không đánh.</summary>
        Watch = 1,
        /// <summary>Làm theo: có đường mẫu và số chạy theo lúc xoay cơ.</summary>
        Follow = 2,
        /// <summary>Tự tính: chọn một trong <see cref="LessonStep.choices"/> rồi mới đánh, không có đường mẫu.</summary>
        Solve = 3
    }

    /// <summary>Số của một thang được đọc ở đâu.</summary>
    public enum ScaleRead
    {
        None = 0,
        /// <summary>Đường ngắm kéo tới hàng nút phía trước bi cái.</summary>
        Aim = 1,
        /// <summary>Đường ngắm kéo ngược về hàng nút phía sau bi cái.</summary>
        Start = 2,
        /// <summary>Chỗ bi cái chạm băng thứ <see cref="LessonGoal.cushionIndex"/>.</summary>
        Arrival = 3
    }

    /// <summary>Số ghi ở một nút. Nút đếm từ trái sang phải (băng dài, 0–8) hoặc từ dưới lên trên (băng
    /// ngắn, 0–4). Hai đầu là góc bàn: không có nút nhưng vẫn ghi số được.</summary>
    [Serializable]
    public class RailNumber
    {
        public CushionId rail;
        public double node;
        public double number;
    }

    /// <summary>Một thang số của bộ, ví dụ "điểm đánh". Mỗi bộ tự khai số nào ở nút nào.</summary>
    [Serializable]
    public class NumberScale
    {
        public string id = "";
        public string nameEn = "";
        public string nameVi = "";
        /// <summary>Màu số trên bàn và trong phép tính, dạng #rrggbb.</summary>
        public string color = "";
        public ScaleRead read;
        /// <summary>Đọc số tới mức nào: số đang chạy theo cơ làm tròn tới mức này, lệch dưới một nửa là khớp. 0 là 1.
        /// Thang đếm theo nút (mỗi nút 1) thì cần 0,1.</summary>
        public double unit;
        public RailNumber[] marks = Array.Empty<RailNumber>();

        /// <summary>Mức đọc số, xem <see cref="unit"/>.</summary>
        public double Unit() => unit > 0 ? unit : 1;

        public double Round(double number) => Math.Round(number / Unit()) * Unit();

        /// <summary>Số ở một chỗ trên hàng nút, nội suy giữa hai nút. Xa số gần nhất quá một nút thì NaN.</summary>
        public double Read(RailPoint at)
        {
            RailNumber low = null, high = null, near = null, second = null;
            foreach (RailNumber mark in marks)
            {
                if (mark.rail != at.rail) continue;
                if (mark.node <= at.node && (low == null || mark.node > low.node)) low = mark;
                if (mark.node >= at.node && (high == null || mark.node < high.node)) high = mark;
            }
            if (low != null && high != null)
                return low == high ? low.number : Lerp(low, high, at.node);

            // Ngoài dãy số: kéo dài thêm tối đa một nút theo hai số gần nhất.
            near = low ?? high;
            if (near != null)
            {
                if (Math.Abs(near.node - at.node) > 1) return double.NaN;
                foreach (RailNumber mark in marks)
                {
                    if (mark.rail != at.rail || mark == near) continue;
                    if (second == null || Math.Abs(mark.node - near.node) < Math.Abs(second.node - near.node)) second = mark;
                }
                return second == null ? near.number : Lerp(near, second, at.node);
            }

            // Băng này không có số: lấy số ở góc bên cạnh nếu đủ gần.
            Vec3 point = RailNodes.Position(at);
            double best = RailNodes.Spacing;
            foreach (RailNumber mark in marks)
            {
                double distance = (RailNodes.Position(new RailPoint(mark.rail, mark.node)) - point).Length();
                if (distance > best) continue;
                best = distance;
                near = mark;
            }
            return near == null ? double.NaN : near.number;
        }

        /// <summary>Chỗ ghi số này trên hàng nút, kể cả số nằm giữa hai nút. false là thang không có số đó.</summary>
        public bool Locate(double number, out RailPoint at)
        {
            foreach (RailNumber mark in marks)
                if (Math.Abs(mark.number - number) < 1e-9) { at = new RailPoint(mark.rail, mark.node); return true; }
            for (int i = 0; i + 1 < marks.Length; i++)
            {
                RailNumber a = marks[i], b = marks[i + 1];
                if (a.rail != b.rail || (number - a.number) * (number - b.number) > 0) continue;
                at = new RailPoint(a.rail, a.node + (b.node - a.node) * (number - a.number) / (b.number - a.number));
                return true;
            }
            at = default;
            return false;
        }

        private static double Lerp(RailNumber a, RailNumber b, double node) =>
            a.number + (b.number - a.number) * (node - a.node) / (b.node - a.node);
    }

    /// <summary>Một số hạng của phép tính, ví dụ "− Điểm trúng 20". Ép phê không nằm trên băng thì để trống
    /// <see cref="scale"/> và tự ghi tên, màu.</summary>
    [Serializable]
    public class LessonTerm
    {
        /// <summary>Dấu đứng trước: "", "+", "-", "/", "=". Tính lần lượt từ trái sang.</summary>
        public string op = "";
        public string scale = "";
        public string nameEn = "";
        public string nameVi = "";
        public string color = "";
        public double value;
        /// <summary>Số trên thang = <see cref="value"/> + shift. Ví dụ "Lùi 1" ứng với điểm trúng 2 thì shift là 1.</summary>
        public double shift;
    }

    /// <summary>Một khung của phần Xem mẫu.</summary>
    [Serializable]
    public class WatchFrame
    {
        public string textEn = "";
        public string textVi = "";
        /// <summary>Số hạng đang nói tới (vị trí trong <see cref="LessonStep.terms"/>), −1 là không có.</summary>
        public int now = -1;
        /// <summary>Số hạng chưa biết, hiện dấu hỏi.</summary>
        public int[] unknown = Array.Empty<int>();
        /// <summary>Giá trị thay cho <see cref="LessonTerm.value"/> ở khung này, ví dụ lúc đoán thử. Trống là dùng giá trị thật.</summary>
        public double[] values = Array.Empty<double>();
        /// <summary>Vẽ đường từ băng cuối tới hai bi, để nhìn ngược ra điểm trúng.</summary>
        public bool traceBack;
        /// <summary>Vẽ đường ngắm tới số điểm đánh của khung, kéo ngược về sau bi cái để đọc điểm đầu.</summary>
        public bool showAim;
        /// <summary>Khoanh chỗ ngắm trên hàng nút.</summary>
        public bool ringAim;
        /// <summary>Cho bi chạy cú mẫu.</summary>
        public bool play;
    }

    /// <summary>Một chỗ trên hàng nút quanh bàn.</summary>
    public struct RailPoint
    {
        public CushionId rail;
        public double node;

        public RailPoint(CushionId rail, double node)
        {
            this.rail = rail;
            this.node = node;
        }
    }

    /// <summary>Hàng nút trên thành gỗ. Đo từ model bàn: mỗi băng dài 7 nút, băng ngắn 3 nút, cách đều nhau.</summary>
    public static class RailNodes
    {
        /// <summary>Tâm nút cách mép băng, mét. Đo từ Carom_Table_Render.fbx.</summary>
        public const double RowOffset = 0.0795;
        public const int LongNodes = 8, ShortNodes = 4;
        /// <summary>Khoảng cách hai nút liền nhau, băng dài và băng ngắn bằng nhau.</summary>
        public const double Spacing = TableSpec.Length / LongNodes;

        private const double RowX = TableSpec.Length / 2 + RowOffset, RowZ = TableSpec.Width / 2 + RowOffset;

        public static bool IsLong(CushionId rail) => rail == CushionId.Top || rail == CushionId.Bottom;

        public static Vec3 Position(RailPoint at)
        {
            double along = at.node * Spacing;
            switch (at.rail)
            {
                case CushionId.Top: return new Vec3(along - TableSpec.Length / 2, 0, RowZ);
                case CushionId.Bottom: return new Vec3(along - TableSpec.Length / 2, 0, -RowZ);
                case CushionId.Left: return new Vec3(-RowX, 0, along - TableSpec.Width / 2);
                default: return new Vec3(RowX, 0, along - TableSpec.Width / 2);
            }
        }

        /// <summary>Đi thẳng từ một điểm trên bàn theo hướng này thì tới chỗ nào trên hàng nút.</summary>
        public static RailPoint Hit(Vec3 from, double angle, out Vec3 point)
        {
            double dx = Math.Cos(angle), dz = Math.Sin(angle);
            double toX = Math.Abs(dx) < 1e-12 ? double.MaxValue : ((dx > 0 ? RowX : -RowX) - from.x) / dx;
            double toZ = Math.Abs(dz) < 1e-12 ? double.MaxValue : ((dz > 0 ? RowZ : -RowZ) - from.z) / dz;
            double t = Math.Min(toX, toZ);
            point = new Vec3(from.x + dx * t, 0, from.z + dz * t);
            return toZ <= toX
                ? At(dz > 0 ? CushionId.Top : CushionId.Bottom, point)
                : At(dx > 0 ? CushionId.Right : CushionId.Left, point);
        }

        /// <summary>Chỗ trên băng <paramref name="rail"/> ngang với một điểm trên bàn.</summary>
        public static RailPoint At(CushionId rail, Vec3 point)
        {
            double node = IsLong(rail) ? (point.x + TableSpec.Length / 2) / Spacing : (point.z + TableSpec.Width / 2) / Spacing;
            return new RailPoint(rail, Math.Max(0, Math.Min(IsLong(rail) ? LongNodes : ShortNodes, node)));
        }
    }

    /// <summary>Đọc số của một cú trong bài bộ số.</summary>
    public static class LessonNumbers
    {
        public static NumberScale Find(Lesson lesson, string id)
        {
            foreach (NumberScale scale in lesson.scales) if (scale.id == id) return scale;
            return null;
        }

        public static NumberScale Find(Lesson lesson, ScaleRead read)
        {
            foreach (NumberScale scale in lesson.scales) if (scale.read == read) return scale;
            return null;
        }

        /// <summary>Số hạng ghi trên thang này, null là phép tính không dùng.</summary>
        public static LessonTerm TermOf(LessonStep step, NumberScale scale)
        {
            if (scale != null) foreach (LessonTerm term in step.terms) if (term.scale == scale.id) return term;
            return null;
        }

        /// <summary>Số ở hàng nút phía trước bi cái, NaN là chỗ đó không có số.</summary>
        public static double Ahead(NumberScale scale, Vec3 cue, double angle) =>
            scale == null ? double.NaN : scale.Read(RailNodes.Hit(cue, angle, out _));

        /// <summary>Số ở hàng nút phía sau bi cái.</summary>
        public static double Behind(NumberScale scale, Vec3 cue, double angle) => Ahead(scale, cue, angle + Math.PI);

        /// <summary>Hướng từ một điểm trên bàn tới một chỗ trên hàng nút.</summary>
        public static double AngleTo(Vec3 from, RailPoint to)
        {
            Vec3 d = RailNodes.Position(to) - from;
            return Angles.Normalize(Math.Atan2(d.z, d.x));
        }

        /// <summary>Các lần bi cái chạm băng trước khi chạm bi thứ hai, đếm như <see cref="ScoreRule"/>.</summary>
        public static List<ShotCollision> Cushions(ShotResult result, BallId cueBall)
        {
            var hits = new List<ShotCollision>();
            BallId? firstBall = null;
            CushionId? last = null;
            foreach (ShotCollision hit in result.collisions)
            {
                if (hit.kind == CollisionKind.Cushion)
                {
                    if (hit.ball != cueBall) continue;
                    if (hit.cushion != last || hit.strength >= LessonJudge.MinRepeatStrength) hits.Add(hit);
                    last = hit.cushion;
                    continue;
                }
                if (hit.ball != cueBall && hit.otherBall != cueBall) continue;
                BallId other = hit.ball == cueBall ? hit.otherBall : hit.ball;
                last = null;
                if (firstBall == null) firstBall = other;
                else if (firstBall != other) break;
            }
            return hits;
        }

        /// <summary>Số ở chỗ bi cái chạm băng thứ <paramref name="cushionIndex"/> (từ 1). NaN là không chạm đủ băng,
        /// hoặc chạm băng không có số.</summary>
        public static double Arrival(NumberScale scale, ShotResult result, BallId cueBall, int cushionIndex)
        {
            if (scale == null || cushionIndex < 1) return double.NaN;
            List<ShotCollision> hits = Cushions(result, cueBall);
            if (hits.Count < cushionIndex) return double.NaN;
            ShotCollision hit = hits[cushionIndex - 1];
            foreach (RailNumber mark in scale.marks)
                if (mark.rail == hit.cushion) return scale.Read(RailNodes.At(hit.cushion, hit.position));
            return double.NaN;
        }
    }

    /// <summary>Tên một bài trong danh mục. Bài chưa soạn xong thì chưa có file, danh sách ghi "sắp có".</summary>
    [Serializable]
    public class LessonEntry
    {
        public string nameEn = "";
        public string nameVi = "";
    }

    [Serializable]
    public class LessonChapter
    {
        public string nameEn = "";
        public string nameVi = "";
        public LessonEntry[] lessons = Array.Empty<LessonEntry>();
    }

    /// <summary>Danh mục bài theo chương (Assets/App/Resources/LessonCatalog.json). Số bài đếm liền từ 1 qua các chương.</summary>
    [Serializable]
    public class LessonCatalog
    {
        public LessonChapter[] chapters = Array.Empty<LessonChapter>();

        public int Count
        {
            get
            {
                int count = 0;
                foreach (LessonChapter chapter in chapters) count += chapter.lessons.Length;
                return count;
            }
        }

        /// <summary>Số của bài đầu chương.</summary>
        public int FirstOf(int chapter)
        {
            int first = 1;
            for (int i = 0; i < chapter; i++) first += chapters[i].lessons.Length;
            return first;
        }

        /// <summary>Chương chứa bài này, −1 là không có bài đó.</summary>
        public int ChapterOf(int lesson)
        {
            for (int i = 0; i < chapters.Length; i++)
                if (lesson >= FirstOf(i) && lesson < FirstOf(i) + chapters[i].lessons.Length) return i;
            return -1;
        }

        /// <summary>Bài phải xong trước để mở bài này: bài có sẵn gần nhất đứng trước trong cùng chương. 0 là luôn mở.</summary>
        public int Requires(int lesson, Func<int, bool> available)
        {
            int chapter = ChapterOf(lesson);
            if (chapter < 0) return 0;
            for (int i = lesson - 1; i >= FirstOf(chapter); i--) if (available(i)) return i;
            return 0;
        }

        /// <summary>Đã xong thì luôn học lại được, kể cả khi danh mục đổi thứ tự.</summary>
        public bool IsUnlocked(int lesson, Func<int, bool> available, Func<int, bool> done)
        {
            if (!available(lesson)) return false;
            int before = Requires(lesson, available);
            return before == 0 || done(before) || done(lesson);
        }

        /// <summary>Bài có sẵn kế tiếp, 0 là hết.</summary>
        public int Next(int lesson, Func<int, bool> available)
        {
            for (int i = lesson + 1; i <= Count; i++) if (available(i)) return i;
            return 0;
        }
    }
}
