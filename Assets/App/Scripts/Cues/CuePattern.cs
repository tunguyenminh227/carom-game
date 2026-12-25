using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Vân riêng của một cây Legend theo mã pattern 1–999 (task 65). Cùng cây, cùng mã thì lúc nào cũng ra cùng một vân, ở
/// màn Cây cơ, màn mở cơ lẫn trên bàn. Mã 0 là vân gốc.
///
/// Lúc hiện cây, texture của thân và tay cầm được vẽ lại một lần (dịch, xoay, uốn vân, chỉnh nhẹ màu) rồi gắn vào bản
/// sao vật liệu. Vẫn là shader Lit cũ, nên khi chơi không tốn thêm gì ngoài bộ nhớ texture. Xoá cây thì trả lại hết.
///
/// Đổi công thức ở đây là đổi vân của mọi cây người chơi đang giữ. Phát hành rồi thì đừng đổi.
/// </summary>
public class CuePattern : MonoBehaviour
{
    const string ShaderPath = "CuePattern/CuePatternBake";
    /// <summary>Phần chiều dài texture Forearm có vân, sau đó là vòng kim loại và ống đuôi.</summary>
    const float ForearmLimit = 0.826f;

    static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), MainTex = Shader.PropertyToID("_MainTex"),
        MetallicMap = Shader.PropertyToID("_MetallicGlossMap"), EmissionMap = Shader.PropertyToID("_EmissionMap"),
        SlideId = Shader.PropertyToID("_Slide"), WarpId = Shader.PropertyToID("_Warp"), ToneId = Shader.PropertyToID("_Tone");

    static Material baker;

    struct Baked
    {
        public Texture source;
        public RenderTexture target;
        public Vector4 slide, warp, tone;
    }

    readonly List<Baked> baked = new List<Baked>();
    readonly List<Material> materials = new List<Material>();

    /// <summary>"#042".</summary>
    public static string Label(int code) => "#" + code.ToString("000");

    /// <summary>Cho cây vừa tạo từ prefab mang vân của mã <paramref name="code"/>. Mã 0 thì để nguyên.</summary>
    public static void Apply(GameObject model, CueCatalog.Cue cue, int code)
    {
        if (code <= 0 || model == null || cue == null) return;
        if (baker == null)
        {
            var shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null)
            {
                Debug.LogError("Thiếu shader Resources/" + ShaderPath + ", cây hiện vân gốc.");
                return;
            }
            baker = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        model.AddComponent<CuePattern>().Build(cue, code);
    }

    /// <summary>Đổi màu tối đa (độ) mà cây vẫn ra đúng tên của nó.</summary>
    static float HueRange(string cueId)
    {
        switch (cueId)
        {
            case "sapphire-tide": return 5f; // nhiều hơn thì ngả tím
            case "ruby-flame": return 7f;
            case "emerald-glow": return 14f;
            case "black-pearl": return 25f;
            case "prism-fade": return 12f;
            default: return 5f;
        }
    }

    void Build(CueCatalog.Cue cue, int code)
    {
        uint seed = unchecked((uint)code * 2654435761u);
        // Thứ tự lấy số là một phần của công thức.
        float slideForearm = Next(ref seed) * 2f, slideGrip = Next(ref seed) * 2f;
        float turnForearm = Next(ref seed), turnGrip = Next(ref seed);
        float direction = Next(ref seed) > 0.5f ? 1f : -1f;
        float hue = Next(ref seed) * 2f - 1f, tone = Next(ref seed) * 2f - 1f;
        var warp = new Vector4(Mathf.Lerp(0.02f, 0.09f, Next(ref seed)), Mathf.Lerp(0.02f, 0.12f, Next(ref seed)), Next(ref seed), Next(ref seed));
        var color = new Vector4(HueRange(cue.Id) * hue * Mathf.Deg2Rad, 1f + 0.12f * tone, 0f, 1f);

        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            Material[] shared = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < shared.Length; i++)
            {
                if (shared[i] == null) continue;
                bool grip = shared[i].name.EndsWith("_Grip");
                if (!grip && !shared[i].name.EndsWith("_Forearm")) continue;
                var slide = grip ? new Vector4(slideGrip, turnGrip, direction, 1f) : new Vector4(slideForearm, turnForearm, direction, ForearmLimit);
                var copy = new Material(shared[i]);
                materials.Add(copy);
                Texture map = Bake(copy, BaseMap, false, slide, warp, color);
                if (map != null) copy.SetTexture(MainTex, map);
                Bake(copy, MetallicMap, true, slide, warp, Vector4.zero);
                Bake(copy, EmissionMap, false, slide, warp, color);
                shared[i] = copy;
                changed = true;
            }
            if (changed) r.sharedMaterials = shared;
        }
    }

    /// <summary>Số 0..1 lặp lại được trên mọi máy. Không dùng System.Random vì thuật toán của nó có thể đổi theo bản .NET.</summary>
    static float Next(ref uint seed)
    {
        unchecked
        {
            seed += 0x6D2B79F5u;
            uint t = seed;
            t = (t ^ (t >> 15)) * (t | 1u);
            t ^= t + (t ^ (t >> 7)) * (t | 61u);
            return (t ^ (t >> 14)) / 4294967296f;
        }
    }

    Texture Bake(Material material, int property, bool linear, Vector4 slide, Vector4 warp, Vector4 tone)
    {
        Texture source = material.GetTexture(property);
        if (source == null) return null;
        var target = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32,
            linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB)
        {
            name = source.name + "_Pattern",
            useMipMap = true,
            autoGenerateMips = false,
            wrapMode = source.wrapMode,
            filterMode = FilterMode.Trilinear,
            anisoLevel = Mathf.Max(source.anisoLevel, 4),
        };
        var item = new Baked { source = source, target = target, slide = slide, warp = warp, tone = tone };
        baked.Add(item);
        Draw(item);
        material.SetTexture(property, target);
        return target;
    }

    static void Draw(Baked item)
    {
        baker.SetVector(SlideId, item.slide);
        baker.SetVector(WarpId, item.warp);
        baker.SetVector(ToneId, item.tone);
        RenderTexture previous = RenderTexture.active;
        Graphics.Blit(item.source, item.target, baker);
        RenderTexture.active = previous;
        item.target.GenerateMips();
    }

    // Máy có thể xoá nội dung RenderTexture khi app ra nền: vẽ lại.
    void Update()
    {
        foreach (Baked item in baked) if (!item.target.IsCreated()) Draw(item);
    }

    void OnDestroy()
    {
        foreach (Baked item in baked)
        {
            item.target.Release();
            Destroy(item.target);
        }
        foreach (Material material in materials) Destroy(material);
    }
}
