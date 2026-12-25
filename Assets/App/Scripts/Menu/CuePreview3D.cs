using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Khung xem trước lớn của màn Cây cơ: vẽ model 3D thật của cây đang chọn (prefab
/// <c>Resources/Cues/Cue_&lt;Asset&gt;</c>, cùng prefab dùng trên bàn), nằm ngang, đầu cơ bên phải,
/// tự xoay chậm quanh trục dọc của cây. Thẻ nhỏ vẫn dùng ảnh chụp sẵn.
///
/// Một camera riêng chỉ nhìn layer <see cref="PreviewLayer"/> vẽ vào RenderTexture, <see cref="RawImage"/>
/// hiện texture đó. Cây, camera, đèn đặt xa scene (<see cref="Origin"/>) nên camera của scene không
/// thấy. URP không tôn trọng culling mask của đèn directional, nên hai đèn của khung chỉ bật trong lúc
/// camera này vẽ, để không chiếu sáng phòng phía sau. Mọi thứ chỉ tồn tại khi khung đang hiện (panel mở):
/// tắt panel là xoá hết, không tốn gì.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class CuePreview3D : MonoBehaviour
{
    /// <summary>Layer riêng cho cây xem trước (giống lúc chụp ảnh thẻ).</summary>
    public const int PreviewLayer = 31;
    static readonly Vector3 Origin = new Vector3(0f, -1000f, 0f);

    [Tooltip("Tốc độ xoay quanh trục dọc của cây, độ mỗi giây")]
    [SerializeField] float degreesPerSecond = 30f;
    [Tooltip("Cỡ RenderTexture, cùng tỉ lệ với khung")]
    [SerializeField] Vector2Int textureSize = new Vector2Int(2048, 128);

    RawImage image;
    RenderTexture texture;
    Camera previewCamera;
    readonly System.Collections.Generic.List<Light> lights = new System.Collections.Generic.List<Light>();
    Transform rig;
    Transform spinner;
    GameObject cueInstance;
    CueCatalog.Cue shown;
    int shownPattern;
    float angle;

    /// <summary>Hiện cây <paramref name="cue"/>. Gọi lại với cây khác thì thay cây, giữ góc xoay.</summary>
    /// <param name="pattern">Mã pattern của cây Legend, 0 là vân gốc.</param>
    public void Show(CueCatalog.Cue cue, int pattern = 0)
    {
        if (cueInstance != null && shown == cue && shownPattern == pattern) return;
        shown = cue;
        shownPattern = pattern;
        if (!isActiveAndEnabled) return;
        EnsureRig();
        if (cueInstance != null) Kill(cueInstance);
        cueInstance = null;

        GameObject prefab = CueCatalog.LoadPrefab(cue);
        if (prefab == null) return;
        cueInstance = Instantiate(prefab, spinner, false);
        cueInstance.name = "Preview_" + cue.Asset;
        CuePattern.Apply(cueInstance, cue, pattern);
        foreach (Transform t in cueInstance.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PreviewLayer;
        foreach (Renderer r in cueInstance.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        Frame();
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        RenderPipelineManager.endCameraRendering += OnEndCamera;
        if (shown != null) Show(shown, shownPattern);
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        RenderPipelineManager.endCameraRendering -= OnEndCamera;
        lights.Clear();
        if (rig != null) Kill(rig.gameObject);
        rig = null; spinner = null; cueInstance = null; previewCamera = null;
        if (image != null) image.texture = null;
        if (texture != null)
        {
            texture.Release();
            Kill(texture);
            texture = null;
        }
    }

    void OnBeginCamera(ScriptableRenderContext context, Camera cam) => SetLights(cam == previewCamera);
    void OnEndCamera(ScriptableRenderContext context, Camera cam) => SetLights(false);

    void SetLights(bool on)
    {
        foreach (Light light in lights) if (light != null) light.enabled = on;
    }

    static void Kill(Object o)
    {
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }

    void Update()
    {
        if (spinner == null) return;
        angle = (angle + degreesPerSecond * Time.unscaledDeltaTime) % 360f;
        spinner.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    void EnsureRig()
    {
        if (rig != null) return;
        image = GetComponent<RawImage>();
        texture = new RenderTexture(textureSize.x, textureSize.y, 24, RenderTextureFormat.ARGB32)
        {
            name = "CuePreview3D",
            antiAliasing = 4,
        };
        image.texture = texture;

        rig = new GameObject("CuePreview3D_Rig").transform;
        rig.position = Origin;
        // Cây nằm theo +Z (gốc prefab ở đầu cơ); xoay quanh trục Z là xoay quanh trục dọc của cây.
        spinner = new GameObject("Spinner").transform;
        spinner.SetParent(rig, false);

        var camGO = new GameObject("Camera");
        camGO.transform.SetParent(rig, false);
        previewCamera = camGO.AddComponent<Camera>();
        previewCamera.orthographic = true;
        previewCamera.cullingMask = 1 << PreviewLayer;
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = Color.clear;
        previewCamera.allowHDR = false;
        previewCamera.allowMSAA = true;
        previewCamera.nearClipPlane = 0.5f;
        previewCamera.farClipPlane = 4f;
        previewCamera.targetTexture = texture;

        AddLight("Key", 1.3f, Quaternion.Euler(40f, -70f, 0f));
        AddLight("Fill", 0.5f, Quaternion.Euler(-25f, -120f, 0f));
    }

    void AddLight(string name, float intensity, Quaternion rotation)
    {
        var go = new GameObject(name);
        go.transform.SetParent(rig, false);
        go.transform.rotation = rotation;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.cullingMask = 1 << PreviewLayer;
        light.shadows = LightShadows.None;
        light.enabled = false;
        lights.Add(light);
    }

    /// <summary>Camera bên +X nhìn sang −X: đầu cơ (+Z) bên phải. Khung vừa chiều dài cây.</summary>
    void Frame()
    {
        Bounds bounds = default;
        bool any = false;
        foreach (Renderer r in cueInstance.GetComponentsInChildren<Renderer>())
        {
            if (!any) { bounds = r.bounds; any = true; }
            else bounds.Encapsulate(r.bounds);
        }
        if (!any) return;
        float aspect = (float)textureSize.x / textureSize.y;
        previewCamera.orthographicSize = bounds.size.z * 1.02f / aspect / 2f;
        Vector3 center = new Vector3(rig.position.x, rig.position.y, bounds.center.z);
        previewCamera.transform.SetPositionAndRotation(center + Vector3.right * 2f, Quaternion.LookRotation(Vector3.left, Vector3.up));
    }
}
