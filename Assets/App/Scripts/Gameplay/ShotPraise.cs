using Carom.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chữ khen nhỏ cạnh bi sau cú ăn điểm (task 60), theo prototype "Bộ chữ khen cú đánh" trên canvas UI
/// prototype task 48, trang Task 60. Bốn mức NICE! / GREAT! / PERFECT! / BRILLIANT!, mức càng cao
/// nảy càng mạnh, nhiều hạt sao hơn, vàng đậm hơn; mức 4 thêm tia sáng xoay sau chữ.
///
/// Chỉ đọc <see cref="ShotResult.scored"/> và danh sách va chạm do Core tính; không tự chấm điểm.
/// Core tính xong cả cú ngay lúc chạm cơ, nên chữ bật đúng lúc bi cái chạm bi thứ hai, đếm giờ theo
/// Time.deltaTime như <see cref="ShotPlayer"/> và <see cref="CollisionSoundPlayer"/>.
/// Chữ đứng ngay trên chỗ bi cái chạm bi thứ hai, bám theo điểm đó trên bàn khi camera di chuyển.
/// Chuỗi điểm PVP để sau. Toạ độ theo khung Canvas 2400 x 1080 (prototype 960 x 432 nhân 2,5).
/// Chạy theo thời gian thật nên không phụ thuộc Time.timeScale.
/// </summary>
public class ShotPraise : MonoBehaviour
{
    const int MaxSparks = 24;
    /// <summary>Tỉ lệ vòng sáng, tia, hạt và độ nổi so với bản to giữa màn của prototype.</summary>
    const float Fx = 0.34f;
    /// <summary>Chữ đặt cao hơn điểm chạm bi chừng này (đơn vị Canvas), để không che bi.</summary>
    const float AboveBall = 80f;

    [SerializeField] PuzzleSession session;
    [SerializeField] ShotPlayer shotPlayer;
    [SerializeField] CanvasGroup group;
    [Tooltip("Lớp chữ chính, vàng kim")]
    [SerializeField] TextMeshProUGUI face;
    [Tooltip("Lớp nổi khối đỏ rượu phía sau, lệch xuống")]
    [SerializeField] TextMeshProUGUI extrude;
    [Tooltip("Chỗ đặt vòng sáng, tia và hạt sao, nằm sau chữ")]
    [SerializeField] RectTransform fxLayer;

    [Header("Âm thanh")]
    [Tooltip("Theo công tắc Âm thanh và âm lượng bi ở Cài đặt")]
    [SerializeField] CollisionSoundPlayer collisionSound;
    [SerializeField] AudioSource audioSource;
    [Tooltip("Một tiếng cho mỗi mức NICE, GREAT, PERFECT, BRILLIANT (tools/sfx)")]
    [SerializeField] AudioClip[] clips = new AudioClip[4];

    struct Tier
    {
        public string word;
        public float fontSize, duration;
        public Color32 top, bottom;
        public int sparks;
        public bool rays;
    }

    static readonly Tier[] Tiers =
    {
        new Tier { word = "NICE!", fontSize = 64, duration = 1.0f, top = new Color32(255, 250, 240, 255), bottom = new Color32(168, 141, 99, 255), sparks = 8 },
        new Tier { word = "GREAT!", fontSize = 76, duration = 1.0f, top = new Color32(255, 247, 222, 255), bottom = new Color32(168, 114, 44, 255), sparks = 14 },
        new Tier { word = "PERFECT!", fontSize = 80, duration = 1.1f, top = new Color32(255, 251, 232, 255), bottom = new Color32(156, 95, 28, 255), sparks = 18 },
        new Tier { word = "BRILLIANT!", fontSize = 80, duration = 1.2f, top = new Color32(255, 251, 232, 255), bottom = new Color32(156, 95, 28, 255), sparks = 24, rays = true },
    };

    struct Spark
    {
        public RectTransform rect;
        public Image image;
        public Vector2 start, drift;
        public float delay, life, size, spin;
    }

