using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using Carom.Core;
using Carom.Shared;

namespace Carom.Tools
{
    /// <summary>
    /// Giải thế bi trong file JSON, đo độ khó rồi ghi lại vào file. Test gọi thẳng lớp này,
    /// Program.cs chỉ chuyển tham số dòng lệnh vào.
    /// </summary>
    public static class PuzzleTool
    {
        public const string Usage =
            "Cách dùng:\n" +
            "  dotnet run --project tools/PuzzleSolver -- <file.json | thư mục>...\n" +
            "      Giải, đo độ khó, ghi solutions, difficulty, physicsVersion vào file.\n" +
            "  dotnet run --project tools/PuzzleSolver -- --check <file.json | thư mục>...\n" +
            "      Chỉ kiểm tra lời giải đã lưu còn ghi điểm, không ghi file.\n" +
            "Trả về 0 khi mọi file đạt, 1 khi có file lỗi, 2 khi sai tham số.";

        public static readonly JsonSerializerOptions Json = new JsonSerializerOptions
        {
            IncludeFields = true,
            WriteIndented = true,
            // Giữ nguyên chữ tiếng Việt trong file cho dễ đọc khi xem diff.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        private const double Degree = Math.PI / 180;

        public static int Run(string[] args, TextWriter output)
        {
            bool check = false;
            var paths = new List<string>();
            foreach (string arg in args)
            {
                if (arg == "--check") check = true;
                else if (arg.StartsWith("-")) { output.WriteLine($"Tham số lạ: {arg}\n{Usage}"); return 2; }
                else paths.Add(arg);
            }

            var files = new List<string>();
            foreach (string path in paths)
            {
                if (Directory.Exists(path))
                {
                    string[] found = Directory.GetFiles(path, "*.json");
                    Array.Sort(found, StringComparer.Ordinal);
                    files.AddRange(found);
                }
                else if (File.Exists(path)) files.Add(path);
                else { output.WriteLine($"Không thấy: {path}"); return 2; }
            }

            if (paths.Count == 0) { output.WriteLine(Usage); return 2; }

            int failed = 0;
            foreach (string file in files)
            {
                bool ok;
                try
                {
                    ok = check ? Check(file, output) : Solve(file, output);
                }
                catch (Exception e) when (e is JsonException || e is IOException || e is ArgumentException)
                {
                    output.WriteLine($"{Path.GetFileName(file)}: LỖI {e.Message}");
                    ok = false;
                }

                if (!ok) failed++;
            }

            output.WriteLine($"{files.Count - failed}/{files.Count} file đạt.");
            return failed == 0 ? 0 : 1;
        }

        public static Puzzle Read(string file)
        {
            Puzzle puzzle = JsonSerializer.Deserialize<Puzzle>(File.ReadAllText(file), Json);
            if (puzzle == null) throw new JsonException("File rỗng.");
            return puzzle;
        }

        /// <summary>Lỗi đầu tiên của phần người soạn ghi, hoặc null nếu hợp lệ.</summary>
        public static string Validate(Puzzle puzzle, string file)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            if (puzzle.id != name) return $"id \"{puzzle.id}\" phải trùng tên file \"{name}\".";
            if (puzzle.version < 0 || puzzle.version > Puzzle.CurrentVersion) return $"version {puzzle.version} không đọc được.";
            if (puzzle.cueBall != BallId.White && puzzle.cueBall != BallId.Yellow) return "cueBall phải là trắng (0) hoặc vàng (1).";
            if (!puzzle.layout.IsValid()) return "Vị trí bi không hợp lệ: bi ngoài bàn hoặc hai bi quá sát nhau.";
            return null;
        }

