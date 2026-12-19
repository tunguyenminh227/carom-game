using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sống trong scene <c>Loading</c>: tải scene đích ở <see cref="SceneFlow.TargetScene"/> rồi
/// chuyển qua. Theo docs/menu-ui.md, mọi lần đổi giữa Menu và CaromTable đều qua màn này.
///
/// Phần nhìn theo prototype task 60 (canvas UI prototype task 48, trang "Task 60"): nền thảm sàn
/// phòng, phủ tối ở rìa, vải xanh mờ phía dưới, quầng vàng giữa màn, hạt vàng bay lên, bi trắng và
/// bi vàng lăn từ hai bên vào chạm nhau rồi nảy về (vòng 2,6 s). Toạ độ tính theo khung 2400 x 1080,
/// gốc ở tâm Canvas. Mọi thứ chạy theo thời gian thật nên vẫn chạy khi Time.timeScale = 0.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    const float RefWidth = 2400f, RefHeight = 1080f;
    const float BallCycle = 2.6f;

    [Tooltip("Tuỳ chọn, 0..1")]
    [SerializeField] Slider progressBar;
    [Tooltip("Tuỳ chọn, số % dưới thanh tiến độ")]
    [SerializeField] TMP_Text percentLabel;
    [Tooltip("Giây tối thiểu hiện màn chờ, tránh chớp màn hình khi tải rất nhanh")]
    [SerializeField] float minShowSeconds = 0.6f;

    [Header("Nền")]
    [Tooltip("Texture thảm sàn phòng, lát lặp (texture phải để Wrap Mode = Repeat)")]
    [SerializeField] RawImage carpet;
    [Tooltip("Cạnh một ô thảm, đơn vị Canvas 2400 x 1080")]
    [SerializeField] float carpetTile = 750f;
    [Tooltip("Lớp phủ tối, vải xanh, quầng vàng: texture tự tạo lúc chạy")]
    [SerializeField] RawImage backdrop;

    [Header("Bi")]
    [SerializeField] Shader ballShader;
    [SerializeField] Image whiteBall;
    [SerializeField] Image yellowBall;
    [Tooltip("Bán kính bi, đơn vị Canvas")]
    [SerializeField] float ballRadius = 65f;
    [Tooltip("Khoảng cách từ tâm màn tới tâm bi lúc đứng yên ở hai bên")]
    [SerializeField] float ballRestOffset = 525f;

    [Header("Hạt vàng")]
    [SerializeField] RectTransform particleLayer;
    [SerializeField] int particleCount = 22;

    struct Particle
    {
        public RectTransform rect;
        public Image image;
        public float x, y, speed, phase, drift;
    }

    Particle[] particles;
    Material whiteMaterial, yellowMaterial;
    Texture2D backdropTexture, dotTexture;
    Sprite dotSprite;
    float animStart;

    void Start()
    {
        animStart = Time.unscaledTime;
        SetupCarpet();
        SetupBackdrop();
        SetupBalls();
        SetupParticles();
        Animate(0f);
        StartCoroutine(LoadTarget());
    }

    void Update()
    {
        Animate(Time.unscaledTime - animStart);
    }

    void OnDestroy()
    {
        if (whiteMaterial != null) Destroy(whiteMaterial);
        if (yellowMaterial != null) Destroy(yellowMaterial);
        if (backdropTexture != null) Destroy(backdropTexture);
        if (dotSprite != null) Destroy(dotSprite);
        if (dotTexture != null) Destroy(dotTexture);
    }

    IEnumerator LoadTarget()
    {
        string target = SceneFlow.TargetScene;
        if (string.IsNullOrEmpty(target))
        {
            Debug.LogWarning("LoadingScreen: SceneFlow.TargetScene rỗng, không biết tải scene nào.");
            yield break;
        }

        float loadStart = Time.unscaledTime;
        AsyncOperation op = SceneManager.LoadSceneAsync(target);
        op.allowSceneActivation = false;

        while (op.progress < 0.9f)
        {
            SetProgress(Mathf.Clamp01(op.progress / 0.9f));
            yield return null;
        }

        SetProgress(1f);

        float elapsed = Time.unscaledTime - loadStart;
        if (elapsed < minShowSeconds) yield return new WaitForSecondsRealtime(minShowSeconds - elapsed);

        op.allowSceneActivation = true;
    }

    void SetProgress(float value)
    {
        if (progressBar != null) progressBar.value = value;
        if (percentLabel != null) percentLabel.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    // ---------- Nền ----------

    void SetupCarpet()
    {
        if (carpet == null || carpetTile <= 0f) return;
        Rect r = carpet.rectTransform.rect;
        float w = r.width > 0f ? r.width : RefWidth;
        float h = r.height > 0f ? r.height : RefHeight;
        carpet.uvRect = new Rect(0f, 0f, w / carpetTile, h / carpetTile);
    }

    void SetupBackdrop()
    {
        if (backdrop == null) return;
        const int tw = 240, th = 108; // 1/10 khung 2400 x 1080, lọc Bilinear nên gradient vẫn mịn
        backdropTexture = new Texture2D(tw, th, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "LoadingBackdrop"
        };
        var pixels = new Color32[tw * th];
        for (int j = 0; j < th; j++)
        {
            // Hàng 0 của texture là đáy ảnh; y tính từ mép trên như prototype.
            float y = (th - 1 - j + 0.5f) * (RefHeight / th);
            for (int i = 0; i < tw; i++)
            {
                float x = (i + 0.5f) * (RefWidth / tw);
                pixels[j * tw + i] = BackdropAt(x, y);
            }
        }
        backdropTexture.SetPixels32(pixels);
        backdropTexture.Apply(false, true);
        backdrop.texture = backdropTexture;
        backdrop.color = Color.white;
    }

    // Các lớp như prototype, đơn vị khung 2400 x 1080, gốc trên-trái, ghép lần lượt kiểu "over".
    static Color BackdropAt(float x, float y)
    {
        const float cx = 1200f, cy = 445f;
        var acc = new Color(0f, 0f, 0f, 0f);

        // Phủ tối lên thảm: giữa gần như để nguyên, ra rìa tối dần.
        float d = Dist(x, y, cx, cy);
        float t = Mathf.Clamp01((d - 25f) / (1800f - 25f));
        float a = t < 0.45f ? Mathf.Lerp(0.05f, 0.3f, t / 0.45f) : Mathf.Lerp(0.3f, 0.5f, (t - 0.45f) / 0.55f);
        acc = Over(acc, new Color(10f / 255f, 7f / 255f, 8f / 255f, a));

        // Vải xanh mờ phía dưới, elip dẹt.
        float fy = (y - 750f) / 0.26f;
        float fd = Mathf.Sqrt((x - cx) * (x - cx) + fy * fy) / 2280f;
        if (fd < 1f)
        {
            var feltIn = new Color(54f / 255f, 122f / 255f, 90f / 255f, 0.5f);
            var feltMid = new Color(36f / 255f, 87f / 255f, 63f / 255f, 0.22f);
            var feltOut = new Color(36f / 255f, 87f / 255f, 63f / 255f, 0f);
            acc = Over(acc, fd < 0.5f ? Color.Lerp(feltIn, feltMid, fd / 0.5f) : Color.Lerp(feltMid, feltOut, (fd - 0.5f) / 0.5f));
        }

        // Quầng vàng ấm giữa màn.
        float hd = Mathf.Clamp01((d - 84f) / (364f - 84f));
        acc = Over(acc, new Color(240f / 255f, 207f / 255f, 134f / 255f, 0.13f * (1f - hd)));

        // Viền tối.
        float vd = Mathf.Clamp01((Dist(x, y, cx, 540f) - 378f) / (1872f - 378f));
        acc = Over(acc, new Color(0f, 0f, 0f, 0.55f * vd));

        return acc;
    }

    static float Dist(float x, float y, float px, float py) => Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py));

    // Ghép màu thẳng (chưa nhân alpha): src đè lên dst.
    static Color Over(Color dst, Color src)
    {
        float outA = src.a + dst.a * (1f - src.a);
        if (outA <= 0f) return new Color(0f, 0f, 0f, 0f);
        Color rgb = (src * src.a + dst * (dst.a * (1f - src.a))) / outA;
        rgb.a = outA;
        return rgb;
    }

    // ---------- Bi ----------

    void SetupBalls()
    {
        if (ballShader == null) return;
        whiteMaterial = MakeBallMaterial(whiteBall, "#F5F2EA", "#8D8676", "#FFFFFF", 1f);
        yellowMaterial = MakeBallMaterial(yellowBall, "#F2C230", "#6B4C06", "#FFF3A8", 0f);
    }

    Material MakeBallMaterial(Image image, string baseHex, string darkHex, string hiHex, float spots)
    {
        if (image == null) return null;
        var mat = new Material(ballShader) { name = image.name + " (Loading)" };
        mat.SetColor("_BaseColor", Hex(baseHex));
        mat.SetColor("_DarkColor", Hex(darkHex));
        mat.SetColor("_HiColor", Hex(hiHex));
        mat.SetColor("_SpotColor", Hex("#C0262E"));
        mat.SetFloat("_SpotAmount", spots);
        // Sprite trong scene chỉ để xem trước trong Editor; shader tự vẽ cả quả bi trên quad 0..1.
        image.sprite = null;
        image.color = Color.white;
        image.material = mat;
        image.rectTransform.sizeDelta = new Vector2(ballRadius * 2f, ballRadius * 2f);
        return mat;
    }

    static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

    // Hai bi lăn nhanh dần vào chạm nhau trong 1 s, nảy về chậm dần trong 1,2 s, nghỉ 0,4 s.
    float BallOffset(float t)
    {
        float u = t % BallCycle, D = ballRestOffset, R = ballRadius;
        if (u < 1.0f) return D - (D - R) * u * u;
        if (u < 2.2f) { float p = (u - 1.0f) / 1.2f; return R + (D - R) * (1f - Mathf.Pow(1f - p, 3f)); }
        return D;
    }

    // ---------- Hạt vàng ----------

    void SetupParticles()
    {
        if (particleLayer == null || particleCount <= 0) return;
        dotTexture = MakeDotTexture(32);
        dotSprite = Sprite.Create(dotTexture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f);

        // Cùng hạt giống nên lần nào màn chờ cũng giống nhau.
        var rng = new System.Random(7);
        particles = new Particle[particleCount];
        for (int k = 0; k < particleCount; k++)
        {
            var go = new GameObject("Dot" + k, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(particleLayer, false);
            var img = go.GetComponent<Image>();
            img.sprite = dotSprite;
            img.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            float size = 0.6f + (float)rng.NextDouble() * 1.3f; // bán kính quầng = 3 x size (px prototype)
            rect.sizeDelta = Vector2.one * size * 6f * 2.5f;
            particles[k] = new Particle
            {
                rect = rect,
                image = img,
                x = (float)rng.NextDouble(),
                y = (float)rng.NextDouble(),
                speed = (6f + (float)rng.NextDouble() * 10f) * 2.5f,
                phase = (float)rng.NextDouble() * 6.28f,
                drift = (4f + (float)rng.NextDouble() * 10f) * 2.5f
            };
        }
    }

    static Texture2D MakeDotTexture(int n)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "LoadingDot" };
        var px = new Color32[n * n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float dx = (i + 0.5f) / n * 2f - 1f, dy = (j + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[j * n + i] = new Color(1f, 1f, 1f, a * a);
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    // ---------- Mỗi khung hình ----------

    void Animate(float t)
    {
        float off = BallOffset(t);
        if (whiteBall != null) SetX(whiteBall.rectTransform, -off);
        if (yellowBall != null) SetX(yellowBall.rectTransform, off);
        // Lăn không trượt: góc xoay bằng quãng đã đi chia bán kính. Bi vàng trơn nên không cần.
        if (whiteMaterial != null) whiteMaterial.SetFloat("_Roll", (ballRestOffset - off) / ballRadius);

        if (particles == null) return;
        const float span = 810f, fade = 100f; // hạt bay trong dải 810 px từ mép trên xuống
        var gold = new Color(1f, 236f / 255f, 190f / 255f, 1f);
        for (int k = 0; k < particles.Length; k++)
        {
            Particle p = particles[k];
            float yTop = Mathf.Repeat(p.y * span - t * p.speed, span);
            float x = (p.x - 0.5f) * RefWidth * 0.8f + Mathf.Sin(t * 0.5f + p.phase) * p.drift;
            float edge = Mathf.Clamp01(Mathf.Min(yTop / fade, (span - yTop) / fade));
            gold.a = edge * (0.35f + 0.4f * (0.5f + 0.5f * Mathf.Sin(t * 1.7f + p.phase)));
            p.rect.anchoredPosition = new Vector2(x, RefHeight / 2f - yTop);
            p.image.color = gold;
        }
    }

    static void SetX(RectTransform rect, float x)
    {
        Vector2 pos = rect.anchoredPosition;
        pos.x = x;
        rect.anchoredPosition = pos;
    }
}