    static readonly Color Tint = new Color32(240, 207, 134, 255);
    static readonly Color SparkColor = new Color32(255, 247, 222, 255);

    readonly Spark[] sparks = new Spark[MaxSparks];
    Image rays;
    Texture2D starTex, raysTex;
    Sprite starSprite, raysSprite;
    RectTransform textRect;
    Vector2 textHome;

    // Chờ tới lúc bi cái chạm bi thứ hai của cú đang phát.
    bool waiting;
    double clock, hitTime;
    int pendingTier;
    Vector3 pendingWorld;

    // Điểm trên bàn mà chữ bám theo; không có (thử từ Inspector) thì đứng giữa màn.
    bool hasAnchor;
    Vector3 anchorWorld;
    RectTransform rootRect;
    Tier tier;
    int tierIndex = -1;
    float t;
    bool playing;

    void Awake()
    {
        textRect = (RectTransform)face.transform.parent;
        textHome = textRect.anchoredPosition;
        rootRect = (RectTransform)transform;
        // Chữ nhỏ nên lớp nổi khối chỉ lệch xuống 4 (bản to giữa màn lệch 12).
        extrude.rectTransform.anchoredPosition = new Vector2(0f, -4f);

        // Viền sáng mảnh cho mặt chữ vàng; lớp nổi khối đỏ rượu dày hơn và có bóng mờ để đọc rõ
        // trên mặt vải. Đặt ở đây (tạo bản sao chất liệu) để không sửa chất liệu chung của font.
        face.outlineWidth = 0.08f;
        face.outlineColor = new Color32(255, 240, 200, 140);
        extrude.outlineWidth = 0.14f;
        extrude.outlineColor = new Color32(74, 18, 30, 255);
        Material m = extrude.fontMaterial;
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", new Color(0.08f, 0.015f, 0.03f, 0.85f));
        m.SetFloat("_UnderlayOffsetY", -0.8f);
        m.SetFloat("_UnderlaySoftness", 0.6f);
        m.SetFloat("_UnderlayDilate", 0.3f);

        BuildFx();
        Hide();
    }

    void OnEnable()
    {
        if (shotPlayer == null) return;
        shotPlayer.OnShotStarted += OnShotStarted;
        shotPlayer.OnShotEnded += OnShotEnded;
    }

    void OnDisable()
    {
        if (shotPlayer == null) return;
        shotPlayer.OnShotStarted -= OnShotStarted;
        shotPlayer.OnShotEnded -= OnShotEnded;
    }

    void OnDestroy()
    {
        Destroy(starSprite); Destroy(raysSprite);
        Destroy(starTex); Destroy(raysTex);
    }

    void OnShotStarted(ShotResult result)
    {
        waiting = false;
        if (!result.scored || session == null || session.Puzzle == null || session.IsLesson) return;
        // Xem lại chạy lúc đang ở bảng kết quả: không khen lại.
        if (session.CurrentPhase != PuzzleSession.Phase.Aiming || session.CurrentOutcome != PuzzleSession.Outcome.None) return;
        BallId cue = session.Puzzle.cueBall;
        hitTime = ScoringTime(result, cue, out Vec3 hitPos);
        if (hitTime < 0) return;
        // Lượt chưa được cộng (PuzzleSession cộng khi bi dừng), nên cú này là lượt AttemptsUsed + 1.
        pendingTier = TierFor(result, cue, session.AttemptsUsed + 1, session.HintUsed);
        pendingWorld = new Vector3((float)hitPos.x, (float)(hitPos.y + TableSpec.BallCenterHeight), (float)hitPos.z);
        clock = 0;
        waiting = true;
    }

    // Cú bị dừng giữa chừng (Chơi lại thế) thì bỏ chữ đang chờ.
    void OnShotEnded() => waiting = false;

