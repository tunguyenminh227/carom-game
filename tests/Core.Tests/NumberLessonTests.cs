using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Carom.Core;
using Carom.Shared;
using Xunit;

/// <summary>Bài bộ số (task 72): thang số, mục tiêu theo số, dữ liệu từng bài và danh mục chương.</summary>
public class NumberLessonTests
{
    private static readonly string Resources =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/App/Resources"));

    private static T Read<T>(string file) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(Resources, file)), new JsonSerializerOptions { IncludeFields = true });

    /// <summary>Mọi bài bộ số trong thư mục: bài mới chỉ cần thêm JSON là được kiểm.</summary>
    public static IEnumerable<object[]> NumberSteps()
    {
        foreach (string path in Directory.GetFiles(Path.Combine(Resources, "Lessons"), "*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            string file = "Lessons/" + Path.GetFileName(path);
            Lesson lesson = Read<Lesson>(file);
            for (int i = 0; i < lesson.steps.Length; i++)
                if (lesson.steps[i].part != LessonPart.None) yield return new object[] { file, i };
        }
    }

    private static NumberScale Scale(params (CushionId rail, double node, double number)[] marks) =>
        new NumberScale { marks = marks.Select(m => new RailNumber { rail = m.rail, node = m.node, number = m.number }).ToArray() };

    [Fact]
    public void Nut_cach_deu_va_hai_dau_la_goc_ban()
    {
        Assert.Equal(0.355, RailNodes.Spacing, 9);
        Vec3 corner = RailNodes.Position(new RailPoint(CushionId.Bottom, 0));
        Assert.Equal(-1.42, corner.x, 9);
        Assert.Equal(-0.7895, corner.z, 9);
        Vec3 middle = RailNodes.Position(new RailPoint(CushionId.Right, 2));
        Assert.Equal(1.4995, middle.x, 9);
        Assert.Equal(0, middle.z, 9);
    }

    [Fact]
    public void Duong_ngam_cham_dung_bang()
    {
        var cue = new Vec3(0, 0, 0);
        Assert.Equal(CushionId.Top, RailNodes.Hit(cue, Math.PI / 2, out _).rail);
        Assert.Equal(CushionId.Bottom, RailNodes.Hit(cue, 3 * Math.PI / 2, out _).rail);
        Assert.Equal(CushionId.Right, RailNodes.Hit(cue, 0, out _).rail);
        RailPoint left = RailNodes.Hit(cue, Math.PI, out _);
        Assert.Equal(CushionId.Left, left.rail);
        Assert.Equal(2, left.node, 9);
    }

    [Fact]
    public void Doc_so_giua_hai_nut_va_ngoai_day()
    {
        NumberScale scale = Scale((CushionId.Bottom, 0, 50), (CushionId.Bottom, 1, 45), (CushionId.Bottom, 2, 40));
        Assert.Equal(45, scale.Read(new RailPoint(CushionId.Bottom, 1)), 9);
        Assert.Equal(42.5, scale.Read(new RailPoint(CushionId.Bottom, 1.5)), 9);
        Assert.Equal(36, scale.Read(new RailPoint(CushionId.Bottom, 2.8)), 9);
        Assert.True(double.IsNaN(scale.Read(new RailPoint(CushionId.Bottom, 3.5))));
        // Sang băng ngắn: gần góc thì vẫn là số ở góc, xa thì không có số.
        Assert.Equal(50, scale.Read(new RailPoint(CushionId.Left, 0.3)), 9);
        Assert.True(double.IsNaN(scale.Read(new RailPoint(CushionId.Left, 2))));
        Assert.True(double.IsNaN(scale.Read(new RailPoint(CushionId.Top, 1))));
    }

    [Fact]
    public void Tim_cho_ghi_so()
    {
        // Thang chạy qua góc: mỗi băng một dãy, số khác nhau.
        NumberScale scale = Scale((CushionId.Left, 2, 70), (CushionId.Left, 0, 50), (CushionId.Bottom, 0, 50), (CushionId.Bottom, 1, 45));
        Assert.True(scale.Locate(60, out RailPoint left));
        Assert.Equal(CushionId.Left, left.rail);
        Assert.Equal(1, left.node, 9);
        Assert.True(scale.Locate(47, out RailPoint bottom));
        Assert.Equal(CushionId.Bottom, bottom.rail);
        Assert.Equal(0.6, bottom.node, 9);
        Assert.False(scale.Locate(30, out _));
    }

    /// <summary>Kết quả giả: bi trắng chạm băng ở các chỗ này, rồi chạm hai bi.</summary>
    private static ShotResult Fake(bool scored, params (CushionId rail, double x)[] cushions)
    {
        var hits = new List<ShotCollision>();
        foreach ((CushionId rail, double x) in cushions)
            hits.Add(new ShotCollision { time = hits.Count, kind = CollisionKind.Cushion, cushion = rail, position = new Vec3(x, 0, 0), strength = 1 });
        foreach (BallId ball in new[] { BallId.Red, BallId.Yellow })
            hits.Add(new ShotCollision { time = hits.Count, kind = CollisionKind.Ball, otherBall = ball, strength = 1 });
        // Sau bi thứ hai thì không tính nữa.
        hits.Add(new ShotCollision { time = hits.Count, kind = CollisionKind.Cushion, cushion = CushionId.Bottom, strength = 1 });
        return new ShotResult { collisions = hits.ToArray(), scored = scored };
    }

    private static LessonVerdict JudgeFake(LessonGoal goal, ShotResult result)
    {
        NumberScale scale = Scale((CushionId.Bottom, 4, 40), (CushionId.Bottom, 6, 20), (CushionId.Bottom, 7, 10));
        scale.read = ScaleRead.Arrival;
        var step = new LessonStep { part = LessonPart.Solve, goal = goal };
        // Hướng ngắm không khớp aimAngle của bước: bài bộ số vẫn chấm bình thường.
        return LessonJudge.Judge(new Lesson { scales = new[] { scale }, steps = new[] { step } }, step, new Shot { angle = 2 }, result);
    }

    [Fact]
    public void Cham_theo_so_o_bang_thu_n()
    {
        var goal = new LessonGoal { kind = LessonGoalKind.CushionNumber, cushionIndex = 3, minNumber = 17, maxNumber = 23, mustScore = true };
        const double at20 = 0.71, node = 0.355;
        ShotResult Third(bool scored, double x) => Fake(scored, (CushionId.Top, 0), (CushionId.Right, 0), (CushionId.Bottom, x));
        Assert.Equal(LessonVerdict.Success, JudgeFake(goal, Third(true, at20)));
        Assert.Equal(LessonVerdict.NoScore, JudgeFake(goal, Third(false, at20)));
        Assert.Equal(LessonVerdict.NumberTooHigh, JudgeFake(goal, Third(true, at20 - node / 2)));
        Assert.Equal(LessonVerdict.NumberTooLow, JudgeFake(goal, Third(true, at20 + node / 2)));
        Assert.Equal(LessonVerdict.MissedCushion, JudgeFake(goal, Fake(false, (CushionId.Top, 0), (CushionId.Bottom, at20))));
        Assert.Equal(LessonVerdict.MissedCushion, JudgeFake(goal, Fake(true, (CushionId.Top, 0), (CushionId.Right, 0), (CushionId.Top, at20))));

        goal.mustScore = false;
        Assert.Equal(LessonVerdict.Success, JudgeFake(goal, Third(false, at20)));

        // Bài chấm ở băng thứ năm.
        goal.cushionIndex = 5;
        Assert.Equal(LessonVerdict.Success, JudgeFake(goal, Fake(true, (CushionId.Top, 0), (CushionId.Right, 0), (CushionId.Bottom, 0), (CushionId.Left, 0), (CushionId.Bottom, at20))));
        Assert.Equal(LessonVerdict.MissedCushion, JudgeFake(goal, Third(true, at20)));
    }

    [Fact]
    public void Cham_theo_luat_an_diem()
    {
        var goal = new LessonGoal { kind = LessonGoalKind.Score };
        Assert.Equal(LessonVerdict.Success, JudgeFake(goal, Fake(true)));
        Assert.Equal(LessonVerdict.NoScore, JudgeFake(goal, Fake(false)));
    }

    [Theory]
    [MemberData(nameof(NumberSteps))]
    public void Du_lieu_buoc_khop_nhau(string file, int index)
    {
        Lesson lesson = Read<Lesson>(file);
        LessonStep step = lesson.steps[index];
        double sum = 0;
        foreach (LessonTerm term in step.terms)
        {
            NumberScale scale = LessonNumbers.Find(lesson, term.scale);
            Assert.True(term.op == "/" ? IsColor(term.color) : term.scale == "" ? term.nameEn != "" && term.nameVi != "" && IsColor(term.color) : scale != null, term.scale);
            if (scale != null) Assert.True(scale.Locate(term.value + term.shift, out _), term.scale + " " + term.value);
            if (term.op == "=") Assert.Equal(sum, term.value, 9);
            else if (term.op == "/") sum /= term.value;
            else sum += term.op == "-" ? -term.value : term.value;
        }
        foreach (NumberScale scale in lesson.scales) Assert.True(IsColor(scale.color) && scale.nameEn != "" && scale.nameVi != "", scale.id);

        // Cú mẫu ngắm đúng đáp số, và điểm đầu đọc ngược lại cũng khớp.
        Vec3 cue = step.layout.Get(step.cueBall);
        NumberScale aim = LessonNumbers.Find(lesson, ScaleRead.Aim), start = LessonNumbers.Find(lesson, ScaleRead.Start);
        LessonTerm aimTerm = LessonNumbers.TermOf(step, aim), startTerm = LessonNumbers.TermOf(step, start);
        if (aimTerm != null) Assert.InRange(LessonNumbers.Ahead(aim, cue, step.solution.angle), aimTerm.value - aim.Unit() / 2, aimTerm.value + aim.Unit() / 2);
        if (startTerm != null) Assert.InRange(LessonNumbers.Behind(start, cue, step.solution.angle), startTerm.value - start.Unit() / 2, startTerm.value + start.Unit() / 2);

        if (step.part == LessonPart.Watch)
        {
            Assert.NotEmpty(step.frames);
            foreach (WatchFrame frame in step.frames)
            {
                Assert.True(frame.textEn != "" && frame.textVi != "");
                Assert.InRange(frame.now, -1, step.terms.Length - 1);
                Assert.All(frame.unknown, i => Assert.InRange(i, 0, step.terms.Length - 1));
                Assert.True(frame.values.Length == 0 || frame.values.Length == step.terms.Length);
            }
        }
        if (step.part == LessonPart.Solve)
        {
            Assert.InRange(step.choices.Length, 2, 4);
            Assert.Single(step.choices, c => Math.Abs(c - step.Answer()) < 1e-9);
        }
    }

    [Theory]
    [MemberData(nameof(NumberSteps))]
    public void Ngam_lech_mot_so_van_dat(string file, int index)
    {
        // Số ở đây tính theo mức đọc của thang (thang đếm theo nút thì 0,1).
        // Ngắm lệch 0,5 số mỗi bên phải đạt, lệch 1 số thì ít nhất một nửa đạt: ngón tay không ngắm chuẩn hơn được.
        Lesson lesson = Read<Lesson>(file);
        LessonStep step = lesson.steps[index];
        NumberScale aim = LessonNumbers.Find(lesson, ScaleRead.Aim);
        LessonTerm term = LessonNumbers.TermOf(step, aim);
        if (term == null) return;
        bool Passes(double off)
        {
            Assert.True(aim.Locate(term.value + off * aim.Unit(), out RailPoint at));
            Shot shot = step.solution;
            shot.angle = LessonNumbers.AngleTo(step.layout.Get(step.cueBall), at);
            return LessonJudge.Judge(lesson, step, shot, ShotSimulator.Run(step.layout, shot, false)) == LessonVerdict.Success;
        }
        Assert.True(Passes(-0.5) && Passes(0.5));
        Assert.True(Passes(-1) || Passes(1));
    }

    /// <summary>Bài bộ số thật, không tính bài thử.</summary>
    public static IEnumerable<object[]> NumberLessonFiles() =>
        NumberSteps().Select(s => (string)s[0]).Where(f => f.Contains("bai-hoc-")).Distinct().Select(f => new object[] { f });

    [Theory]
    [MemberData(nameof(NumberLessonFiles))]
    public void Bai_that_du_phan_va_du_the(string file)
    {
        LessonStep[] steps = Read<Lesson>(file).steps;
        Assert.Equal(LessonPart.Watch, steps[0].part);
        Assert.Contains(steps, s => s.part == LessonPart.Follow);
        Assert.Equal(LessonPart.Solve, steps[steps.Length - 1].part);
        // Người chơi tự ăn điểm ít nhất hai thế.
        Assert.True(steps.Count(s => s.part != LessonPart.Watch && s.goal.mustScore) >= 2);
        // Dài hơn thì chữ tràn khỏi thẻ, tên bước đè lên thẻ (đo trên máy 16:9, 20:9 và 4:3).
        foreach (LessonStep step in steps)
        {
            Assert.All(new[] { step.titleEn, step.titleVi }, t => Assert.InRange(t.Length, 1, 10));
            Assert.All(step.frames, f => Assert.True(f.textEn.Length <= 62 && f.textVi.Length <= 62, f.textVi));
        }
    }

    [Fact]
    public void Bo_50_khop_bang_so_da_chot()
    {
        Lesson lesson = Read<Lesson>("Lessons/bai-hoc-4.json");
        NumberSystem system = NumberCatalog.Fifty;
        NumberScale startScale = LessonNumbers.Find(lesson, ScaleRead.Start), arrivalScale = LessonNumbers.Find(lesson, ScaleRead.Arrival);
        var starts = new HashSet<double>();
        int adjusted = 0;
        foreach (LessonStep step in lesson.steps)
        {
            double start = LessonNumbers.TermOf(step, startScale).value, arrival = LessonNumbers.TermOf(step, arrivalScale).value;
            starts.Add(start);
            Assert.Equal(system.gameAim(start, arrival), step.Answer(), 9);
            Assert.Equal(system.stroke.speed, step.solution.speed, 9);
            Assert.Equal(system.stroke.side, step.solution.sideSpin, 9);
            Assert.Equal(system.stroke.top, step.solution.topSpin, 9);

            // Thế phải bù: quên bù thì trượt, không thì người học không thấy vì sao phải bù.
            double plain = system.aimFor(start, arrival);
            if (Math.Abs(plain - step.Answer()) < 1e-9) continue;
            adjusted++;
            Assert.True(LessonNumbers.Find(lesson, ScaleRead.Aim).Locate(plain, out RailPoint at));
            Shot shot = step.solution;
            shot.angle = LessonNumbers.AngleTo(step.layout.Get(step.cueBall), at);
            Assert.NotEqual(LessonVerdict.Success, LessonJudge.Judge(lesson, step, shot, ShotSimulator.Run(step.layout, shot, false)));
        }
        Assert.True(starts.Count >= 5);
        Assert.True(adjusted >= 1);
        // Số ở nút khớp bảng đã chốt trong docs/bo-so.md.
        foreach ((NumberScale used, NumberScale agreed) in new[] { (startScale, system.start), (arrivalScale, system.arrival), (LessonNumbers.Find(lesson, ScaleRead.Aim), system.aim) })
            foreach (RailNumber mark in used.marks) Assert.Equal(agreed.Read(new RailPoint(mark.rail, mark.node)), mark.number, 9);
    }

    [Fact]
    public void Muc_doc_so()
    {
        var dots = new NumberScale { unit = 0.1 };
        Assert.Equal(2.1, dots.Round(2.13), 9);
        Assert.Equal(2, new NumberScale().Round(2.13), 9); // không ghi thì đọc tới số nguyên như Bộ 50
    }

    [Fact]
    public void Ba_bang_con_khop_bang_so_da_chot()
    {
        Lesson lesson = Read<Lesson>("Lessons/bai-hoc-5.json");
        NumberSystem system = NumberCatalog.Half;
        NumberScale startScale = LessonNumbers.Find(lesson, ScaleRead.Start), aimScale = LessonNumbers.Find(lesson, ScaleRead.Aim),
            arrivalScale = LessonNumbers.Find(lesson, ScaleRead.Arrival);
        Assert.True(lesson.steps.Count(s => s.part != LessonPart.Watch && s.goal.mustScore) >= 4);
        foreach (LessonStep step in lesson.steps)
        {
            LessonTerm back = LessonNumbers.TermOf(step, arrivalScale);
            double start = LessonNumbers.TermOf(step, startScale).value, arrival = back.value + back.shift;
            // Bảng đã chốt ghi điểm đánh mỗi nút 2, bài đếm mỗi nút 1.
            Assert.Equal(system.gameAim(start, arrival) / 2, step.Answer(), 9);
            Assert.Equal(system.stroke.speed, step.solution.speed, 9);
            Assert.Equal(system.stroke.side, step.solution.sideSpin, 9);
            Assert.Equal(system.stroke.top, step.solution.topSpin, 9);

            LessonVerdict Shoot(double aim)
            {
                Assert.True(aimScale.Locate(aim, out RailPoint at));
                Shot shot = step.solution;
                shot.angle = LessonNumbers.AngleTo(step.layout.Get(step.cueBall), at);
                return LessonJudge.Judge(lesson, step, shot, ShotSimulator.Run(step.layout, shot, false));
            }
            // Lệch tới 0,15 nút mỗi bên vẫn đạt. Quét mịn vì có thế trượt ở một khe rất hẹp ngay cạnh tâm.
            for (int i = -75; i <= 75; i++) Assert.Equal(LessonVerdict.Success, Shoot(step.Answer() + i * 0.002));
            // Quên lùi thì trượt.
            if (back.value > 0) Assert.NotEqual(LessonVerdict.Success, Shoot(start / 2));
        }
        foreach ((NumberScale used, NumberScale agreed, double times) in new[] { (startScale, system.start, 1.0), (arrivalScale, system.arrival, 1.0), (aimScale, system.aim, 2.0) })
            foreach (RailNumber mark in used.marks) Assert.Equal(agreed.Read(new RailPoint(mark.rail, mark.node)), mark.number * times, 9);
    }

    [Fact]
    public void Danh_muc_du_ba_chuong()
    {
        var catalog = Read<LessonCatalog>("LessonCatalog.json");
        Assert.Equal(new[] { 6, 4, 4 }, catalog.chapters.Select(c => c.lessons.Length));
        Assert.Equal(14, catalog.Count);
        Assert.All(catalog.chapters, c => Assert.True(c.nameEn != "" && c.nameVi != ""));
        Assert.All(catalog.chapters.SelectMany(c => c.lessons), l => Assert.True(l.nameEn != "" && l.nameVi != ""));
        // Ba bài cũ giữ số 1–3, vì tiến độ lưu theo tên file bai-hoc-n.
        for (int i = 1; i <= 3; i++)
            Assert.Equal(Read<Lesson>("Lessons/bai-hoc-" + i + ".json").nameVi, catalog.chapters[0].lessons[i - 1].nameVi);
    }

    [Fact]
    public void Mo_khoa_theo_thu_tu_trong_chuong()
    {
        LessonChapter Chapter(int count) => new LessonChapter { lessons = Enumerable.Range(0, count).Select(_ => new LessonEntry()).ToArray() };
        var catalog = new LessonCatalog { chapters = new[] { Chapter(3), Chapter(2) } };
        Assert.Equal(new[] { -1, 0, 0, 0, 1, 1, -1 }, Enumerable.Range(0, 7).Select(catalog.ChapterOf));

        bool All(int i) => true;
        bool None(int i) => false;
        Assert.True(catalog.IsUnlocked(1, All, None));
        Assert.False(catalog.IsUnlocked(2, All, None));
        Assert.True(catalog.IsUnlocked(2, All, i => i == 1));
        Assert.True(catalog.IsUnlocked(4, All, None)); // bài đầu chương sau
        Assert.False(catalog.IsUnlocked(5, All, i => i <= 3));
        Assert.True(catalog.IsUnlocked(3, All, i => i == 3)); // đã xong thì không khoá lại

        // Bài 2 chưa soạn: không mở được, bài 3 chờ bài 1.
        bool No2(int i) => i != 2;
        Assert.False(catalog.IsUnlocked(2, No2, i => i == 1));
        Assert.Equal(1, catalog.Requires(3, No2));
        Assert.Equal(3, catalog.Next(1, No2));
        Assert.Equal(0, catalog.Next(5, All));
    }

    private static bool IsColor(string color) => color.Length == 7 && color[0] == '#' && color.Skip(1).All(Uri.IsHexDigit);
}
