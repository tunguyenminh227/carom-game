using System.Collections.Generic;
using Carom.Core;
using Carom.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Phần vẽ trên bàn của bài bộ số (task 72): số ở các nút, đường ngắm kéo tới hàng nút, đường bi mẫu, điểm chạm
/// băng 1, 2, 3... Mọi thứ lấy từ JSON của bài và từ cú mẫu do Core tính, không có gì riêng cho một bộ.
/// <see cref="NumberLessonView"/> đặt các trường công khai rồi gọi <see cref="Draw"/> mỗi khung hình.
///
/// Đường vẽ là một lưới nằm sát mặt vải trong cảnh nên bi và cơ che đúng; số là chữ của Canvas, đặt theo hình
/// chiếu của nút nên đúng ở mọi góc camera.
/// </summary>
public class NumberLessonTable : MonoBehaviour
{
    public enum Path
    {
        None,
        /// <summary>Tới chỗ chạm băng cần tính, để người chơi làm theo.</summary>
        ToArrival,
        Full
    }

    [SerializeField] RectTransform labels;
    [Tooltip("Mẫu số ở nút: nền và chữ")]
    [SerializeField] Image numberTemplate;
    [Tooltip("Mẫu chấm tròn 1, 2, 3 ở chỗ chạm băng")]
    [SerializeField] Image dotTemplate;
    [SerializeField] Material lineMaterial;

    // Cách vẽ của khung hình này.
    public double Angle { get; set; }
    /// <summary>Kéo đường ngắm tới hàng nút ở hai đầu.</summary>
    public bool AimLines { get; set; }
    /// <summary>Vẽ cả vạch từ bi cái tới băng, khi cây cơ và vạch ngắm của game đang ẩn.</summary>
    public bool OwnAimLine { get; set; }
    public bool ReadAhead { get; set; }
    public bool ReadBehind { get; set; }
    /// <summary>Số điểm đầu đọc được không khớp thì tô đỏ (phần Xem mẫu).</summary>
    public bool MarkWrong { get; set; }
    public bool ArrivalMark { get; set; }
    public bool TraceBack { get; set; }
    public bool RingAim { get; set; }
    public Path SamplePath { get; set; }
    /// <summary>Cú vừa đánh, null là chưa có. Vẽ tới <see cref="ShotTime"/>.</summary>
    public ShotResult Shot { get; set; }
    public float ShotTime { get; set; }
    /// <summary>Số sáng lên theo số hạng, NaN là không. Cùng thứ tự với <see cref="LessonStep.terms"/>.</summary>
    public double[] Hot { get; set; }
    /// <summary>Số hạng đang nói tới, nhấp nháy.</summary>
    public int Now { get; set; } = -1;

    const float ClothHeight = (float)(TableSpec.BallCenterHeight - TableSpec.BallRadius);
    const float LineHeight = ClothHeight + 0.003f, RailHeight = ClothHeight + 0.047f;
    const float NoseX = (float)TableSpec.Length / 2f, NoseZ = (float)TableSpec.Width / 2f;
    // Số nằm ngoài hàng nút chừng này (m), để không che nút.
    const float LabelOutside = 0.115f;
    // Số thường gần số đang chạy theo cơ hơn mức này (m) thì ẩn, tránh chữ chồng nhau.
    const float LabelClearance = 0.17f;
    const float LineWidth = 0.011f, Dash = 0.035f, Gap = 0.03f, Dotted = 0.013f, DottedGap = 0.022f;

    static readonly Color White = new Color(1f, 1f, 1f, 0.95f), Ink = new Color32(0x1D, 0x10, 0x09, 0xFF);
    static readonly Color Good = new Color32(0x8F, 0xDC, 0x93, 0xFF), Bad = new Color32(0xD8, 0x39, 0x2C, 0xFF);
    static readonly Color QuietBack = new Color(0f, 0f, 0f, 0.4f);

    Lesson lesson;
    LessonStep step;
    ShotResult sample;
    List<ShotCollision> sampleCushions, shotCushions;
    ShotResult shotOfCushions;
    NumberScale aim, start, arrival;
    readonly Dictionary<NumberScale, Color> colors = new Dictionary<NumberScale, Color>();