    /// <summary>Lúc bi cái chạm bi thứ hai (giây từ lúc chạm cơ), -1 nếu không có.
    /// <paramref name="position"/> là tâm một trong hai bi lúc chạm (toạ độ Shared).</summary>
    public static double ScoringTime(ShotResult result, BallId cue, out Vec3 position)
    {
        position = default;
        bool hasFirst = false;
        BallId first = BallId.White;
        foreach (ShotCollision c in result.collisions)
        {
            if (c.kind != CollisionKind.Ball || (c.ball != cue && c.otherBall != cue)) continue;
            BallId other = c.ball == cue ? c.otherBall : c.ball;
            if (!hasFirst) { hasFirst = true; first = other; }
            else if (other != first) { position = c.position; return c.time; }
        }
        return -1;
    }

    /// <summary>
    /// Mức khen 0..3 (NICE..BRILLIANT), đề xuất ở ghi chú prototype:
    /// từ 5 băng trước bi thứ hai là BRILLIANT, giải đúng lượt đầu không xem gợi ý là PERFECT,
    /// 4 băng là GREAT, còn lại NICE.
    /// </summary>
    public static int TierFor(ShotResult result, BallId cue, int attemptsUsed, bool hintUsed)
    {
        int cushions = CushionsBeforeSecondBall(result, cue);
        if (cushions >= 5) return 3;
        if (attemptsUsed == 1 && !hintUsed) return 2;
        if (cushions >= 4) return 1;
        return 0;
    }

    /// <summary>Số lần bi cái chạm băng trước khi chạm bi thứ hai (bi khác bi đã chạm đầu tiên).</summary>
    public static int CushionsBeforeSecondBall(ShotResult result, BallId cue)
    {
        int cushions = 0;
        bool hasFirst = false;
        BallId first = BallId.White;
        foreach (ShotCollision c in result.collisions)
        {
            if (c.kind == CollisionKind.Cushion)
            {
                if (c.ball == cue) cushions++;
                continue;
            }
            if (c.ball != cue && c.otherBall != cue) continue;
            BallId other = c.ball == cue ? c.otherBall : c.ball;
            if (!hasFirst) { hasFirst = true; first = other; }
            else if (other != first) return cushions;
        }
        return cushions;
    }

    /// <summary>Hiện chữ khen mức <paramref name="level"/> (0..3) ngay trên điểm <paramref name="world"/>.</summary>
    public void PlayAt(int level, Vector3 world)
    {
        hasAnchor = true;
        anchorWorld = world;
        Begin(level);
    }

    /// <summary>Hiện chữ khen giữa màn (dùng để thử).</summary>
    public void Play(int level)
    {
        hasAnchor = false;
        Begin(level);
    }

    void Begin(int level)
    {
        tierIndex = Mathf.Clamp(level, 0, Tiers.Length - 1);
        tier = Tiers[tierIndex];
        var gradient = new VertexGradient(tier.top, tier.top, tier.bottom, tier.bottom);
        face.text = extrude.text = tier.word;
        face.fontSize = extrude.fontSize = tier.fontSize;
        face.enableVertexGradient = true;
        face.colorGradient = gradient;
        SeedSparks();
        t = 0f;
        playing = true;
        Animate();
        PlaySound();
    }

    void PlaySound()
    {
        if (audioSource == null || clips == null || tierIndex >= clips.Length || clips[tierIndex] == null) return;
        if (collisionSound != null && !collisionSound.Enabled) return;
        float volume = collisionSound != null ? collisionSound.MasterVolume : 1f;
        audioSource.PlayOneShot(clips[tierIndex], volume);
    }

    // Thử nhanh khi đang Play: chuột phải vào component ShotPraise trong Inspector.
    [ContextMenu("Thử NICE!")] void TryNice() => Play(0);
    [ContextMenu("Thử GREAT!")] void TryGreat() => Play(1);
    [ContextMenu("Thử PERFECT!")] void TryPerfect() => Play(2);
    [ContextMenu("Thử BRILLIANT!")] void TryBrilliant() => Play(3);

