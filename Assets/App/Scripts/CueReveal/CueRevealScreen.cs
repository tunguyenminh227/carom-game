using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Cảnh mở hộp cơ (task 65), theo prototype docs/menu-ui/prototype/mo-co. Gọi qua <see cref="CueReveal.Show"/>.
///
/// Hộp rơi vào, bật hai khoá, mở nắp, camera lướt sát thân cơ rồi lùi ra, chùm sáng bùng sau lưng, hiện tên và hai
/// nút. Mọi thứ là hàm của một biến thời gian <see cref="time"/>, nên bỏ qua chỉ là nhảy <see cref="time"/>.
///
/// Cảnh 3D đặt xa scene và có camera riêng vẽ thẳng ra màn hình. Trong lúc đó tắt camera và đèn directional của
/// scene: phòng phía sau bị che kín nên không vẽ cho đỡ nặng, và đèn phòng khỏi chiếu vào cây. Tắt luôn mọi Canvas khác,
/// vì UI overlay luôn nằm trên thứ camera vẽ. Đóng thì bật lại.
///
/// Diễn xong thì vuốt để xem cây: ngang đưa qua lại, dọc lăn quanh thân. Xoay cây chứ không xoay camera, để đèn và
/// chùm sáng luôn đúng chỗ.
/// </summary>
public class CueRevealScreen : MonoBehaviour
{
    /// <summary>Màu và nhịp của một bậc. Bậc cao hơn thì lướt lâu hơn, sáng hơn, nhiều bụi hơn.</summary>
    [Serializable]
    public struct Look
    {
        public CueCatalog.Rarity rarity;
        [Tooltip("Nền và chữ của viên bậc, trùng màn Cây cơ")]
        public Color pill, pillText;
        [Tooltip("Màu chùm sáng")]
        public Color glow;
        public Color backdrop;
        [Tooltip("Khung kim loại của hộp")]
        public Color metal;
        [Tooltip("Giây lướt sát thân cơ và giây lùi ra")]
        public float zoom, pull;
        public float rays;
        public int dust, embers, burst;
        [Tooltip("Loé trắng cả màn lúc hiện cây")]
        public float flash;
    }

    const float Veil = 0.35f, CaseStart = 0.21f, CaseTime = 2.1f, TextTime = 0.4f;
    const float EquippedHold = 0.75f, CloseTime = 0.25f;
    const float HalfCue = 0.7f;
    const float LidOpenDegrees = 111.7f, LatchOpenDegrees = 120f;
    static readonly Vector3 Far = new Vector3(0f, -2000f, 0f);

    static readonly int ColorId = Shader.PropertyToID("_Color"), PaleId = Shader.PropertyToID("_Pale"), BaseColorId = Shader.PropertyToID("_BaseColor"),
        BackdropId = Shader.PropertyToID("_Backdrop"), CenterId = Shader.PropertyToID("_Center"), LevelId = Shader.PropertyToID("_Level"),
        ReachId = Shader.PropertyToID("_Reach"), CoreId = Shader.PropertyToID("_Core"), GlowId = Shader.PropertyToID("_Glow"),
        ClockId = Shader.PropertyToID("_Clock"), BurstId = Shader.PropertyToID("_Burst"), FadeId = Shader.PropertyToID("_Fade"), CanvasId = Shader.PropertyToID("_Canvas"),
        LensId = Shader.PropertyToID("_Lens");

    [SerializeField] Look[] looks;

    [Header("Cảnh 3D")]
    [SerializeField] Transform rig;
    [SerializeField] Camera view;
    [Tooltip("Nghiêng theo tỉ lệ màn hình, xoay chéo, rồi tới trục dọc của cây")]
    [SerializeField] Transform tilt, yaw, spin;
    [SerializeField] Transform caseRoot, lid, latchLeft, latchRight;
    [SerializeField] Renderer[] caseRenderers;
    [SerializeField] Material caseMetal;
    [SerializeField] Renderer rays, sparks, beam, seam;
    [SerializeField] Light rim, sweep;