    Camera view;
    Mesh mesh;
    readonly List<Vector3> vertices = new List<Vector3>();
    readonly List<Color> vertexColors = new List<Color>();
    readonly List<int> triangles = new List<int>();

    class Label { public Image back; public TextMeshProUGUI text; }
    readonly List<Label> numbers = new List<Label>(), dots = new List<Label>();
    int usedNumbers, usedDots;

    /// <summary>Kết quả cú mẫu của bước, do Core tính.</summary>
    public ShotResult Sample => sample;

    public void Begin(Lesson newLesson, LessonStep newStep)
    {
        lesson = newLesson;
        step = newStep;
        sample = ShotSimulator.Run(step.layout, step.solution);
        sampleCushions = LessonNumbers.Cushions(sample, step.cueBall);
        aim = LessonNumbers.Find(lesson, ScaleRead.Aim);
        start = LessonNumbers.Find(lesson, ScaleRead.Start);
        arrival = LessonNumbers.Find(lesson, ScaleRead.Arrival);
        colors.Clear();
        foreach (NumberScale scale in lesson.scales) colors[scale] = Parse(scale.color);
    }

    public static Color Parse(string color) => ColorUtility.TryParseHtmlString(color, out Color parsed) ? parsed : Color.white;

    /// <summary>Viết một số của bài: tối đa một chữ số lẻ, tiếng Việt dùng dấu phẩy.</summary>
    public static string Show(double value)
    {
        string text = value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        return UiText.IsVietnamese ? text.Replace('.', ',') : text;
    }

    /// <summary>Các lần chạm băng của cú đang hiện.</summary>
    public List<ShotCollision> ShotCushions()
    {
        if (Shot != shotOfCushions)
        {
            shotOfCushions = Shot;
            shotCushions = Shot != null ? LessonNumbers.Cushions(Shot, step.cueBall) : null;
        }
        return shotCushions;
    }

    void Awake()
    {
        mesh = new Mesh { name = "NumberLessonLines" };
        mesh.MarkDynamic();
        // Lưới nằm trong cảnh, không theo Canvas của prefab.
        var lines = new GameObject("NumberLessonLines", typeof(MeshFilter), typeof(MeshRenderer));
        lines.GetComponent<MeshFilter>().sharedMesh = mesh;
        var lineRenderer = lines.GetComponent<MeshRenderer>();
        lineRenderer.sharedMaterial = lineMaterial;
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;
        numberTemplate.gameObject.SetActive(false);
        dotTemplate.gameObject.SetActive(false);
    }

    void OnDestroy() => Destroy(mesh);

