using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ánh lóe của viên đá ở đuôi cơ (Sapphire Tide, Ruby Flame, Emerald Glow, Black Pearl, Prism Fade).
///
/// Đá quý không tự phát sáng, nên ở đây chỉ có phản chiếu: một mặt đá hắt đèn của cảnh thẳng vào camera
/// thì chỗ đó lóe lên, lệch vài độ là tắt. Mỗi khung hình, tìm mặt đá có pháp tuyến gần nhất với
/// hướng giữa đèn và camera đang nhìn cây rồi đặt một ngôi sao nhỏ ở đó. Cơ xoay, đổi hướng ngắm hay camera di
/// chuyển thì ánh lóe tự chớp tắt. Đuôi cơ ra khỏi vùng đèn chiếu thì không lóe. Đứng yên đúng góc thì sau khoảng nửa giây
/// ngôi sao dịu xuống thành một đốm nhỏ sáng đều (<see cref="RestLevel"/>), để không làm rối mắt lúc ngắm.
/// </summary>
[DefaultExecutionOrder(1000)] // sau AimController và CuePreview3D, khi cây đã ở đúng chỗ của khung hình
public class CueGemGlint : MonoBehaviour
{
    [SerializeField] Material material;
    [SerializeField, ColorUsage(false)] Color tint = Color.white;
    [Tooltip("Tâm từng mặt đá, trong hệ của gốc prefab")]
    [SerializeField] Vector3[] centers = new Vector3[0];
    [Tooltip("Pháp tuyến từng mặt đá")]
    [SerializeField] Vector3[] normals = new Vector3[0];
    [Tooltip("Độ mạnh từng mặt, 0 là mặt không lóe. Lệch nhau để nhịp lóe không đều tăm tắp")]
    [SerializeField] float[] strengths = new float[0];

    [Header("Cỡ và góc")]
    [Tooltip("Cỡ ngôi sao, mét")]
    [SerializeField] float size = 0.055f;
    [Tooltip("Nhìn từ xa thì to thêm để vẫn thấy: tối thiểu bằng phần này của chiều cao màn hình")]
    [SerializeField] float minScreenFraction = 0.055f;
    [SerializeField] float maxSize = 0.17f;
    [Tooltip("Lệch quá góc này (độ) thì tắt hẳn")]
    [SerializeField] float outerAngle = 5.5f;
    [Tooltip("Lệch dưới góc này (độ) thì sáng hết cỡ")]
    [SerializeField] float innerAngle = 1.5f;

    /// <summary>Một mặt đá lóe liên tục quá FadeStart giây thì dịu dần, tới FadeEnd thì còn RestLevel và giữ nguyên
    /// (đèn, đá, mắt đứng yên thì đốm sáng không tự mất); lệch góc rồi quay lại mới lóe mạnh tiếp.</summary>
    const float FadeStart = 0.35f, FadeEnd = 0.8f, RestLevel = 0.28f;

    /// <summary>Độ rọi của đèn tại viên đá: dưới DarkLevel thì không lóe, từ LitLevel trở lên thì lóe hết cỡ.
    /// Trên mặt bàn, dưới ba đèn treo, độ rọi khoảng 2,5; ngoài mép bàn giảm nhanh.</summary>
    const float DarkLevel = 0.8f, LitLevel = 2f;

    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int IntensityId = Shader.PropertyToID("_Intensity");
    static Mesh quad;
    static Camera[] cameras = new Camera[8];

    readonly List<Light> lights = new List<Light>();
    MaterialPropertyBlock block;
    MeshRenderer star;
    float[] litTime = new float[0];

    /// <summary>CueSkinBuilder điền dữ liệu của viên đá.</summary>
    public void Setup(Material glintMaterial, Color color, Vector3[] facetCenters, Vector3[] facetNormals, float[] facetStrengths)
    {
        material = glintMaterial;
        tint = color;
        centers = facetCenters;
        normals = facetNormals;
        strengths = facetStrengths;
    }

    void OnEnable() => FindLights();

    /// <summary>Đèn có thể chiếu vào cây. Bỏ đèn Baked: chúng chỉ nằm trong lightmap của phòng, không chiếu cây
    /// cơ. Lấy cả đèn đang tắt của khung xem trước, vì chúng chỉ bật trong lúc camera của khung vẽ.</summary>
    public void FindLights()
    {
        lights.Clear();
        foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
        {
            LightBakingOutput baked = l.bakingOutput;
            if (baked.isBaked && baked.lightmapBakeType == LightmapBakeType.Baked) continue;
            if (l.enabled || l.transform.root == transform.root) lights.Add(l);
        }
    }

    void LateUpdate()
    {
        int count = Camera.allCamerasCount;
        if (cameras.Length < count) cameras = new Camera[count];
        count = Camera.GetAllCameras(cameras);
        // Bàn chơi và khung xem trước đều chỉ có một camera nhìn thấy cây.
        Camera viewer = null;
        for (int i = 0; i < count && viewer == null; i++)
            if ((cameras[i].cullingMask & (1 << gameObject.layer)) != 0) viewer = cameras[i];
        System.Array.Clear(cameras, 0, cameras.Length);
        Place(viewer, Time.unscaledDeltaTime);
    }