    void Update()
    {
        if (waiting)
        {
            clock += Time.deltaTime;
            if (clock >= hitTime) { waiting = false; PlayAt(pendingTier, pendingWorld); }
        }
        if (!playing) return;
        t += Time.unscaledDeltaTime;
        if (t >= tier.duration) { playing = false; Hide(); return; }
        Animate();
    }

    void Hide()
    {
        if (group != null) group.alpha = 0f;
        if (rays != null) rays.enabled = false;
        for (int i = 0; i < MaxSparks; i++) if (sparks[i].image != null) sparks[i].image.enabled = false;
    }

    // ---------- Chuyển động ----------

    // Phóng 70% → 100% + over trong 18% thời gian, nảy tắt dần về 100% tới 45%, nổi lên 55 đơn vị
    // từ 30%, mờ dần từ 62% tới hết.
    void Pose(out float scale, out float rise, out float alpha)
    {
        float k = tier.duration, over = 0.11f + (tierIndex + 1) * 0.02f;
        float a = 0.18f * k, b = 0.45f * k;
        if (t < a)
        {
            float p = t / a, e = 1f - Mathf.Pow(1f - p, 3f);
            scale = 0.7f + (0.3f + over) * e;
            alpha = Mathf.Min(1f, p * 1.6f);
        }
        else if (t < b)
        {
            float p = (t - a) / (b - a);
            scale = 1f + over * Mathf.Exp(-4f * p) * Mathf.Cos(p * Mathf.PI * 1.5f);
            alpha = 1f;
        }
        else { scale = 1f; alpha = 1f; }

        float fadeStart = 0.62f * k;
        if (t > fadeStart) alpha = Mathf.Max(0f, 1f - (t - fadeStart) / (k - fadeStart));
        float fp = Mathf.Clamp01((t - 0.3f * k) / (0.7f * k));
        rise = 55f * Fx * 1.6f * (1f - (1f - fp) * (1f - fp));
    }

    void Animate()
    {
        Pose(out float scale, out float rise, out float alpha);
        group.alpha = alpha;
        textRect.localScale = new Vector3(scale, scale, 1f);
        Vector2 home = Home();
        Vector2 center = home + new Vector2(0f, rise);
        textRect.anchoredPosition = center;

        // Mức 4: tia sáng mờ xoay chậm sau chữ.
        rays.enabled = tier.rays;
        if (tier.rays)
        {
            float ra = Mathf.Max(0f, Mathf.Sin(Mathf.Min(1f, t / (0.8f * tier.duration)) * Mathf.PI)) * 0.35f;
            rays.rectTransform.anchoredPosition = center;
            rays.rectTransform.sizeDelta = new Vector2(2100f, 2100f) * Fx;
            rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 0.35f * Mathf.Rad2Deg);
            rays.color = new Color(Tint.r, Tint.g, Tint.b, ra);
        }