    /// <summary>Vẽ lại mọi thứ. Gọi sau khi camera đã đặt xong trong khung hình.</summary>
    public void Draw(bool visible)
    {
        vertices.Clear();
        vertexColors.Clear();
        triangles.Clear();
        usedNumbers = usedDots = 0;
        if (view == null) view = Camera.main;
        if (visible && step != null && view != null)
        {
            DrawLines();
            DrawNumbers();
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(vertexColors);
        mesh.SetTriangles(triangles, 0);
        HideRest(numbers, usedNumbers);
        HideRest(dots, usedDots);
    }

    static void HideRest(List<Label> pool, int used)
    {
        for (int i = used; i < pool.Count; i++) pool[i].back.gameObject.SetActive(false);
    }

    Vec3 Cue => step.layout.Get(step.cueBall);
    Color ColorOf(NumberScale scale) => scale != null ? colors[scale] : Color.white;

    // ---------------------------------------------------------------- đường

    void DrawLines()
    {
        int arrivalIndex = step.goal.cushionIndex - 1;
        bool hasArrival = arrivalIndex >= 0 && arrivalIndex < sampleCushions.Count;
        PathPoint[] samplePath = sample.GetPath(step.cueBall);

        if (SamplePath != Path.None)
        {
            double until = SamplePath == Path.ToArrival && hasArrival ? sampleCushions[arrivalIndex].time + 0.45 : double.MaxValue;
            Color color = ColorOf(aim);
            color.a = 0.85f;
            PathLine(samplePath, 0, until, color, Dash, Gap);
            if (Shot == null) Dots(sampleCushions, double.MaxValue);
        }
        if (TraceBack && hasArrival)
            PathLine(samplePath, sampleCushions[arrivalIndex].time, SecondBallTime(sample), ColorOf(arrival), 0f, 0f);

        if (AimLines)
        {
            RailNodes.Hit(Cue, Angle, out Vec3 ahead);
            RailNodes.Hit(Cue, Angle + System.Math.PI, out Vec3 behind);
            Vector2 cue = Flat(Cue), cushion = CushionContact(cue, (float)Angle);
            if (OwnAimLine) Line(cue, cushion, White, 0f, 0f);
            Line(cushion, Flat(ahead), ColorOf(aim), Dotted, DottedGap);
            Line(Flat(behind), cue, ColorOf(start), Dotted, DottedGap);
            if (RingAim) Ring(Flat(ahead), 0.042f, 0.013f, RailHeight, ColorOf(aim));
        }

        if (ArrivalMark && hasArrival)
        {
            Vector2 contact = Flat(sampleCushions[arrivalIndex].position);
            LessonTerm term = LessonNumbers.TermOf(step, arrival);
            if (term != null && arrival.Locate(term.value + term.shift, out RailPoint at)) Line(Flat(RailNodes.Position(at)), contact, ColorOf(arrival), Dotted, DottedGap);
            Ring(contact, 0.036f, 0.013f, LineHeight, ColorOf(arrival));
        }

        if (Shot != null)
        {
            PathLine(Shot.GetPath(step.cueBall), 0, System.Math.Min(ShotTime, LessonEnd(Shot)), White, 0f, 0f);
            Dots(ShotCushions(), ShotTime);
        }
    }

    /// <summary>Đường của cú đánh vẽ tới đâu: chạm bi thứ hai, hoặc quá băng cần chạm một đoạn. Phần sau không liên quan bài học.</summary>
    double LessonEnd(ShotResult result)
    {
        if (result.scored) return SecondBallTime(result);
        int arrivalIndex = step.goal.cushionIndex - 1;
        List<ShotCollision> cushions = ShotCushions();
        return arrivalIndex >= 0 && arrivalIndex < cushions.Count ? cushions[arrivalIndex].time + 0.6 : double.MaxValue;
    }

    double SecondBallTime(ShotResult result)
    {
        BallId? first = null;
        foreach (ShotCollision hit in result.collisions)
        {
            if (hit.kind != CollisionKind.Ball || (hit.ball != step.cueBall && hit.otherBall != step.cueBall)) continue;
            BallId other = hit.ball == step.cueBall ? hit.otherBall : hit.ball;
            if (first == null) first = other;
            else if (first != other) return hit.time;
        }
        return double.MaxValue;
    }

    /// <summary>Tâm bi cái đi thẳng thì chạm băng ở đâu, bỏ qua các bi khác.</summary>
    static Vector2 CushionContact(Vector2 from, float angle)
    {
        var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        float x = Mathf.Abs(direction.x) < 1e-6f ? float.MaxValue : ((float)TableSpec.MaxBallX * Mathf.Sign(direction.x) - from.x) / direction.x;
        float z = Mathf.Abs(direction.y) < 1e-6f ? float.MaxValue : ((float)TableSpec.MaxBallZ * Mathf.Sign(direction.y) - from.y) / direction.y;
        return from + direction * Mathf.Min(x, z);
    }

    static Vector2 Flat(Vec3 p) => new Vector2((float)p.x, (float)p.z);

    void PathLine(PathPoint[] path, double from, double until, Color color, float dash, float gap)
    {
        float walked = 0f;
        for (int i = 0; i + 1 < path.Length && path[i].time < until; i++)
        {
            PathPoint a = path[i], b = path[i + 1];
            if (b.time <= from) continue;
            Vector2 p = Flat(a.position), q = Flat(b.position);
            float span = (float)(b.time - a.time);
            if (span <= 0f) continue;
            Vector2 begin = a.time < from ? Vector2.Lerp(p, q, (float)(from - a.time) / span) : p;
            Vector2 end = b.time > until ? Vector2.Lerp(p, q, (float)(until - a.time) / span) : q;
            Segment(begin, end, LineHeight, color, dash, gap, ref walked);
        }
    }

    /// <summary>Đoạn thẳng, phần nằm ngoài mép băng thì vẽ cao lên trên thành gỗ.</summary>
    void Line(Vector2 a, Vector2 b, Color color, float dash, float gap)
    {
        float walked = 0f;
        // Mỗi đường chỉ cắt mép băng một lần: một đầu trên vải, đầu kia trên hàng nút.
        bool outA = Outside(a), outB = Outside(b);
        if (outA == outB)
        {
            Segment(a, b, outA ? RailHeight : LineHeight, color, dash, gap, ref walked);
            return;
        }
        float low = 0f, high = 1f;
        for (int i = 0; i < 20; i++)
        {
            float middle = (low + high) / 2f;
            if (Outside(Vector2.Lerp(a, b, middle)) == outA) low = middle; else high = middle;
        }
        Vector2 edge = Vector2.Lerp(a, b, low);
        Segment(a, edge, outA ? RailHeight : LineHeight, color, dash, gap, ref walked);
        Segment(edge, b, outB ? RailHeight : LineHeight, color, dash, gap, ref walked);
    }

    static bool Outside(Vector2 p) => Mathf.Abs(p.x) > NoseX || Mathf.Abs(p.y) > NoseZ;

    /// <param name="walked">Đã đi bao xa trên cả đường, để nét đứt liền mạch qua các đoạn.</param>
    void Segment(Vector2 a, Vector2 b, float height, Color color, float dash, float gap, ref float walked)
    {
        float length = Vector2.Distance(a, b);
        if (length < 1e-5f) return;
        if (dash <= 0f)
        {
            Quad(a, b, height, color);
            return;
        }
        float period = dash + gap, at = 0f;
        while (at < length - 1e-5f)
        {
            float phase = Mathf.Repeat(walked + at, period);
            bool drawn = phase < dash;
            float next = Mathf.Min(length, at + Mathf.Max(1e-4f, (drawn ? dash : period) - phase));
            if (drawn) Quad(Vector2.Lerp(a, b, at / length), Vector2.Lerp(a, b, next / length), height, color);
            at = next;
        }
        walked += length;
    }

    void Quad(Vector2 a, Vector2 b, float height, Color color)
    {
        Vector2 side = (b - a).normalized * (LineWidth / 2f);
        side = new Vector2(-side.y, side.x);
        Four(a - side, a + side, b + side, b - side, height, color);
    }

    void Four(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float height, Color color)
    {
        int first = vertices.Count;
        Color linear = color.linear; // lưới không tự đổi màu như chữ và ảnh của Canvas
        foreach (Vector2 p in stackalloc Vector2[] { a, b, c, d })
        {
            vertices.Add(new Vector3(p.x, height, p.y));
            vertexColors.Add(linear);
        }
        triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
        triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 3);
    }

