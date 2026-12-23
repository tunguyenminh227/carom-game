using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ảnh ngang của một cây cho thẻ và thanh lực. Cây không có pattern dùng ảnh chụp sẵn
/// (<see cref="CueCatalog.LoadPreview"/>); cây có mã pattern thì chụp model lúc chạy, cùng góc và đèn với ảnh sẵn
/// (CueSkinBuilder), một lần cho mỗi mã rồi giữ lại.
/// </summary>
public static class CueThumbnail
{
    const int Width = 1024, Height = 64;
    static readonly Vector3 Origin = new Vector3(0f, -1500f, 0f);

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => cache.Clear();

    static string Key(CueCatalog.Cue cue, int pattern) => cue.Id + ":" + pattern;

    /// <summary>Đã có ảnh đúng vân, không phải chụp.</summary>
    public static bool IsReady(CueCatalog.Cue cue, int pattern) => pattern == 0 || (cache.TryGetValue(Key(cue, pattern), out Sprite s) && s != null);

    /// <summary>Ảnh có ngay: đúng vân nếu đã chụp, chưa thì ảnh vân gốc.</summary>
    public static Sprite GetReady(CueCatalog.Cue cue, int pattern) =>
        pattern != 0 && cache.TryGetValue(Key(cue, pattern), out Sprite s) && s != null ? s : CueCatalog.LoadPreview(cue);

    /// <summary>Ảnh đúng vân, chụp ngay nếu chưa có. Không gọi trong lúc camera đang vẽ.</summary>
    public static Sprite Get(CueCatalog.Cue cue, int pattern)
    {
        if (IsReady(cue, pattern)) return GetReady(cue, pattern);
        GameObject prefab = CueCatalog.LoadPrefab(cue);
        if (prefab == null) return CueCatalog.LoadPreview(cue);

        // URP không theo culling mask của đèn directional, nên tắt đèn của scene trong lúc chụp.
        var turnedOff = new List<Light>();
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (l.enabled && l.type == LightType.Directional) { l.enabled = false; turnedOff.Add(l); }

        var rig = new GameObject("CueThumbnail");
        rig.transform.position = Origin;
        GameObject model = Object.Instantiate(prefab, rig.transform, false);
        CuePattern.Apply(model, cue, pattern);
        Bounds bounds = default;
        bool any = false;
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CuePreview3D.PreviewLayer;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            if (!any) { bounds = r.bounds; any = true; }
            else bounds.Encapsulate(r.bounds);
        }
        AddLight(rig.transform, 1.3f, Quaternion.Euler(40f, -70f, 0f));
        AddLight(rig.transform, 0.5f, Quaternion.Euler(-25f, -120f, 0f));

        var cam = new GameObject("Camera").AddComponent<Camera>();
        cam.transform.SetParent(rig.transform, false);
        cam.enabled = false;
        cam.orthographic = true;
        cam.orthographicSize = bounds.size.z * 1.02f * Height / Width / 2f;
        cam.cullingMask = 1 << CuePreview3D.PreviewLayer;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.clear;
        cam.allowHDR = false;
        cam.nearClipPlane = 0.5f;
        cam.farClipPlane = 4f;
        cam.transform.SetPositionAndRotation(bounds.center + Vector3.right * 2f, Quaternion.LookRotation(Vector3.left, Vector3.up));

        RenderTexture target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        cam.targetTexture = target;
        cam.Render();
        cam.targetTexture = null;

        var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { name = "T_UI_Cue_" + cue.Asset + CuePattern.Label(pattern), wrapMode = TextureWrapMode.Clamp };
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        texture.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0, false);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);
        Unmultiply(texture);

        rig.SetActive(false);
        Object.Destroy(rig);
        foreach (Light l in turnedOff) if (l != null) l.enabled = true;

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Width, Height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        cache[Key(cue, pattern)] = sprite;
        return sprite;
    }

    /// <summary>Bỏ ảnh của cây đã phân tách.</summary>
    public static void Forget(CueCatalog.Cue cue, int pattern)
    {
        if (!cache.TryGetValue(Key(cue, pattern), out Sprite sprite)) return;
        cache.Remove(Key(cue, pattern));
        if (sprite == null) return;
        Object.Destroy(sprite.texture);
        Object.Destroy(sprite);
    }

    static void AddLight(Transform rig, float intensity, Quaternion rotation)
    {
        var light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(rig, false);
        light.transform.rotation = rotation;
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
    }

    /// <summary>Điểm ở viền đã trộn với nền đen: trả về màu gốc, để UI không vẽ ra viền tối.</summary>
    static void Unmultiply(Texture2D texture)
    {
        Color32[] pixels = texture.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            byte alpha = pixels[i].a;
            if (alpha == 0 || alpha == 255) continue;
            Color c = ((Color)pixels[i]).linear;
            float a = alpha / 255f;
            c = new Color(Mathf.Min(1f, c.r / a), Mathf.Min(1f, c.g / a), Mathf.Min(1f, c.b / a)).gamma;
            c.a = a;
            pixels[i] = c;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
    }
}
