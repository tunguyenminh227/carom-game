using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Carom.Core;
using Carom.Shared;
using Carom.Tools;
using Xunit;

public class ShotToleranceTests
{
    private static readonly BallLayout Opening = new BallLayout(new Vec3(-0.71, 0, -0.1825), new Vec3(-0.71, 0, 0), new Vec3(0.71, 0, 0));

    private static Shot OpeningSolution()
    {
        var options = new SolverOptions { angleSteps = 360, speeds = new[] { 3.5 } };
        return ShotSolver.Solve(Opening, BallId.White, options).Best.shot;
    }

    [Fact]
    public void Do_sai_so_cho_phep_va_do_kho()
    {
        Shot shot = OpeningSolution();
        ToleranceReport report = ShotTolerance.Measure(Opening, shot);

        Assert.Equal(shot, report.shot);
        Assert.InRange(report.angleTolerance, 0, 3 * Math.PI / 180 + 1e-12);
        Assert.InRange(report.speedTolerance, 0, 0.3 + 1e-12);
        Assert.InRange(report.spinTolerance, 0, 0.2 + 1e-12);
        Assert.InRange(report.successRate, 0, 1);
        Assert.Equal(ShotTolerance.DifficultyFrom(report.successRate), report.difficulty);

        // Cú lệch đúng bằng sai số cho phép vẫn phải ghi điểm.
        Shot edge = shot;
        edge.angle = Angles.Normalize(shot.angle + report.angleTolerance);
        Assert.True(ShotSimulator.Run(Opening, edge, false).scored);
    }

    [Fact]
    public void Cung_dau_vao_cho_cung_do_kho()
    {
        Shot shot = OpeningSolution();
        ToleranceReport a = ShotTolerance.Measure(Opening, shot);
        ToleranceReport b = ShotTolerance.Measure(Opening, shot);

        Assert.Equal(a.successRate, b.successRate);
        Assert.Equal(a.angleTolerance, b.angleTolerance);
        Assert.Equal(a.speedTolerance, b.speedTolerance);
        Assert.Equal(a.spinTolerance, b.spinTolerance);
    }

    [Fact]
    public void Cu_khong_ghi_diem_thi_bao_loi()
    {
        Assert.Throws<ArgumentException>(() => ShotTolerance.Measure(Opening, new Shot { angle = Math.PI, speed = 0.2 }));
    }

    [Theory]
    [InlineData(1.0, 1.0)]
    [InlineData(0.0, 10.0)]
    [InlineData(0.5, 5.5)]
    [InlineData(-0.1, 10.0)]
    [InlineData(1.2, 1.0)]
    public void Doi_ty_le_ghi_diem_sang_do_kho(double rate, double difficulty)
    {
        Assert.Equal(difficulty, ShotTolerance.DifficultyFrom(rate));
    }

    [Fact]
    public void Xep_loi_giai_theo_ty_le_ghi_diem()
    {
        SolveResult solved = ShotSolver.Solve(Opening, BallId.White, new SolverOptions { angleSteps = 360, speeds = new[] { 3.5, 4.25 } });
        var shots = new List<Shot>();
        foreach (SolvedShot s in solved.solutions) shots.Add(s.shot);

        List<ToleranceReport> ranked = ShotTolerance.Rank(Opening, shots);

        Assert.Equal(shots.Count, ranked.Count);
        for (int i = 1; i < ranked.Count; i++) Assert.True(ranked[i - 1].successRate >= ranked[i].successRate);
    }
}