    void Ring(Vector2 center, float radius, float width, float height, Color color)
    {
        const int Sides = 32;
        for (int i = 0; i < Sides; i++)
        {
            Vector2 a = Turn(i), b = Turn(i + 1);
            Four(center + a * (radius - width / 2f), center + a * (radius + width / 2f), center + b * (radius + width / 2f), center + b * (radius - width / 2f), height, color);
        }
        Vector2 Turn(int i) => new Vector2(Mathf.Cos(i * 2f * Mathf.PI / Sides), Mathf.Sin(i * 2f * Mathf.PI / Sides));
    }

    // ---------------------------------------------------------------- số

    void DrawNumbers()
    {
        double ahead = ReadAhead ? LessonNumbers.Ahead(aim, Cue, Angle) : double.NaN;
        double behind = ReadBehind ? LessonNumbers.Behind(start, Cue, Angle) : double.NaN;
        RailPoint aheadAt = RailNodes.Hit(Cue, Angle, out Vec3 aheadPoint), behindAt = RailNodes.Hit(Cue, Angle + System.Math.PI, out Vec3 behindPoint);

        foreach (NumberScale scale in lesson.scales)
        {
            double hot = double.NaN;
            bool now = false;
            for (int i = 0; Hot != null && i < step.terms.Length; i++)
                if (step.terms[i].scale == scale.id) { hot = Hot[i]; now = i == Now; }

            // Số đang nói tới mà nằm giữa hai nút, ví dụ 25.
            bool live = (scale == aim && !double.IsNaN(ahead)) || (scale == start && !double.IsNaN(behind));
            RailPoint between = default;
            bool isBetween = !double.IsNaN(hot) && !live && !HasMark(scale, hot) && scale.Locate(hot, out between);

            foreach (RailNumber mark in scale.marks)
            {
                var at = new RailPoint(mark.rail, mark.node);
                bool isHot = System.Math.Abs(mark.number - hot) < 1e-6;
                Vec3 point = RailNodes.Position(at);
                if (scale == aim && !double.IsNaN(ahead) && (point - aheadPoint).Length() < LabelClearance) continue;
                if (scale == start && !double.IsNaN(behind) && (point - behindPoint).Length() < LabelClearance) continue;
                if (isBetween && (point - RailNodes.Position(between)).Length() < LabelClearance) continue;
                if (isHot) Number(mark.number, at, colors[scale], Ink, 42f, now);
                else Number(mark.number, at, QuietBack, colors[scale], 36f, false);
            }
            if (isBetween) Number(hot, between, colors[scale], Ink, 42f, now);
        }

        if (!double.IsNaN(ahead)) Number(aim.Round(ahead), aheadAt, Matches(aim, ahead) ? Good : ColorOf(aim), Ink, 42f, false);
        if (!double.IsNaN(behind))
        {
            bool match = Matches(start, behind);
            Number(start.Round(behind), behindAt, match ? Good : MarkWrong ? Bad : ColorOf(start), !match && MarkWrong ? Color.white : Ink, 42f, false);
        }
    }

