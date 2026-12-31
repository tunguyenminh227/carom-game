using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nền dùng chung của màn Loading (task 60) và màn logo đầu game (task 70): thảm sàn phòng lát lặp,
/// phủ tối ở rìa, vải xanh mờ phía dưới, quầng vàng giữa màn. Hai màn cùng nền nên nối nhau không
/// thấy chớp. Toạ độ theo khung 2400 x 1080.
/// </summary>
public static class LoungeBackdrop
{
    const float RefWidth = 2400f, RefHeight = 1080f;

    /// <summary>Lát thảm theo cỡ thật của RawImage, mỗi ô cạnh <paramref name="tile"/> đơn vị Canvas.</summary>
    public static void FitCarpet(RawImage carpet, float tile)
    {
        if (carpet == null || tile <= 0f) return;
        Rect r = carpet.rectTransform.rect;
        float w = r.width > 0f ? r.width : RefWidth;
        float h = r.height > 0f ? r.height : RefHeight;
        carpet.uvRect = new Rect(0f, 0f, w / tile, h / tile);
    }

    /// <summary>Texture các lớp phủ lên thảm. Nơi gọi tự huỷ khi xong.</summary>
    public static Texture2D CreateTexture()
    {
        const int tw = 240, th = 108; // 1/10 khung 2400 x 1080, lọc Bilinear nên gradient vẫn mịn
        var texture = new Texture2D(tw, th, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "LoungeBackdrop"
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
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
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
}