    [Header("Giao diện")]
    [SerializeField] RectTransform canvasRect;
    [SerializeField] RectTransform safeArea;
    [SerializeField] Image fade, flash;
    [SerializeField] CanvasGroup scrim, info, buttons, hint;
    [SerializeField] Image pill;
    [SerializeField] TextMeshProUGUI pillText, patternText, nameText, descriptionText, hintText, useText, laterText;
    [SerializeField] Button tapArea, useButton, laterButton;

    CueCatalog.Cue cue;
    int pattern;
    Look look;
    Action closed;
    float time, closing = -1f, cut, angle = -34f;
    bool used, sceneHidden, hintAtTop;
    CueRevealDrag drag;
    /// <summary>Độ người chơi đã đưa cây qua lại quanh trục đứng. Lăn quanh thân thì cộng vào <see cref="angle"/>.</summary>
    float swing;
    /// <summary>Tốc độ còn trôi sau khi thả tay (độ/giây): x đưa qua lại, y lăn quanh thân.</summary>
    Vector2 dragSpeed;
    bool orbited;
    float slope;
    /// <summary>Khoảng cách từ camera tới đầu gần nhất của cây lúc diễn xong. Vuốt thì không lại gần hơn.</summary>
    float nearest;
    Vector4 lightCenter, boxCenter;
    Vector3 restPosition;
    Vector2 fitted;
    Rect fittedSafe;
    RectTransform infoRect, buttonsRect;
    Vector2 infoHome, buttonsHome;
    Material raysMaterial, sparksMaterial, beamMaterial, seamMaterial, metalMaterial;
    Mesh sparksMesh;
    readonly List<Behaviour> turnedOff = new List<Behaviour>();

    // Các mốc trên trục thời gian.
    static float FlyStart => Veil + CaseTime;
    float TextStart => FlyStart + look.zoom + look.pull;
    float HitTime => FlyStart + look.zoom + look.pull * 0.62f;
    float EndTime => TextStart + TextTime;

    void Awake()
    {
        rig.position = Far;
        rig.gameObject.SetActive(false); // đèn của cảnh này không được chiếu vào phòng trước khi phòng bị che
        infoRect = (RectTransform)info.transform;
        buttonsRect = (RectTransform)buttons.transform;
        infoHome = infoRect.anchoredPosition;
        buttonsHome = buttonsRect.anchoredPosition;
        tapArea.onClick.AddListener(Skip);
        drag = tapArea.gameObject.AddComponent<CueRevealDrag>();
        drag.Dragged += OnDragged;
        useButton.onClick.AddListener(Use);
        laterButton.onClick.AddListener(Later);
        UiText.Changed += SetTexts;
    }

    public void Play(CueCatalog.Cue shownCue, int shownPattern, float delay, Action onClosed)
    {
        cue = shownCue;
        pattern = shownPattern;
        closed = onClosed;
        look = LookOf(cue.Rarity);
        time = -delay;
        LoadCue();
        Tint();
        SetTexts();
        Tick(0f);
    }

    Look LookOf(CueCatalog.Rarity rarity)
    {
        foreach (Look l in looks) if (l.rarity == rarity) return l;
        return looks[0];
    }

