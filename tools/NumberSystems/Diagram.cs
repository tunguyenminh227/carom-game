using System;
using System.IO;
using System.Linq;
using System.Text;
using Carom.Core;
using Carom.Shared;

/// <summary>Vẽ sơ đồ SVG của một bộ: số ở từng nút và một cú mẫu do Core tính.</summary>
public static class Diagram
{
    private const double Zoom = 220, Middle = 400;
    private static string X(double x) => FormattableString.Invariant($"{Middle + x * Zoom:0.#}");
    private static string Y(double z) => FormattableString.Invariant($"{230 - z * Zoom:0.#}");

    public static void Save(NumberSystem system, double start, double arrive, string path)
    {
        double aim = system.gameAim(start, arrive);
        var svg = new StringBuilder("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 800 500\" font-family=\"sans-serif\" font-size=\"13\" text-anchor=\"middle\">\n");
        void Box(double grow, string color) => svg.AppendLine(FormattableString.Invariant(
            $"<rect x=\"{X(-TableSpec.Length / 2 - grow)}\" y=\"{Y(TableSpec.Width / 2 + grow)}\" width=\"{(TableSpec.Length + 2 * grow) * Zoom:0.#}\" height=\"{(TableSpec.Width + 2 * grow) * Zoom:0.#}\" fill=\"{color}\"/>"));
        svg.AppendLine("<rect width=\"800\" height=\"500\" fill=\"#fff\"/>");
        Box(0.12, "#6b4a2f");
        Box(0, "#2f6f8f");
        foreach (CushionId rail in Enum.GetValues<CushionId>())
            for (int node = 1; node < (RailNodes.IsLong(rail) ? RailNodes.LongNodes : RailNodes.ShortNodes); node++)
            {
                Vec3 at = RailNodes.Position(new RailPoint(rail, node));
                svg.AppendLine($"<circle cx=\"{X(at.x)}\" cy=\"{Y(at.z)}\" r=\"2.5\" fill=\"#fff\"/>");
            }

        // Ba hàng số: điểm đầu, điểm đánh ở ngoài thành gỗ, điểm trúng ở phía trong bàn.
        void Numbers(NumberScale scale, string color, double off)
        {
            foreach (CushionId rail in scale.marks.Select(m => m.rail).Distinct())
            {
                double step = 1;
                int last = RailNodes.IsLong(rail) ? RailNodes.LongNodes : RailNodes.ShortNodes;
                for (double node = 0; node <= last; node += step)
                {
                    double min = scale.marks.Where(m => m.rail == rail).Min(m => m.node), max = scale.marks.Where(m => m.rail == rail).Max(m => m.node);
                    if (node < min || node > max) continue;
                    Vec3 at = NumberRunner.Point(new RailPoint(rail, node), AimLine.CushionEdge);
                    double x = at.x + (rail == CushionId.Left ? -off : rail == CushionId.Right ? off : 0);
                    double z = at.z + (rail == CushionId.Top ? off : rail == CushionId.Bottom ? -off : 0);
                    svg.AppendLine(FormattableString.Invariant($"<text x=\"{X(x)}\" y=\"{Y(z - 0.02)}\" fill=\"{color}\">{scale.Read(new RailPoint(rail, node)):0.##}</text>"));
                }
            }
        }
        Numbers(system.start, "#c2570c", 0.17);
        Numbers(system.aim, "#15803d", 0.17);
        Numbers(system.arrival, "#ffe14d", -0.06);

        Vec3 from = NumberRunner.Point(system.StartAt(start), AimLine.Diamond), to = NumberRunner.Point(system.AimAt(aim), AimLine.Diamond);
        CueRun run = NumberRunner.Shoot(system, start, aim, system.stroke);
        Vec3 cue = NumberRunner.Place(from, to, 0.15);
        svg.AppendLine($"<line x1=\"{X(from.x)}\" y1=\"{Y(from.z)}\" x2=\"{X(to.x)}\" y2=\"{Y(to.z)}\" stroke=\"#fff\" stroke-dasharray=\"4 4\"/>");
        svg.AppendLine("<polyline fill=\"none\" stroke=\"#fff\" stroke-width=\"2\" points=\"" + string.Join(" ",
            new[] { cue }.Concat(run.cushions.Take(Math.Max(4, system.arriveCushion)).Select(c => c.position)).Select(p => X(p.x) + "," + Y(p.z))) + "\"/>");
        svg.AppendLine($"<circle cx=\"{X(cue.x)}\" cy=\"{Y(cue.z)}\" r=\"{FormattableString.Invariant($"{TableSpec.BallRadius * Zoom:0.#}")}\" fill=\"#fff\"/>");
        svg.AppendLine(FormattableString.Invariant(
            $"<text x=\"400\" y=\"468\" font-size=\"16\">Điểm đầu {start} (cam), ngắm {aim:0.##} (xanh lá), băng {system.arriveCushion} ở {NumberRunner.Arrival(system, run):0.#} (vàng)</text>"));
        svg.AppendLine("</svg>");
        File.WriteAllText(path, svg.ToString());
    }
}