        // Hạt sao vàng loé quanh chữ rồi bay nhẹ lên.
        for (int i = 0; i < MaxSparks; i++)
        {
            Spark s = sparks[i];
            float u = i < tier.sparks ? (t - s.delay) / s.life : -1f;
            bool on = u > 0f && u < 1f;
            s.image.enabled = on;
            if (!on) continue;
            float ease = 1f - (1f - u) * (1f - u), a = Mathf.Sin(u * Mathf.PI);
            float size = s.size * (0.6f + 0.6f * a);
            s.rect.anchoredPosition = home + s.start + s.drift * ease + new Vector2(0f, rise * 0.5f);
            s.rect.sizeDelta = new Vector2(size, size);
            s.rect.localRotation = Quaternion.Euler(0f, 0f, s.spin + u * 35f);
            s.image.color = new Color(SparkColor.r, SparkColor.g, SparkColor.b, a);
        }
    }

    // Vị trí gốc của chữ trong Canvas: trên điểm chạm bi, giữ trọn trong màn hình.
    Vector2 Home()
    {
        if (!hasAnchor) return textHome;
        Camera cam = Camera.main;
        if (cam == null) return textHome;
        Vector3 screen = cam.WorldToScreenPoint(anchorWorld);
        if (screen.z <= 0f) return textHome;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, screen, null, out Vector2 local);
        Rect r = rootRect.rect;
        float halfW = tier.word.Length * tier.fontSize * 0.36f + 20f, halfH = tier.fontSize * 0.6f;
        local.y += AboveBall;
        local.x = Mathf.Clamp(local.x, r.xMin + halfW, r.xMax - halfW);
        local.y = Mathf.Clamp(local.y, r.yMin + halfH, r.yMax - halfH - 60f);
        return local;
    }

    void SeedSparks()
    {
        // Cùng hạt giống cho mỗi mức nên lần nào cũng giống prototype.
        var rng = new System.Random(11 + tierIndex * 7);
        float rx = tier.word.Length * tier.fontSize * 0.36f + 100f * Fx, ry = 175f * Fx;
        for (int i = 0; i < MaxSparks; i++)
        {
            int n = Mathf.Max(1, tier.sparks);
            float ang = (i / (float)n) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
            float ring = 0.75f + (float)rng.NextDouble() * 0.45f;
            sparks[i].start = new Vector2(Mathf.Cos(ang) * rx * ring, -Mathf.Sin(ang) * ry * ring);
            sparks[i].drift = new Vector2(Mathf.Cos(ang) * (25f + (float)rng.NextDouble() * 45f), 25f + (float)rng.NextDouble() * 55f) * Fx;
            sparks[i].delay = 0.12f + (float)rng.NextDouble() * 0.32f;
            sparks[i].life = 0.4f + (float)rng.NextDouble() * 0.3f;
            sparks[i].size = (4f + (float)rng.NextDouble() * 6f) * 2.5f * 4.4f * Fx * 1.4f; // cạnh ảnh sao = 4,4 x bán kính cánh
            sparks[i].spin = (float)rng.NextDouble() * 45f;
        }
    }

    // ---------- Ảnh tạo lúc chạy ----------

    void BuildFx()
    {
        starTex = MakeTexture("PraiseStar", 64, StarAlpha);
        starSprite = ToSprite(starTex);
        raysTex = MakeTexture("PraiseRays", 256, RaysAlpha);
        raysSprite = ToSprite(raysTex);

        rays = MakeImage("Rays", raysSprite);
        rays.rectTransform.localScale = new Vector3(1f, 0.42f, 1f);

        for (int i = 0; i < MaxSparks; i++)
        {
            Image img = MakeImage("Spark" + i, starSprite);
            sparks[i].image = img;
            sparks[i].rect = img.rectTransform;
        }
    }

    Image MakeImage(string name, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(fxLayer, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        return img;
    }

    static Sprite ToSprite(Texture2D tex) =>
        Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);

    static Texture2D MakeTexture(string name, int n, System.Func<float, float, float> alphaAt)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
        var px = new Color32[n * n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = (i + 0.5f) / n * 2f - 1f, y = (j + 0.5f) / n * 2f - 1f;
                px[j * n + i] = new Color(1f, 1f, 1f, Mathf.Clamp01(alphaAt(x, y)));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    // Sao 4 cánh thon (cánh dài 0,45 cạnh ảnh), không quầng tròn.
    static float StarAlpha(float x, float y)
    {
        float arm(float along, float across)
        {
            float a = Mathf.Abs(along) / 0.45f;
            if (a >= 1f) return 0f;
            float w = 0.1f * (1f - a) + 0.005f;
            return Mathf.Clamp01(1f - Mathf.Abs(across) / w) * (1f - a * 0.3f);
        }
        return Mathf.Max(arm(x, y), arm(y, x));
    }

    static float RaysAlpha(float x, float y)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        float beams = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(12f * Mathf.Atan2(y, x)), 6f);
        return beams * Mathf.Pow(Mathf.Clamp01(1f - r), 1.5f) * Mathf.Clamp01(r * 4f);
    }
}