    /// <summary>Số đang đọc có trùng số hạng đang hiện không.</summary>
    bool Matches(NumberScale scale, double number)
    {
        for (int i = 0; i < step.terms.Length; i++)
            if (step.terms[i].scale == scale.id)
            {
                double wanted = Hot != null && !double.IsNaN(Hot[i]) ? Hot[i] : step.terms[i].value + step.terms[i].shift;
                return System.Math.Abs(number - wanted) < scale.Unit() / 2;
            }
        return false;
    }

    static bool HasMark(NumberScale scale, double number)
    {
        foreach (RailNumber mark in scale.marks) if (System.Math.Abs(mark.number - number) < 1e-6) return true;
        return false;
    }

    void Number(double value, RailPoint at, Color back, Color ink, float size, bool beat)
    {
        Vec3 p = RailNodes.Position(at);
        var world = new Vector3((float)p.x, RailHeight, (float)p.z);
        if (RailNodes.IsLong(at.rail)) world.z += Mathf.Sign(world.z) * LabelOutside;
        else world.x += Mathf.Sign(world.x) * LabelOutside;

        Label label = Take(numbers, ref usedNumbers, numberTemplate);
        string text = Show(value);
        if (label.text.text != text) label.text.text = text;
        label.text.fontSize = size;
        label.text.color = ink;
        label.back.color = back;
        label.back.rectTransform.sizeDelta = new Vector2(label.text.preferredWidth + 24f, size + 12f);
        // Đang nói tới thì nhịp nhẹ, dùng thời gian thật như LessonPointer.
        float scale = beat ? 1.06f + 0.07f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI) : 1f;
        Place(label, world, scale);
    }

    void Dots(List<ShotCollision> cushions, double until)
    {
        // Ít nhất ba băng, bài tính băng xa hơn thì hiện tới băng đó.
        int count = Mathf.Min(cushions.Count, Mathf.Max(3, step.goal.cushionIndex));
        for (int i = 0; i < count && cushions[i].time <= until; i++)
        {
            Label dot = Take(dots, ref usedDots, dotTemplate);
            string text = (i + 1).ToString();
            if (dot.text.text != text) dot.text.text = text;
            Vector2 p = Flat(cushions[i].position);
            Place(dot, new Vector3(p.x, LineHeight, p.y), 1f);
        }
    }

    Label Take(List<Label> pool, ref int used, Image template)
    {
        if (used == pool.Count)
        {
            Image made = Instantiate(template, labels);
            pool.Add(new Label { back = made, text = made.GetComponentInChildren<TextMeshProUGUI>(true) });
        }
        return pool[used++];
    }

    void Place(Label label, Vector3 world, float scale)
    {
        Vector3 screen = view.WorldToScreenPoint(world);
        bool inFront = screen.z > 0f;
        if (label.back.gameObject.activeSelf != inFront) label.back.gameObject.SetActive(inFront);
        if (!inFront) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(labels, screen, null, out Vector2 local);
        label.back.rectTransform.localPosition = local;
        label.back.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }
}