public class PuzzleToolTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "carom-puzzle-tests-" + Guid.NewGuid().ToString("N"));

    public PuzzleToolTests()
    {
        Directory.CreateDirectory(folder);
    }

    public void Dispose()
    {
        Directory.Delete(folder, true);
    }

    private string Write(Puzzle puzzle)
    {
        string file = Path.Combine(folder, puzzle.id + ".json");
        File.WriteAllText(file, JsonSerializer.Serialize(puzzle, PuzzleTool.Json));
        return file;
    }

    private static Puzzle Draft(string id)
    {
        return new Puzzle
        {
            id = id,
            nameVi = "Khai cuộc",
            nameEn = "Opening",
            hintVi = "Đánh mỏng bi vàng",
            layout = new BallLayout(new Vec3(-0.71, 0, -0.1825), new Vec3(-0.71, 0, 0), new Vec3(0.71, 0, 0)),
            cueBall = BallId.White,
            difficultyOverride = 4,
        };
    }

    private static int Run(StringWriter output, params string[] args) => PuzzleTool.Run(args, output);

    [Fact]
    public void Giai_va_ghi_lai_file()
    {
        string file = Write(Draft("the-test"));
        var output = new StringWriter();

        Assert.Equal(0, Run(output, file));

        Puzzle puzzle = PuzzleTool.Read(file);
        Assert.Equal(Puzzle.CurrentVersion, puzzle.version);
        Assert.Equal(TableSpec.PhysicsVersion, puzzle.physicsVersion);
        Assert.InRange(puzzle.difficulty, 1, 10);
        Assert.NotEmpty(puzzle.solutions);
        foreach (Shot shot in puzzle.solutions) Assert.True(ShotSimulator.Run(puzzle.layout, shot, false).scored);
        // Phần người soạn ghi được giữ nguyên.
        Assert.Equal("Khai cuộc", puzzle.nameVi);
        Assert.Equal("Đánh mỏng bi vàng", puzzle.hintVi);
        Assert.Equal(4, puzzle.difficultyOverride);
        Assert.Contains("Khai cuộc", File.ReadAllText(file));

        // File vừa ghi qua được --check.
        Assert.Equal(0, Run(new StringWriter(), "--check", file));
    }

    [Fact]
    public void Check_bao_loi_khi_loi_giai_khong_con_ghi_diem()
    {
        Puzzle puzzle = Draft("the-hong");
        puzzle.solutions = new[] { new Shot { angle = Math.PI, speed = 0.2 } };
        string file = Write(puzzle);
        var output = new StringWriter();

        Assert.Equal(1, Run(output, "--check", file));
        Assert.Contains("không còn ghi điểm", output.ToString());
    }

    [Fact]
    public void The_bi_sai_thi_khong_ghi_file()
    {
        Puzzle puzzle = Draft("the-sai");
        puzzle.layout.red = puzzle.layout.yellow; // hai bi chồng nhau
        string file = Write(puzzle);
        string before = File.ReadAllText(file);
        var output = new StringWriter();

        Assert.Equal(1, Run(output, file));
        Assert.Equal(before, File.ReadAllText(file));
        Assert.Contains("Vị trí bi không hợp lệ", output.ToString());
    }

    [Fact]
    public void Id_phai_trung_ten_file()
    {
        Puzzle puzzle = Draft("the-a");
        string file = Path.Combine(folder, "the-b.json");
        File.WriteAllText(file, JsonSerializer.Serialize(puzzle, PuzzleTool.Json));

        Assert.Equal(1, Run(new StringWriter(), "--check", file));
    }

    [Fact]
    public void Sai_tham_so_tra_ve_2()
    {
        Assert.Equal(2, Run(new StringWriter()));
        Assert.Equal(2, Run(new StringWriter(), "--la"));
        Assert.Equal(2, Run(new StringWriter(), Path.Combine(folder, "khong-co.json")));
    }

    [Fact]
    public void Moi_the_bi_trong_repo_con_loi_giai()
    {
        // Chạy lại mỗi khi đổi vật lý. Chưa có thế bi nào thì đạt luôn.
        string dir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Puzzles"));
        if (!Directory.Exists(dir) || Directory.GetFiles(dir, "*.json").Length == 0) return;

        var output = new StringWriter();
        Assert.True(Run(output, "--check", dir) == 0, output.ToString());
    }
}