    void LoadCue()
    {
        GameObject prefab = CueCatalog.LoadPrefab(cue);
        if (prefab == null) return;
        // Gốc prefab ở đầu cơ và cơ chỉ theo +Z; trong cảnh này đầu cơ ở +X.
        GameObject model = Instantiate(prefab, spin, false);
        CuePattern.Apply(model, cue, pattern);
        model.transform.localPosition = new Vector3(HalfCue, 0f, 0f);
        model.transform.localRotation = Quaternion.LookRotation(Vector3.right);
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CuePreview3D.PreviewLayer;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    void Tint()
    {
        raysMaterial = rays.material;
        sparksMaterial = sparks.material;
        beamMaterial = beam.material;
        seamMaterial = seam.material;
        raysMaterial.SetColor(ColorId, look.glow);
        raysMaterial.SetColor(BackdropId, look.backdrop);
        sparksMaterial.SetColor(ColorId, look.glow);
        sparksMaterial.SetColor(PaleId, Color.Lerp(look.glow, Color.white, 0.75f));
        beamMaterial.SetColor(ColorId, look.glow);
        seamMaterial.SetColor(ColorId, Color.Lerp(look.glow, Color.white, 0.35f));
        rim.color = look.glow;
        sweep.color = Color.Lerp(look.glow, Color.white, 0.45f);

        metalMaterial = new Material(caseMetal);
        metalMaterial.SetColor(BaseColorId, look.metal);
        foreach (Renderer r in caseRenderers)
        {
            Material[] materials = r.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) if (materials[i] == caseMetal) materials[i] = metalMaterial;
            r.sharedMaterials = materials;
        }

        pill.color = look.pill;
        pillText.color = look.pillText;
        sparksMesh = BuildSparks();
        sparks.GetComponent<MeshFilter>().sharedMesh = sparksMesh;
    }