    /// <summary>Đặt ngôi sao cho camera này, tắt nếu không mặt nào phản chiếu. Trả về độ sáng 0–1.</summary>
    public float Place(Camera cam, float deltaTime = 0f)
    {
        Vector3 position = default;
        float intensity = cam == null || material == null ? 0f : Find(cam, deltaTime, out position);
        if (intensity < 0.005f)
        {
            if (star != null) star.enabled = false;
            return 0f;
        }

        Vector3 toCamera = ViewDirection(cam, position);
        float viewHeight = cam.orthographic
            ? cam.orthographicSize * 2f
            : 2f * Vector3.Distance(cam.transform.position, position) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float s = Mathf.Clamp(viewHeight * minScreenFraction, size, maxSize) * Mathf.Lerp(0.6f, 1f, intensity);

        if (star == null) star = MakeStar();
        star.gameObject.layer = gameObject.layer;
        // Nhích về phía camera cho tia sáng không cắm vào thân cơ.
        star.transform.SetPositionAndRotation(position + toCamera * 0.02f, cam.transform.rotation);
        star.transform.localScale = new Vector3(s, s, s);
        block.SetColor(ColorId, tint);
        block.SetFloat(IntensityId, intensity);
        star.SetPropertyBlock(block);
        star.enabled = true;
        return intensity;
    }

    MeshRenderer MakeStar()
    {
        if (quad == null) quad = MakeQuad();
        block = new MaterialPropertyBlock();
        var go = new GameObject("GemGlint") { hideFlags = HideFlags.DontSave };
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = quad;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        return r;
    }

    /// <summary>Mặt đá đang phản chiếu đèn vào camera rõ nhất.</summary>
    float Find(Camera cam, float deltaTime, out Vector3 position)
    {
        position = default;
        float best = 0f;
        float outer = Mathf.Cos(outerAngle * Mathf.Deg2Rad), inner = Mathf.Cos(innerAngle * Mathf.Deg2Rad);
        Matrix4x4 toWorld = transform.localToWorldMatrix;
        if (litTime.Length != normals.Length) litTime = new float[normals.Length];
        for (int i = 0; i < normals.Length; i++)
        {
            if (strengths[i] <= 0f) continue;
            Vector3 center = toWorld.MultiplyPoint3x4(centers[i]);
            Vector3 normal = toWorld.MultiplyVector(normals[i]).normalized;
            Vector3 view = ViewDirection(cam, center);
            float k = 0f;
            if (Vector3.Dot(normal, view) > 0f)
            {
                foreach (Light l in lights)
                {
                    if (l == null || !(l.isActiveAndEnabled || l.transform.root == transform.root)) continue;
                    float reach = LightReach(l, center, out Vector3 toLight);
                    if (reach <= 0f || Vector3.Dot(normal, toLight) <= 0f) continue;
                    k = Mathf.Max(k, reach * Mathf.InverseLerp(outer, inner, Vector3.Dot(normal, (view + toLight).normalized)));
                }
            }
            if (k <= 0f)
            {
                litTime[i] = 0f;
                continue;
            }
            litTime[i] += deltaTime;
            k = k * k * (3f - 2f * k) * strengths[i] * Mathf.Lerp(RestLevel, 1f, Mathf.InverseLerp(FadeEnd, FadeStart, litTime[i]));
            if (k <= best) continue;
            best = k;
            position = center;
        }
        return best;
    }

    static Vector3 ViewDirection(Camera cam, Vector3 point) =>
        cam.orthographic ? -cam.transform.forward : (cam.transform.position - point).normalized;

    /// <summary>Đèn chiếu tới điểm này mạnh cỡ nào, 0–1, và hướng về đèn. Suy giảm theo khoảng cách và góc
    /// chùm sáng giống URP, nên chỗ nào thân cơ tối thì đá cũng không lóe.</summary>
    static float LightReach(Light l, Vector3 point, out Vector3 direction)
    {
        direction = -l.transform.forward;
        if (l.type == LightType.Directional) return 1f;
        if (l.type != LightType.Point && l.type != LightType.Spot) return 0f;

        Vector3 d = l.transform.position - point;
        float sqr = Mathf.Max(d.sqrMagnitude, 1e-4f);
        float range = sqr / (l.range * l.range);
        float fade = Mathf.Clamp01(1f - range * range);
        float level = l.intensity * fade * fade / sqr;
        d /= Mathf.Sqrt(sqr);
        if (l.type == LightType.Spot)
        {
            float cone = Mathf.InverseLerp(Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad),
                Mathf.Cos(l.innerSpotAngle * 0.5f * Mathf.Deg2Rad), Vector3.Dot(direction, d));
            level *= cone * cone;
        }
        direction = d;
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DarkLevel, LitLevel, level));
    }

    static Mesh MakeQuad()
    {
        var mesh = new Mesh { name = "CueGemGlint", hideFlags = HideFlags.HideAndDontSave };
        mesh.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) };
        mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        mesh.UploadMeshData(true);
        return mesh;
    }
}