        private static bool Solve(string file, TextWriter output)
        {
            string name = Path.GetFileName(file);
            Puzzle puzzle = Read(file);
            string error = Validate(puzzle, file);
            if (error != null) { output.WriteLine($"{name}: LỖI {error}"); return false; }

            var watch = Stopwatch.StartNew();

            // Giữ lời giải người soạn đã ghi nếu vẫn ghi điểm, cộng thêm lời giải của bộ giải.
            var shots = new List<Shot>();
            foreach (Shot shot in puzzle.solutions)
            {
                if (shot.cueBall == puzzle.cueBall && shot.IsValid() && ShotSimulator.Run(puzzle.layout, shot, false).scored) shots.Add(shot);
                else output.WriteLine($"{name}: bỏ lời giải cũ không còn ghi điểm (góc {shot.angle / Degree:F2}°, lực {shot.speed}).");
            }

            SolveResult solved = ShotSolver.Solve(puzzle.layout, puzzle.cueBall);
            foreach (SolvedShot s in solved.solutions)
            {
                if (!shots.Contains(s.shot)) shots.Add(s.shot);
            }

            if (shots.Count == 0)
            {
                output.WriteLine($"{name}: KHÔNG CÓ LỜI GIẢI sau {solved.simulations} lần mô phỏng. Chưa ghi file; hãy chỉnh lại thế bi.");
                return false;
            }

            List<ToleranceReport> ranked = ShotTolerance.Rank(puzzle.layout, shots);
            puzzle.solutions = new Shot[ranked.Count];
            for (int i = 0; i < ranked.Count; i++) puzzle.solutions[i] = ranked[i].shot;
            puzzle.difficulty = ranked[0].difficulty;
            puzzle.physicsVersion = TableSpec.PhysicsVersion;
            if (puzzle.version == 0) puzzle.version = Puzzle.CurrentVersion;

            File.WriteAllText(file, JsonSerializer.Serialize(puzzle, Json) + "\n");

            output.WriteLine($"{name}: {ranked.Count} lời giải, độ khó {puzzle.difficulty:F1}" +
                (puzzle.difficultyOverride > 0 ? $" (người soạn ghi đè {puzzle.difficultyOverride:F1})" : "") +
                $", {watch.ElapsedMilliseconds} ms.");
            for (int i = 0; i < ranked.Count; i++) output.WriteLine($"  {i + 1}. {Describe(ranked[i])}");
            if (ranked[0].successRate < 0.2)
                output.WriteLine($"{name}: cú dễ nhất chỉ ghi điểm {ranked[0].successRate:P0} khi đánh lệch. Thế này rất khó, cân nhắc chỉnh lại.");
            return true;
        }

        private static bool Check(string file, TextWriter output)
        {
            string name = Path.GetFileName(file);
            Puzzle puzzle = Read(file);
            string error = Validate(puzzle, file);
            if (error != null) { output.WriteLine($"{name}: LỖI {error}"); return false; }
            if (puzzle.solutions.Length == 0) { output.WriteLine($"{name}: LỖI chưa có lời giải."); return false; }

            bool ok = true;
            for (int i = 0; i < puzzle.solutions.Length; i++)
            {
                Shot shot = puzzle.solutions[i];
                if (shot.cueBall != puzzle.cueBall || !shot.IsValid())
                {
                    output.WriteLine($"{name}: LỖI lời giải {i + 1} không hợp lệ.");
                    ok = false;
                }
                else if (!ShotSimulator.Run(puzzle.layout, shot, false).scored)
                {
                    output.WriteLine($"{name}: LỖI lời giải {i + 1} không còn ghi điểm.");
                    ok = false;
                }
            }

            if (puzzle.physicsVersion != TableSpec.PhysicsVersion)
                output.WriteLine($"{name}: physicsVersion {puzzle.physicsVersion} khác bản hiện tại {TableSpec.PhysicsVersion}; chạy lại không --check để cập nhật.");
            if (ok) output.WriteLine($"{name}: đạt, {puzzle.solutions.Length} lời giải.");
            return ok;
        }

        private static string Describe(ToleranceReport r)
        {
            return $"góc {r.shot.angle / Degree:F2}°, lực {r.shot.speed:0.##} m/s, xoáy ngang {r.shot.sideSpin:0.##} dọc {r.shot.topSpin:0.##}; " +
                $"cho phép lệch góc ±{r.angleTolerance / Degree:F2}°, lực ±{r.speedTolerance:P0}, điểm chạm ±{r.spinTolerance:0.00}; " +
                $"đánh lệch vẫn ăn {r.successRate:P0}, độ khó {r.difficulty:F1}";
        }
    }
}