    Mesh BuildSparks()
    {
        int count = look.dust + look.embers + look.burst;
        var corners = new List<Vector3>(count * 4);
        var a = new List<Vector4>(count * 4);
        var b = new List<Vector4>(count * 4);
        var triangles = new List<int>(count * 6);
        float R(float min, float max) => UnityEngine.Random.Range(min, max);
        for (int i = 0; i < count; i++)
        {
            Vector4 first, second;
            if (i < look.dust)
            {
                first = new Vector4(0f, R(0f, 1f), R(0f, 1f), R(3f, 8f));
                second = new Vector4(R(0.01f, 0.03f), R(0f, 6f), 1f, 0f);
            }
            else if (i < look.dust + look.embers)
            {
                first = new Vector4(1f, R(0f, 1f), R(0f, 1f), R(3f, 10f));
                second = new Vector4(R(0.10f, 0.28f), R(0f, 6f), 1f, 0f);
            }
            else
            {
                first = new Vector4(2f, R(0f, 6.283f), R(220f, 1500f), R(2f, 9f) * (R(0f, 1f) < 0.12f ? 2f : 1f));
                second = new Vector4(R(1.3f, 3.4f), R(0f, 6f), R(0.3f, 1f), 0f);
            }
            int v = corners.Count;
            corners.Add(new Vector3(-1f, -1f)); corners.Add(new Vector3(-1f, 1f)); corners.Add(new Vector3(1f, 1f)); corners.Add(new Vector3(1f, -1f));
            for (int k = 0; k < 4; k++) { a.Add(first); b.Add(second); }
            triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2); triangles.Add(v); triangles.Add(v + 2); triangles.Add(v + 3);
        }
        var mesh = new Mesh { name = "CueRevealSparks" };
        mesh.SetVertices(corners);
        mesh.SetUVs(0, a);
        mesh.SetUVs(1, b);
        mesh.SetTriangles(triangles, 0);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f); // chỗ đứng do shader tính, đừng để camera bỏ qua
        return mesh;
    }

    void SetTexts()
    {
        if (cue == null) return;
        nameText.text = cue.Name;
        descriptionText.text = cue.Description;
        pillText.text = CueCatalog.RarityLabel(cue.Rarity);
        pill.rectTransform.sizeDelta = new Vector2(pillText.GetPreferredValues(pillText.text).x + 72f, pill.rectTransform.sizeDelta.y);
        patternText.text = pattern == 0 ? "" : "Pattern " + CuePattern.Label(pattern);
        useText.text = used ? UiText.Pick("Equipped", "Đang dùng") : UiText.Pick("Use now", "Dùng ngay");
        laterText.text = UiText.Pick("Later", "Để sau");
        hintText.text = hintAtTop ? UiText.Pick("Drag to rotate", "Vuốt để xoay cây") : UiText.Pick("Tap to skip", "Chạm để bỏ qua");
    }

    // ---------------------------------------------------------------- nút

    void Skip()
    {
        if (time < 0.15f || time >= TextStart || closing >= 0f) return;
        time = Mathf.Max(HitTime, TextStart - 0.25f);
        cut = 1f;
    }

    void Use()
    {
        if (time < EndTime || closing >= 0f) return;
        CueCatalog.Equip(cue, pattern);
        used = true;
        closing = 0f;
        SetTexts();
        laterButton.gameObject.SetActive(false);
    }

    void Later()
    {
        if (time < EndTime || closing >= 0f) return;
        closing = 0f;
    }

    void Update()
    {
        // Nút quay lại của Android (Esc trong Editor): đang diễn thì bỏ qua, diễn xong thì như "Để sau".
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (time < TextStart) Skip();
            else Later();
        }
        Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
    }

    // ---------------------------------------------------------------- vuốt để xoay

    const float SwingPerScreen = 120f, RollPerScreen = 300f;

    // 0 là góc lúc diễn xong, 47 là cây nằm ngang hẳn, -43 là đuôi cơ chĩa thẳng vào camera. Chĩa vào camera thì cả cây
    // co lại thành một mẩu, rất xấu, nên chặn từ xa ở cả hai đầu.
    const float MinSwing = -12f, MaxSwing = 80f, SoftEdge = 12f;

    void OnDragged(Vector2 delta)
    {
        if (time < TextStart || closing >= 0f) return;
        Vector2 turn = new Vector2(-delta.x * SwingPerScreen, delta.y * RollPerScreen);
        Turn(turn);
        Vector2 speed = Vector2.ClampMagnitude(turn / Mathf.Max(Time.unscaledDeltaTime, 0.004f), 300f); // vuốt mạnh cũng không quay tít
        dragSpeed = Vector2.Lerp(dragSpeed, speed, 0.5f);
        orbited = true;
    }

    /// <summary>Càng gần giới hạn thì đưa qua lại càng nặng tay, thay vì khựng lại.</summary>
    void Turn(Vector2 turn)
    {
        float room = turn.x < 0f ? swing - MinSwing : MaxSwing - swing;
        swing = Mathf.Clamp(swing + turn.x * Mathf.Clamp01(room / SoftEdge), MinSwing, MaxSwing);
        angle = (angle + turn.y) % 360f;
    }

    void Orbit(float dt)
    {
        if (!orbited) return;
        if (drag.IsHeld) dragSpeed *= Mathf.Exp(-dt * 12f); // giữ yên rồi thả thì không trôi
        else
        {
            Turn(dragSpeed * dt);
            dragSpeed *= Mathf.Exp(-dt * 4f);
        }
        Frame();
    }

    // ---------------------------------------------------------------- diễn

    void Tick(float dt)
    {
        time += dt;
        cut = Mathf.Max(0f, cut - dt * 4f);
        // Đang đóng thì Close đã trả lại phòng, đừng ẩn lại.
        if (time >= 0.15f && !sceneHidden && closing < 0f) HideScene();

        var size = canvasRect.rect.size;
        if (size != fitted || Screen.safeArea != fittedSafe) Fit(size);
        Orbit(dt);
        PoseScene(dt);
        PoseUi();
        if (closing >= 0f) Close(dt);
    }

    static float Ease(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * x * (x * (x * 6f - 15f) + 10f);
    }

    static float EaseOut(float x)
    {
        x = 1f - Mathf.Clamp01(x);
        return 1f - x * x * x;
    }

    /// <summary>Sáng bùng nhanh, giữ <paramref name="hold"/> giây, rồi dịu xuống mức <paramref name="rest"/>.</summary>
    static float Pulse(float h, float hold, float rest) =>
        h < 0f ? 0f : EaseOut(h / 0.28f) * (rest + (1f - rest) * (1f - Ease((h - hold) / 1.1f)));

    /// <summary>Điểm trong khung của cây: X dọc cây (đầu cơ +), Y lên, Z về phía người xem.</summary>
    Vector3 Local(float x, float y, float towardViewer) => yaw.TransformPoint(new Vector3(x, y, -towardViewer));

    void PoseScene(float dt)
    {
        float t = time, start = FlyStart;
        if (t > start - 0.35f && !(orbited && drag.IsHeld)) angle = (angle - dt * (t > TextStart ? 30f : 63f)) % 360f;
        spin.localRotation = Quaternion.Euler(angle, 0f, 0f);
        spin.gameObject.SetActive(t > CaseStart + 1.1f); // hộp còn đóng thì chưa cần vẽ cây

        // Lướt sát từ đuôi cơ tới khớp nối rồi lùi ra cho thấy cả cây.
        float slide = look.zoom > 0f ? Ease((t - start + 0.17f) / (look.zoom + 0.17f)) : 1f;
        float back = look.zoom > 0f ? Ease((t - start - look.zoom) / look.pull) : Ease((t - start + 0.25f) / (look.pull + 0.2f));
        float along = -HalfCue + slide * 0.56f;
        Vector3 from = look.zoom > 0f ? Local(along - 0.10f, 0.055f, 0.21f) : Local(-0.35f, 0.25f, 1.2f);
        Vector3 to = look.zoom > 0f ? Local(along + 0.03f, 0f, 0f) : Local(-0.05f, 0f, 0f);
        Vector3 position = Vector3.Lerp(from, rig.position + restPosition, back);
        Quaternion rotation = Quaternion.Slerp(Quaternion.LookRotation(to - from, Vector3.up), Quaternion.identity, back);

        // Đoạn hộp: camera nhìn từ trên xuống, rồi lao vào cây còn hộp tụt xuống.
        float dive = Ease((t - start + 0.2f) / 0.6f), open = 0f;
        caseRoot.gameObject.SetActive(dive < 1f);
        if (dive < 1f)
        {
            open = PoseCase(t - CaseStart);
            float distance = 1.6f * Mathf.Max(1f, 2.1f / view.aspect) - open * 0.1f;
            Vector3 above = new Vector3(-0.33f, 0.62f, 1f).normalized * distance;
            from = Local(above.x, above.y, above.z);
            to = Local(-0.05f, 0.02f + open * 0.03f, 0f);
            Quaternion down = Quaternion.LookRotation(to - from, yaw.up);
            position = Vector3.Lerp(from, position, dive);
            rotation = Quaternion.Slerp(down, rotation, dive);
            caseRoot.localPosition += Vector3.down * (dive * dive * 1.2f);
        }
        view.transform.SetPositionAndRotation(position, rotation);

        // Vệt sáng chạy dọc cây: lúc lướt thì đi cùng camera, sau đó lặp lại chậm.
        float loop = Mathf.Repeat(t - TextStart, 4.5f) / 1.3f;
        if (dive < 1f) PlaceSweep(-0.1f, 0.14f, 0.08f, open * 0.35f);
        else if (t < TextStart) PlaceSweep(along + 0.08f, 0.09f, 0.10f, 0.35f);
        else PlaceSweep(-0.8f + loop * 1.6f, 0.09f, 0.10f, look.zoom > 0f && loop < 1f ? 0.5f * Mathf.Sin(loop * Mathf.PI) : 0f);

        PoseLight(t, open, dive);
    }

    void PlaceSweep(float x, float y, float towardViewer, float strength)
    {
        sweep.transform.localPosition = new Vector3(x, y, -towardViewer);
        sweep.intensity = strength * 0.4f;
        sweep.enabled = strength > 0.001f;
    }

    /// <summary>Hộp rơi vào, rung, bật hai khoá, mở nắp. Trả về nắp đã mở bao nhiêu (0..1).</summary>
    float PoseCase(float t)
    {
        float drop = 1f - EaseOut(t / 0.42f);
        float shake = t > 0.5f && t < 1.15f ? Mathf.Sin(t * 62f) * 0.0035f * Mathf.Clamp01((t - 0.5f) / 0.3f) : 0f;
        float bounce = t > 0.42f && t < 0.62f ? Mathf.Sin((t - 0.42f) / 0.2f * Mathf.PI) * 0.012f : 0f;
        caseRoot.localPosition = new Vector3(0f, drop * 0.45f + bounce, 0f);
        caseRoot.localRotation = Quaternion.Euler(shake * 1.5f * Mathf.Rad2Deg, 0f, shake * 0.7f * Mathf.Rad2Deg);
        latchLeft.localRotation = Quaternion.Euler(-LatchOpenDegrees * EaseOut((t - 0.85f) / 0.16f), 0f, 0f);
        latchRight.localRotation = Quaternion.Euler(-LatchOpenDegrees * EaseOut((t - 1.01f) / 0.16f), 0f, 0f);
        float open = Ease((t - 1.15f) / 0.75f);
        lid.localRotation = Quaternion.Euler(LidOpenDegrees * open, 0f, 0f);

        float height = 0.42f * (0.4f + open * 0.8f);
        beam.transform.localScale = new Vector3(1.45f, height, 1f);
        beam.transform.localPosition = new Vector3(0f, height / 2f, 0.02f);
        beamMaterial.SetFloat(LevelId, Mathf.Sin(Mathf.Clamp01((t - 1.15f) / 1.1f) * Mathf.PI) * (look.zoom > 0f ? 0.42f : 0.25f));
        seamMaterial.SetFloat(LevelId, Mathf.Clamp01((t - 0.5f) / 0.5f) * (1f - Mathf.Clamp01((t - 1.2f) / 0.2f)));
        return open;
    }

    static Vector4 LightCenter(Vector2 p) => new Vector4(Mathf.Clamp(p.x, 0.36f, 0.64f), Mathf.Clamp(p.y, 0.4f, 0.78f));

    /// <summary>Chùm sáng bùng lần một khi nắp mở, lần hai khi thấy cả cây.</summary>
    void PoseLight(float t, float open, float dive)
    {
        float sinceLid = t - CaseStart - 1.2f, sinceHit = t - HitTime;
        // Tâm sáng không bám theo camera đang lướt, nếu không nó trượt xuống đúng lúc bùng sáng. Trước là chỗ cái hộp, sau là
        // chỗ cây lúc đã lùi ra xong, chỉ chuyển trong đoạn lao vào cây.
        Matrix4x4 projection = view.projectionMatrix;
        if (dive <= 0f) boxCenter = LightCenter(view.WorldToViewportPoint(yaw.position));
        if (!orbited) // xoay cây thì chùm sáng đứng yên
        {
            Vector3 p = yaw.TransformPoint(new Vector3(-0.3f, 0f, 0f)) - (rig.position + restPosition);
            Vector4 rest = LightCenter(new Vector2(p.x / p.z * projection.m00, p.y / p.z * projection.m11) * 0.5f + Vector2.one * 0.5f);
            lightCenter = Vector4.Lerp(boxCenter, rest, dive);
        }
        Vector4 center = lightCenter;
        float first = Pulse(sinceLid, 0.45f, 0.3f) * (1f - Ease((sinceHit + 0.15f) / 0.15f));
        float second = Pulse(sinceHit, 0.7f, 0.42f);
        float shown = Mathf.Clamp01(t / Veil);

        var lens = new Vector4(1f / projection.m00, 1f / projection.m11);
        raysMaterial.SetVector(LensId, lens);
        sparksMaterial.SetVector(LensId, lens);

        raysMaterial.SetVector(CenterId, center);
        raysMaterial.SetFloat(ClockId, Mathf.Max(0f, t));
        raysMaterial.SetFloat(LevelId, look.rays * Mathf.Max(first, second));
        raysMaterial.SetFloat(ReachId, 2.2f * EaseOut(Mathf.Max(sinceHit > 0f ? sinceHit : sinceLid, 0f) / 0.75f));
        raysMaterial.SetFloat(CoreId, sinceHit > 0f ? 0.45f + 0.55f * (1f - Ease((sinceHit - 0.7f) / 1.1f)) : 1f - 0.75f * Ease((t - FlyStart + 0.2f) / 0.5f));
        raysMaterial.SetFloat(GlowId, shown * (0.14f + 0.12f * EaseOut(sinceHit / 0.5f) + 0.15f * open * (1f - dive)));

        sparksMaterial.SetVector(CenterId, center);
        sparksMaterial.SetVector(CanvasId, fitted);
        sparksMaterial.SetFloat(ClockId, Mathf.Max(0f, t));
        sparksMaterial.SetFloat(BurstId, sinceHit > 0f ? sinceHit : t < FlyStart + 0.3f ? sinceLid : -1f);
        sparksMaterial.SetFloat(FadeId, shown);
    }

    void PoseUi()
    {
        float t = time;
        SetAlpha(fade, t < 0.15f ? Mathf.Clamp01(t / 0.15f) : 1f - Mathf.Clamp01((t - 0.15f) / 0.25f));
        float sinceHit = t - HitTime;
        SetAlpha(flash, Mathf.Max(look.flash > 0f && sinceHit > 0f ? look.flash * Mathf.Exp(-sinceHit * 7f) : 0f, cut * 0.5f));
        scrim.alpha = EaseOut((t - TextStart + 0.3f) / 0.4f);

        float n = EaseOut((t - TextStart) / TextTime);
        info.alpha = buttons.alpha = n;
        infoRect.anchoredPosition = infoHome + Vector2.down * ((1f - n) * 30f);
        buttonsRect.anchoredPosition = buttonsHome + Vector2.down * ((1f - n) * 70f);
        buttons.interactable = buttons.blocksRaycasts = t >= EndTime;
        if (t < TextStart) hint.alpha = Mathf.Clamp01((t - 0.6f) / 0.3f) * 0.85f;
        else
        {
            if (!hintAtTop) MoveHintToTop();
            hint.alpha = orbited ? Mathf.MoveTowards(hint.alpha, 0f, Time.unscaledDeltaTime * 3f) : n * 0.7f;
        }
    }

    /// <summary>Diễn xong thì đáy màn là tên và nút, nên lời nhắc vuốt lên mép trên.</summary>
    void MoveHintToTop()
    {
        hintAtTop = true;
        var rect = (RectTransform)hint.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -16f);
        SetTexts();
    }

    static void SetAlpha(Image image, float alpha)
    {
        Color c = image.color;
        c.a = alpha;
        image.color = c;
        image.enabled = alpha > 0.001f;
    }

    /// <summary>Tính lại khung khi đổi cỡ màn hình.</summary>
    void Fit(Vector2 size)
    {
        fitted = size;
        fittedSafe = Screen.safeArea;
        FreeArea(out float x0, out float x1, out float y0, out float y1);
        slope = Mathf.Min(0.34f, Mathf.Atan((y1 - y0) * size.y * 0.72f / ((x1 - x0) * size.x))) * Mathf.Rad2Deg;
        float current = swing;
        swing = nearest = 0f;
        nearest = Frame();
        swing = current;
        Frame();
    }

    /// <summary>Khoảng trống phía trên chữ dành cho cây, tính theo -1..1 của màn hình.</summary>
    void FreeArea(out float x0, out float x1, out float y0, out float y1)
    {
        float w = fitted.x, h = fitted.y;
        // Lề lấy theo neo mà SafeArea vừa đặt.
        float left = safeArea.anchorMin.x * w + 20f, right = (1f - safeArea.anchorMax.x) * w + 20f;
        x0 = left / w * 2f - 1f;
        x1 = 1f - right / w * 2f;
        y1 = 1f - 110f / h * 2f;
        y0 = 1f - (h - 470f) / h * 2f;
    }

    /// <summary>Đặt camera sao cho cả cây nằm gọn trong khoảng trống, máy nào và xoay hướng nào cũng vậy. Trả về khoảng
    /// cách từ camera tới đầu cây gần nhất.</summary>
    float Frame()
    {
        tilt.localRotation = Quaternion.AngleAxis(swing, Vector3.up) * Quaternion.Euler(0f, 0f, slope);
        FreeArea(out float x0, out float x1, out float y0, out float y1);
        Vector3 a = yaw.TransformPoint(new Vector3(-HalfCue, 0f, 0f)) - rig.position;
        Vector3 b = yaw.TransformPoint(new Vector3(HalfCue, 0f, 0f)) - rig.position;
        float ty = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad / 2f), tx = ty * fitted.x / fitted.y;
        float d = 3f, x = 0f, y = 0f;
        for (int i = 0; i < 60; i++)
        {
            float ax = (a.x - x) / ((d + a.z) * tx), ay = (a.y - y) / ((d + a.z) * ty);
            float bx = (b.x - x) / ((d + b.z) * tx), by = (b.y - y) / ((d + b.z) * ty);
            d *= 1f + 0.5f * (Mathf.Max(Mathf.Abs(bx - ax) / (x1 - x0), Mathf.Abs(by - ay) / (y1 - y0)) - 1f);
            if (nearest > 0f) d = Mathf.Max(d, nearest - Mathf.Min(a.z, b.z));
            x += ((ax + bx) / 2f - (x0 + x1) / 2f) * d * tx * 0.8f;
            y += ((ay + by) / 2f - (y0 + y1) / 2f) * d * ty * 0.8f;
        }
        restPosition = new Vector3(x, y, -d);
        return d + Mathf.Min(a.z, b.z);
    }

    // ---------------------------------------------------------------- vào, ra

    void HideScene()
    {
        sceneHidden = true;
        foreach (Camera c in Camera.allCameras) if (c != view) TurnOff(c);
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.enabled && c.isRootCanvas && !c.transform.IsChildOf(transform)) TurnOff(c);
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.enabled && l.type == LightType.Directional && !l.transform.IsChildOf(transform)) TurnOff(l);
        rig.gameObject.SetActive(true);
    }

    void TurnOff(Behaviour b)
    {
        b.enabled = false;
        turnedOff.Add(b);
    }

    void ShowScene()
    {
        if (!sceneHidden) return;
        sceneHidden = false;
        if (rig != null) rig.gameObject.SetActive(false);
        foreach (Behaviour b in turnedOff) if (b != null) b.enabled = true;
        turnedOff.Clear();
    }

    /// <summary>Tối dần, trả lại phòng, sáng dần, rồi tự xoá.</summary>
    void Close(float dt)
    {
        closing += dt;
        float t = closing - (used ? EquippedHold : 0f);
        if (t <= 0f) return;
        float dark = Mathf.Clamp01(t / CloseTime);
        info.alpha = buttons.alpha = scrim.alpha = 1f - dark;
        hint.alpha *= 1f - dark;
        buttons.interactable = buttons.blocksRaycasts = false;
        SetAlpha(fade, t < CloseTime ? dark : 1f - Mathf.Clamp01((t - CloseTime) / CloseTime));
        if (t >= CloseTime) ShowScene();
        if (t < CloseTime * 2f) return;
        Action done = closed;
        closed = null;
        enabled = false;
        gameObject.SetActive(false);
        Destroy(gameObject);
        done?.Invoke();
    }

    void OnDestroy()
    {
        UiText.Changed -= SetTexts;
        ShowScene(); // đổi scene giữa chừng thì cũng trả camera
        Destroy(raysMaterial);
        Destroy(sparksMaterial);
        Destroy(beamMaterial);
        Destroy(seamMaterial);
        Destroy(metalMaterial);
        Destroy(sparksMesh);
    }

#if UNITY_EDITOR
    /// <summary>Nhảy tới giây <paramref name="t"/> và dừng ở đó, để chụp hình kiểm tra.</summary>
    public void FreezeAt(float t)
    {
        enabled = false;
        time = t;
        Tick(0f);
    }

    /// <summary>Xoay cây như người chơi vuốt, để chụp hình kiểm tra.</summary>
    public void OrbitTo(float turn, float roll)
    {
        swing = Mathf.Clamp(turn, MinSwing, MaxSwing);
        angle = roll;
        dragSpeed = Vector2.zero;
        orbited = true;
        Tick(0f);
    }

    public float FullViewTime => HitTime;
    public float DoneTime => EndTime;
#endif
}
