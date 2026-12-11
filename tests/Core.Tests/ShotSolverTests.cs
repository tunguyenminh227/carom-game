using System;
using System.Collections.Generic;
using System.Diagnostics;
using Carom.Core;
using Carom.Shared;
using Xunit;
using Xunit.Abstractions;

public class ShotSolverTests
{
    private readonly ITestOutputHelper output;

    public ShotSolverTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    // 10 thế mẫu: tên, bi cái, vị trí trắng, vàng, đỏ (x, z).
    public static readonly (string name, BallId cue, double[] w, double[] y, double[] r)[] Samples =
    {
        ("khai-cuoc", BallId.White, new[] { -0.71, -0.1825 }, new[] { -0.71, 0.0 }, new[] { 0.71, 0.0 }),
        ("khai-cuoc-bi-vang", BallId.Yellow, new[] { -0.71, 0.0 }, new[] { -0.71, 0.1825 }, new[] { 0.71, 0.0 }),
        ("hai-bi-gan-nhau-giua-ban", BallId.White, new[] { -1.0, 0.4 }, new[] { 0.3, -0.1 }, new[] { 0.4, 0.05 }),
        ("hai-bi-trong-goc", BallId.White, new[] { 0.0, 0.0 }, new[] { 1.2, 0.5 }, new[] { 1.3, 0.6 }),
        ("bi-cai-sat-bang-ngan", BallId.White, new[] { -1.38, 0.0 }, new[] { 0.5, 0.3 }, new[] { 0.9, -0.4 }),
        ("ba-bi-doc-bang-dai", BallId.White, new[] { -0.8, -0.65 }, new[] { 0.0, -0.66 }, new[] { 0.8, -0.64 }),
        ("hai-bi-o-hai-dau-ban", BallId.White, new[] { 0.0, 0.3 }, new[] { -1.2, -0.5 }, new[] { 1.2, 0.5 }),
        ("bi-do-sat-bang-ngan", BallId.White, new[] { 0.5, 0.0 }, new[] { -0.3, 0.2 }, new[] { 1.38, -0.3 }),
        ("bi-cai-sat-bi-vang", BallId.White, new[] { 0.2, 0.1 }, new[] { 0.27, 0.1 }, new[] { -1.1, -0.5 }),
        ("bi-vang-trong-goc", BallId.Yellow, new[] { -0.2, 0.4 }, new[] { -1.3, -0.6 }, new[] { 0.6, 0.55 }),
    };

    public static IEnumerable<object[]> SampleIndexes()
    {
        for (int i = 0; i < Samples.Length; i++) yield return new object[] { i };
    }

    private static BallLayout Layout(int index)
    {
        var s = Samples[index];
        return new BallLayout(new Vec3(s.w[0], 0, s.w[1]), new Vec3(s.y[0], 0, s.y[1]), new Vec3(s.r[0], 0, s.r[1]));
    }

    [Fact]
    public void Co_du_10_the_mau_hop_le_va_khac_nhau()
    {
        Assert.Equal(10, Samples.Length);
        var names = new HashSet<string>();
        for (int i = 0; i < Samples.Length; i++)
        {
            Assert.True(Layout(i).IsValid(), Samples[i].name);
            Assert.True(names.Add(Samples[i].name));
        }
    }

    [Theory]
    [MemberData(nameof(SampleIndexes))]
    public void Giai_duoc_the_mau(int index)
    {
        BallLayout layout = Layout(index);
        BallId cue = Samples[index].cue;

        var watch = Stopwatch.StartNew();
        SolveResult result = ShotSolver.Solve(layout, cue);
        watch.Stop();

        Assert.True(result.Found, Samples[index].name);
        for (int i = 0; i < result.solutions.Count; i++)
        {
            SolvedShot solved = result.solutions[i];
            Assert.True(solved.shot.IsValid());
            Assert.Equal(cue, solved.shot.cueBall);
            Assert.InRange(solved.robustness, 0, 1);
            // Chạy lại độc lập, có ghi đường đi như App, vẫn phải ghi điểm.
            Assert.True(ShotSimulator.Run(layout, solved.shot).scored);
            if (i > 0) Assert.True(result.solutions[i - 1].robustness >= solved.robustness);
        }

        SolvedShot best = result.Best;
        output.WriteLine(
            $"{Samples[index].name}: {watch.ElapsedMilliseconds} ms, {result.simulations} lần mô phỏng, " +
            $"{result.scoredInGrid} cú ghi điểm trong lưới; tốt nhất góc {best.shot.angle * 180 / Math.PI:F2}°, " +
            $"lực {best.shot.speed} m/s, xoáy ({best.shot.sideSpin}, {best.shot.topSpin}), " +
            $"dễ trúng {best.robustness:P0}, khoảng góc {best.angleWindow * 180 / Math.PI:F2}°");
    }

    [Fact]
    public void Cung_dau_vao_cho_cung_loi_giai()
    {
        var options = new SolverOptions { angleSteps = 360, speeds = new[] { 3.5 } };
        SolveResult first = ShotSolver.Solve(Layout(0), BallId.White, options);
        SolveResult second = ShotSolver.Solve(Layout(0), BallId.White, options);

        Assert.True(first.Found);
        Assert.Equal(first.simulations, second.simulations);
        Assert.Equal(first.solutions.Count, second.solutions.Count);
        for (int i = 0; i < first.solutions.Count; i++)
        {
            Assert.Equal(first.solutions[i].shot, second.solutions[i].shot);
            Assert.Equal(first.solutions[i].robustness, second.solutions[i].robustness);
        }
    }

    [Fact]
    public void Khong_co_cu_ghi_diem_thi_tra_ve_rong()
    {
        // Bốn hướng thẳng góc, đánh rất nhẹ: không cú nào đủ 3 băng.
        var options = new SolverOptions { angleSteps = 4, speeds = new[] { 0.3 }, spins = new[] { (0.0, 0.0) } };
        SolveResult result = ShotSolver.Solve(Layout(0), BallId.White, options);

        Assert.False(result.Found);
        Assert.Null(result.Best);
        Assert.Equal(0, result.scoredInGrid);
        Assert.Equal(4, result.simulations);
    }

    [Fact]
    public void Bi_do_khong_duoc_lam_bi_cai()
    {
        Assert.Throws<ArgumentException>(() => ShotSolver.Solve(Layout(0), BallId.Red));
    }
}
