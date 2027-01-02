using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Carom.Core;
using Carom.Shared;
using Xunit;

/// <summary>
/// Bài học (task 26): mỗi bước phải giải được, giải được ở dải lực rộng (người mới đánh không
/// chuẩn vẫn qua), và không dùng đúng kỹ thuật thì không qua. Chạy lại mỗi khi đổi vật lý.
/// </summary>
public class LessonTests
{
    private static readonly string Folder =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/App/Resources/Lessons"));

    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };

    public static IEnumerable<object[]> Steps()
    {
        foreach (string file in Directory.GetFiles(Folder, "*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            Lesson lesson = Load(file);
            for (int i = 0; i < lesson.steps.Length; i++) yield return new object[] { Path.GetFileName(file), i };
        }
    }

    private static Lesson Load(string file) => JsonSerializer.Deserialize<Lesson>(File.ReadAllText(file), Json);

    private static LessonStep Step(string file, int index) => Load(Path.Combine(Folder, file)).steps[index];

    [Fact]
    public void Du_bai_dung_dinh_dang()
    {
        string[] files = Directory.GetFiles(Folder, "*.json").OrderBy(f => f, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "bai-hoc-1", "bai-hoc-2", "bai-hoc-3", "bai-hoc-4", "bai-hoc-5" }, files.Select(Path.GetFileNameWithoutExtension));
        foreach (string file in files)
        {
            Lesson lesson = Load(file);
            Assert.Equal(Path.GetFileNameWithoutExtension(file), lesson.id);
            Assert.True(lesson.version >= 1);
            Assert.Equal(TableSpec.PhysicsVersion, lesson.physicsVersion);
            Assert.False(string.IsNullOrWhiteSpace(lesson.nameEn));
            Assert.False(string.IsNullOrWhiteSpace(lesson.nameVi));
            Assert.NotEmpty(lesson.steps);
            foreach (LessonStep step in lesson.steps)
            {
                // Đủ chữ hai thứ tiếng (task 57).
                foreach (string text in new[] { step.titleEn, step.titleVi, step.goalEn, step.goalVi,
                    step.explainEn, step.explainVi, step.successEn, step.successVi })
                    Assert.False(string.IsNullOrWhiteSpace(text), lesson.id);
                Assert.True(step.layout.IsValid(), lesson.id);
                Assert.True(step.solution.IsValid(), lesson.id);
                Assert.Equal(step.cueBall, step.solution.cueBall);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Steps))]
    public void Loi_giai_mau_dat_muc_tieu(string file, int index)
    {
        LessonStep step = Step(file, index);
        ShotResult result = ShotSimulator.Run(step.layout, step.solution, false);
        Assert.Equal(LessonVerdict.Success, LessonJudge.Judge(Load(Path.Combine(Folder, file)), step, step.solution, result));
    }

    [Theory]
    [MemberData(nameof(Steps))]
    public void Danh_lech_chut_van_dat(string file, int index)
    {
        // Lực ±0.5 m/s (khoảng ±7% thanh lực), điểm chạm ±0.05: ít nhất 80% vẫn đạt.
        LessonStep step = Step(file, index);
        if (step.part != LessonPart.None) return; // bài bộ số giữ cố định lực, xem NumberLessonTests
        int total = 0, ok = 0;
        foreach (double dv in new[] { -0.5, -0.25, 0, 0.25, 0.5 })
        foreach (double ds in new[] { -0.05, 0, 0.05 })
        {
            Shot shot = step.solution;
            shot.speed += dv;
            if (step.goal.topSpin != 0) shot.topSpin += ds;
            if (step.goal.sideSpin != 0) shot.sideSpin += ds;
            if (!shot.IsValid()) continue;
            total++;
            if (LessonJudge.Judge(step, shot, ShotSimulator.Run(step.layout, shot, false)) == LessonVerdict.Success) ok++;
        }
        Assert.True(ok >= 0.8 * total, $"{file} bước {index + 1}: {ok}/{total}");
    }

    [Theory]
    [MemberData(nameof(Steps))]
    public void Khong_dung_ky_thuat_thi_khong_dat(string file, int index)
    {
        // Bước có điểm chạm bắt buộc: đánh giữa bi ở mọi lực gần như không ra đúng đường bi,
        // nên bài dạy đúng kỹ thuật đó chứ không phải may mắn.
        LessonStep step = Step(file, index);
        if (step.goal.topSpin == 0 && step.goal.sideSpin == 0) return;
        int total = 0, ok = 0;
        for (double speed = 0.8; speed <= 6.6 + 1e-9; speed += 0.2)
        {
            Shot shot = step.solution;
            shot.speed = speed;
            shot.topSpin = 0;
            shot.sideSpin = 0;
            total++;
            if (LessonJudge.Outcome(step.goal, step.cueBall, ShotSimulator.Run(step.layout, shot, false)) == LessonVerdict.Success) ok++;
        }
        Assert.True(ok <= 0.1 * total, $"{file} bước {index + 1}: đánh giữa bi vẫn đạt {ok}/{total}");
    }

    [Fact]
    public void Cham_huong_va_diem_cham()
    {
        LessonStep step = Step("bai-hoc-1.json", 0);
        ShotResult result = ShotSimulator.Run(step.layout, step.solution, false);

        Shot turned = step.solution;
        turned.angle = Angles.Normalize(turned.angle + 5 * Math.PI / 180);
        Assert.Equal(LessonVerdict.AimChanged, LessonJudge.Judge(step, turned, result));

        Shot center = step.solution;
        center.topSpin = 0;
        Assert.Equal(LessonVerdict.NeedTopSpin, LessonJudge.Judge(step, center, result));

        Shot low = step.solution;
        low.topSpin = -0.3;
        Assert.Equal(LessonVerdict.NeedTopSpin, LessonJudge.Judge(step, low, result));
    }

    [Fact]
    public void Cham_so_bang_bai_luc()
    {
        LessonStep medium = Step("bai-hoc-2.json", 1);
        Shot soft = medium.solution;
        soft.speed = 1.0;
        Assert.Equal(LessonVerdict.TooSoft, LessonJudge.Judge(medium, soft, ShotSimulator.Run(medium.layout, soft, false)));
        Shot hard = medium.solution;
        hard.speed = 5.0;
        Assert.Equal(LessonVerdict.TooHard, LessonJudge.Judge(medium, hard, ShotSimulator.Run(medium.layout, hard, false)));
    }

    [Fact]
    public void Goc_lech_tinh_qua_moc_0()
    {
        Assert.Equal(0.02, LessonJudge.AngleGap(0.01, 2 * Math.PI - 0.01), 9);
        Assert.Equal(Math.PI, LessonJudge.AngleGap(0, Math.PI), 9);
    }
}
