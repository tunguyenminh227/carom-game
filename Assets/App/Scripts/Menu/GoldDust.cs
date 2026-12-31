using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hạt vàng bay lên, dùng chung cho màn Loading (task 60) và màn logo đầu game (task 70).
/// Tạo hạt trong một lớp phủ kín Canvas; nơi dùng gọi <see cref="Animate"/> mỗi khung hình.
/// </summary>
public class GoldDust
{
    const float RefWidth = 2400f, RefHeight = 1080f;

    struct Particle
    {
        public RectTransform rect;
        public Image image;
        public float x, y, speed, phase, drift;
    }

    readonly Particle[] particles;
    readonly Texture2D dotTexture;
    readonly Sprite dotSprite;

    public GoldDust(RectTransform layer, int count)
    {
        dotTexture = MakeDotTexture(32);
        dotSprite = Sprite.Create(dotTexture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f);

        // Cùng hạt giống nên lần nào cũng giống nhau.
        var rng = new System.Random(7);
        particles = new Particle[count];
        for (int k = 0; k < count; k++)
        {
            var go = new GameObject("Dot" + k, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(layer, false);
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

    public void Animate(float t)
    {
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

    /// <summary>Huỷ texture và sprite tự tạo. Gọi khi màn dùng nó bị huỷ.</summary>
    public void Dispose()
    {
        if (dotSprite != null) Object.Destroy(dotSprite);
        if (dotTexture != null) Object.Destroy(dotTexture);
    }

    /// <summary>Chấm tròn trắng mờ dần ra mép.</summary>
    public static Texture2D MakeDotTexture(int n)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "GoldDot" };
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
}
