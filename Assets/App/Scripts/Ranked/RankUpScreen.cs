using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Màn thăng hạng (task 68), theo prototype docs/menu-ui/prototype/pvp mục 6: lá cờ cũ rung, loé sáng rồi tan, lá cờ mới
/// rơi vào cùng lúc chùm sáng bùng lên, rồi hiện tên bậc, điểm và cây cơ được thưởng nếu có. Chạm lần đầu bỏ qua phần
/// diễn, chạm lần nữa thì đóng.
///
/// Lên bậc phụ thì ngắn và dịu, sang hạng khác thì mạnh hơn, lên Master mạnh nhất. Màu theo hạng mới. Màn này chỉ diễn
/// lại <see cref="MatchEnd"/>, không cấp và không lưu gì, nên thoát game giữa chừng cũng không sai gì.
///
/// Như <see cref="CueRevealScreen"/>: camera riêng đặt xa scene vẽ chùm sáng và bụi sáng, phần nhìn của scene tạm tắt, và
/// mọi chuyển động là hàm của <see cref="time"/>.
/// </summary>
public class RankUpScreen : MonoBehaviour
{
    /// <summary>Màu của một hạng.</summary>
    [Serializable]
    public struct Look
    {
        [Tooltip("Tên hạng như RankLadder.TierKey")]
        public string tier;
        public Color name, glow, backdrop;
    }

    const string PrefabPath = "Ranked/RankUp";
    const float FadeIn = 0.15f, FadeOut = 0.25f;
    const float FlagRatio = 152f / 124f;
    /// <summary>Tâm vòng tròn trên lá cờ, tính từ mép trên ảnh. Chùm sáng toả ra từ đây.</summary>
    const float FlagCenter = 0.46f;
    static readonly Vector3 Far = new Vector3(0f, -2000f, 0f);

    static readonly int ColorId = Shader.PropertyToID("_Color"), PaleId = Shader.PropertyToID("_Pale"),
        BackdropId = Shader.PropertyToID("_Backdrop"), CenterId = Shader.PropertyToID("_Center"), LevelId = Shader.PropertyToID("_Level"),
        ReachId = Shader.PropertyToID("_Reach"), CoreId = Shader.PropertyToID("_Core"), GlowId = Shader.PropertyToID("_Glow"),
        ClockId = Shader.PropertyToID("_Clock"), BurstId = Shader.PropertyToID("_Burst"), FadeId = Shader.PropertyToID("_Fade"),
        CanvasId = Shader.PropertyToID("_Canvas"), LensId = Shader.PropertyToID("_Lens"), BrightnessId = Shader.PropertyToID("_Brightness");

    [SerializeField] Look[] looks;

    [Header("Ánh sáng")]
    [SerializeField] Transform rig;
    [SerializeField] Camera view;
    [SerializeField] Renderer rays, sparks;

    [Header("Giao diện, toạ độ trong khung 2400 × 1080")]
    [SerializeField] RectTransform canvasRect;
    [SerializeField] Image fade, flash;
    [SerializeField] RankBadge oldFlag, newFlag;
    [Tooltip("Vật liệu của lá cờ cũ, để loé sáng")]
    [SerializeField] Material flagMaterial;
    [Tooltip("Chữ và bóng đổ của nó")]
    [SerializeField] TextMeshProUGUI[] title, rankName;
    [SerializeField] RectTransform details;
    [SerializeField] TextMeshProUGUI ratingText, newRankText;
    [SerializeField] RectTransform arrow;
    [SerializeField] RectTransform reward;
    [SerializeField] TextMeshProUGUI rewardText;
    [SerializeField] Image rewardImage;
    [SerializeField] TextMeshProUGUI hint;
    [SerializeField] Button tapArea;

    static RankUpScreen screen;

    Action covered;
    readonly SceneCover cover = new SceneCover();
    RectTransform oldRect, newRect;
    CanvasGroup oldGroup, newGroup, titleGroup, nameGroup, detailsGroup, rewardGroup;
    Vector2 titleHome, flagHome, rewardHome;
    float flagHeight, flagTop;

    /// <summary>Giây lá cờ mới rơi xuống, giây hiện tên bậc, giây diễn xong.</summary>
    float hitTime, nameTime, endTime;
    float raysLevel, flashLevel;
    /// <summary>Giây từ lúc màn tối hẳn. <see cref="lightTime"/> đi cùng, chỉ khác khi bỏ qua: chùm sáng còn đang bùng.</summary>
    float time = -FadeIn, lightTime = -FadeIn;
    float closing = -1f, cut;
    Material raysMaterial, sparksMaterial, oldFlagMaterial;
    Mesh sparksMesh;

    public static bool IsOpen => screen != null;

    /// <param name="reward">Cây cơ vừa được thưởng, null là không có.</param>
    /// <param name="covered">Gọi đúng một lần khi màn này sắp trả lại màn phía dưới, để nó đổi sang bậc mới mà không ai
    /// thấy. Không mở được màn thì gọi luôn.</param>
    public static void Show(int ratingBefore, int ratingAfter, CueCatalog.Cue reward = null, Action covered = null)
    {
        var prefab = IsOpen ? null : Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            if (!IsOpen) Debug.LogError("Thiếu Resources/" + PrefabPath + ". Chạy Carom/Ranked/Dựng màn thăng hạng.");
            covered?.Invoke();
            return;
        }
        screen = Instantiate(prefab).GetComponent<RankUpScreen>();
        screen.name = "RankUp";
        screen.Play(ratingBefore, ratingAfter, reward, covered);
    }

    void Awake()
    {
        rig.position = Far;
        rig.gameObject.SetActive(false);
        tapArea.onClick.AddListener(OnTap);
        oldRect = (RectTransform)oldFlag.transform;
        newRect = (RectTransform)newFlag.transform;
        oldGroup = oldFlag.GetComponent<CanvasGroup>();
        newGroup = newFlag.GetComponent<CanvasGroup>();
        titleGroup = title[0].GetComponentInParent<CanvasGroup>();
        nameGroup = rankName[0].GetComponentInParent<CanvasGroup>();
        detailsGroup = details.GetComponent<CanvasGroup>();
        rewardGroup = reward.GetComponent<CanvasGroup>();
    }

    void Play(int ratingBefore, int ratingAfter, CueCatalog.Cue cue, Action onCovered)
    {
        covered = onCovered;
        int before = RankLadder.For(ratingBefore), after = RankLadder.For(ratingAfter);
        bool master = after == RankLadder.Master, newTier = RankLadder.TierKey(before) != RankLadder.TierKey(after), hasCue = cue != null;

        hitTime = newTier ? 1f : 0.7f;
        nameTime = hitTime + (newTier ? 0.75f : 0.5f);
        endTime = nameTime + (hasCue ? 1.3f : 1f);
        raysLevel = master ? 1.25f : newTier ? 1f : 0.65f;
        flashLevel = master ? 0.4f : 0f;

        oldFlag.Show(before);
        newFlag.Show(after);
        oldFlagMaterial = new Material(flagMaterial);
        foreach (Image image in oldFlag.GetComponentsInChildren<Image>(true)) image.material = oldFlagMaterial;

        Look look = LookOf(after);
        raysMaterial = rays.material;
        sparksMaterial = sparks.material;
        raysMaterial.SetColor(ColorId, look.glow);
        raysMaterial.SetColor(BackdropId, look.backdrop);
        sparksMaterial.SetColor(ColorId, look.glow);
        sparksMaterial.SetColor(PaleId, Color.white);
        sparksMesh = CueRevealScreen.BuildSparks(20, 0, master ? 200 : newTier ? 130 : 50);
        sparks.GetComponent<MeshFilter>().sharedMesh = sparksMesh;

        SetTexts(ratingAfter, before, after, newTier, cue);
        rankName[rankName.Length - 1].color = look.name;
        Arrange(newTier, hasCue);
        Pose();
    }

    Look LookOf(int rank)
    {
        foreach (Look l in looks) if (l.tier == RankLadder.TierKey(rank)) return l;
        return looks[0];
    }

    void SetTexts(int rating, int before, int after, bool newTier, CueCatalog.Cue cue)
    {
        bool master = after == RankLadder.Master;
        foreach (TextMeshProUGUI t in title)
            t.text = master ? UiText.Pick("Top rank reached", "Lên bậc cao nhất")
                : newTier ? UiText.Pick("New tier", "Lên hạng mới") : UiText.Pick("Rank up", "Lên bậc");
        foreach (TextMeshProUGUI t in rankName) t.text = RankLadder.Name(after);
        ratingText.text = UiText.Pick("Rating ", "Điểm hạng ") + RankLadder.Format(rating) + (master ? "" : " · " + RankLadder.Name(before));
        newRankText.text = master ? "" : RankLadder.Name(after);
        arrow.gameObject.SetActive(!master);
        hint.text = UiText.Pick("Tap to continue", "Chạm để tiếp tục");
        reward.gameObject.SetActive(cue != null);
        if (cue == null) return;
        rewardText.text = UiText.Pick("New cue: ", "Cây cơ mới: ") + cue.Name;
        rewardImage.sprite = CueCatalog.LoadPreview(cue);
    }

    /// <summary>Có cây cơ thưởng thì dồn lên để chừa chỗ cho tấm gỗ bên dưới.</summary>
    void Arrange(bool newTier, bool hasCue)
    {
        float width = newTier && !hasCue ? 370f : 290f, height = width * FlagRatio;
        flagTop = hasCue ? 190f : 240f;
        flagHeight = height;
        float textTop = flagTop + height + (hasCue ? 2f : 14f);

        titleHome = PlaceText(title, hasCue ? 70f : 84f, newTier ? 88f : 80f);
        PlaceText(rankName, textTop, newTier ? 116f : 96f);
        // Cờ có gốc ở giữa để phóng to quanh tâm, và dựng sẵn cao 330.
        flagHome = new Vector2(0f, -flagTop - height / 2f);
        SetTop(details, textTop + (newTier ? 146f : 118f));
        SetTop(reward, textTop + 168f);
        rewardHome = reward.anchoredPosition;

        // Căn giữa cả cụm: chữ, mũi tên, chữ. Font không có ký tự →. Ảnh mũi tên có sẵn lề, bên phải rộng hơn.
        const float gapLeft = 12f, gapRight = 4f;
        float left = ratingText.GetPreferredValues(ratingText.text).x, right = newRankText.text == "" ? 0f : newRankText.GetPreferredValues(newRankText.text).x;
        float icon = right > 0f ? arrow.sizeDelta.x + gapLeft + gapRight : 0f, x = -(left + icon + right) / 2f;
        SetLeft(ratingText.rectTransform, x, left);
        arrow.anchoredPosition = new Vector2(x + left + gapLeft + arrow.sizeDelta.x / 2f, 0f);
        SetLeft(newRankText.rectTransform, x + left + icon, right);
    }

    /// <summary>Đặt cụm chữ có bóng, trả về chỗ đứng của cụm.</summary>
    static Vector2 PlaceText(TextMeshProUGUI[] labels, float top, float size)
    {
        foreach (TextMeshProUGUI t in labels) t.fontSize = size;
        var group = (RectTransform)labels[0].transform.parent;
        group.sizeDelta = new Vector2(group.sizeDelta.x, size * 1.15f);
        group.anchoredPosition = new Vector2(0f, -top - size * 1.15f / 2f);
        return group.anchoredPosition;
    }

    static void SetTop(RectTransform rect, float top) => rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -top);

    static void SetLeft(RectTransform rect, float x, float width)
    {
        rect.sizeDelta = new Vector2(width + 2f, rect.sizeDelta.y);
        rect.anchoredPosition = new Vector2(x + rect.sizeDelta.x * rect.pivot.x, rect.anchoredPosition.y);
    }

    // ---------------------------------------------------------------- chạm

    void OnTap()
    {
        if (time < 0f || closing >= 0f) return;
        if (time >= endTime)
        {
            closing = 0f;
            return;
        }
        time = endTime;
        if (lightTime >= hitTime + 1f) return;
        lightTime = hitTime + 1f;
        cut = 0.5f;
    }

    void Update()
    {
        // Nút quay lại của Android (Esc trong Editor) như một lần chạm.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnTap();
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        time += dt;
        lightTime += dt;
        cut = Mathf.Max(0f, cut - dt * 2f);
        if (time >= 0f && !cover.IsHidden && closing < 0f)
        {
            cover.Hide(transform);
            rig.gameObject.SetActive(true);
        }
        Pose();
        if (closing >= 0f) Close(dt);
    }

    /// <summary>Tối dần, trả lại màn phía dưới, sáng dần, rồi tự xoá.</summary>
    void Close(float dt)
    {
        closing += dt;
        SetAlpha(fade, closing < FadeOut ? closing / FadeOut : 1f - Mathf.Clamp01((closing - FadeOut) / FadeOut));
        if (closing >= FadeOut) Uncover();
        if (closing >= FadeOut * 2f) Destroy(gameObject);
    }

    void Uncover()
    {
        if (cover.IsHidden)
        {
            rig.gameObject.SetActive(false);
            cover.Show();
            foreach (CanvasGroup g in new[] { oldGroup, newGroup, titleGroup, nameGroup, detailsGroup, rewardGroup }) g.gameObject.SetActive(false);
            hint.gameObject.SetActive(false);
            flash.gameObject.SetActive(false);
        }
        Action done = covered;
        covered = null;
        done?.Invoke();
    }

    void OnDestroy()
    {
        cover.Show(); // đổi scene giữa chừng thì cũng trả camera
        Destroy(raysMaterial);
        Destroy(sparksMaterial);
        Destroy(oldFlagMaterial);
        Destroy(sparksMesh);
    }

    // ---------------------------------------------------------------- diễn

    void Pose()
    {
        if (closing < 0f) SetAlpha(fade, time < 0f ? 1f + time / FadeIn : 1f - Mathf.Clamp01(time / 0.25f));
        PoseOldFlag(time / (hitTime + 0.15f));

        float drop = (time - hitTime) / 0.75f, landed = DropCurve(drop);
        newGroup.alpha = Mathf.Clamp01(landed);
        PoseFlag(newRect, new Vector2(0f, (1f - landed) * 420f), 1.1f - 0.1f * landed, 0f);

        Rise(titleGroup, titleHome, (time - 0.1f) / 0.5f);
        PoseName((time - nameTime) / 0.5f);
        detailsGroup.alpha = CueRevealScreen.EaseOut((time - nameTime - 0.3f) / 0.4f);
        Rise(rewardGroup, rewardHome, (time - nameTime - 0.5f) / 0.5f);
        hint.alpha = CueRevealScreen.EaseOut((time - endTime + 0.4f) / 0.4f);
        PoseLight();
    }

    // Lá cờ cũ: đứng yên, lắc ba nhịp và sáng dần, rồi phình ra tan mất.
    static readonly float[] OutAt = { 0f, 0.55f, 0.70f, 0.79f, 0.88f, 1f };
    static readonly float[] OutTurn = { 0f, 0f, 3f, -3f, 3f, 0f }, OutScale = { 1f, 1f, 1.05f, 1.08f, 1.05f, 1.2f }, OutBright = { 1f, 1f, 1.7f, 1.7f, 1.7f, 3f };

    void PoseOldFlag(float t)
    {
        t = Mathf.Clamp01(t);
        int i = 1;
        while (i < OutAt.Length - 1 && t > OutAt[i]) i++;
        float u = Mathf.InverseLerp(OutAt[i - 1], OutAt[i], t);
        u *= u;
        oldGroup.alpha = i == OutAt.Length - 1 ? 1f - u : 1f;
        PoseFlag(oldRect, Vector2.zero, Mathf.Lerp(OutScale[i - 1], OutScale[i], u), Mathf.Lerp(OutTurn[i - 1], OutTurn[i], u));
        oldFlagMaterial.SetFloat(BrightnessId, Mathf.Lerp(OutBright[i - 1], OutBright[i], u));
    }

    void PoseFlag(RectTransform flag, Vector2 offset, float scale, float turn)
    {
        flag.anchoredPosition = flagHome + offset;
        flag.localRotation = Quaternion.Euler(0f, 0f, turn);
        scale *= flagHeight / flag.sizeDelta.y;
        flag.localScale = new Vector3(scale, scale, 1f);
    }

    static void Rise(CanvasGroup group, Vector2 home, float t)
    {
        t = CueRevealScreen.EaseOut(t);
        group.alpha = t;
        ((RectTransform)group.transform).anchoredPosition = home + Vector2.down * ((1f - t) * 30f);
    }

    void PoseName(float t)
    {
        nameGroup.alpha = CueRevealScreen.EaseOut(t);
        float scale = t < 0.6f ? Mathf.Lerp(0.7f, 1.06f, CueRevealScreen.EaseOut(t / 0.6f)) : Mathf.Lerp(1.06f, 1f, CueRevealScreen.EaseOut((t - 0.6f) / 0.4f));
        nameGroup.transform.localScale = new Vector3(scale, scale, 1f);
    }

    /// <summary>cubic-bezier(.2, 1.5, .4, 1) của prototype: rơi quá đà một chút rồi về chỗ.</summary>
    static float DropCurve(float x)
    {
        if (x <= 0f) return 0f;
        if (x >= 1f) return 1f;
        float lo = 0f, hi = 1f, s = 0.5f;
        for (int i = 0; i < 14; i++)
        {
            s = (lo + hi) / 2f;
            if (Bezier(s, 0.2f, 0.4f) < x) lo = s; else hi = s;
        }
        return Bezier(s, 1.5f, 1f);
    }

    static float Bezier(float s, float a, float b) => 3f * (1f - s) * (1f - s) * s * a + 3f * (1f - s) * s * s * b + s * s * s;

    /// <summary>Nhịp sáng như màn mở cơ, bùng lúc lá cờ mới rơi xuống.</summary>
    void PoseLight()
    {
        Vector2 size = canvasRect.rect.size;
        float t = Mathf.Max(0f, lightTime), hit = lightTime - hitTime, shown = Mathf.Clamp01(t / 0.35f);
        // Khung 1080 nằm giữa màn, máy cao hơn thì chừa đều trên dưới.
        var center = new Vector4(0.5f, 0.5f + (540f - flagTop - flagHeight * FlagCenter) / size.y);
        Matrix4x4 projection = view.projectionMatrix;
        var lens = new Vector4(1f / projection.m00, 1f / projection.m11);

        raysMaterial.SetVector(LensId, lens);
        raysMaterial.SetVector(CenterId, center);
        raysMaterial.SetFloat(ClockId, t);
        raysMaterial.SetFloat(LevelId, raysLevel * CueRevealScreen.Pulse(hit, 0.7f, 0.42f));
        raysMaterial.SetFloat(ReachId, 2.2f * CueRevealScreen.EaseOut(hit / 0.75f));
        raysMaterial.SetFloat(CoreId, 0.45f + 0.55f * (1f - CueRevealScreen.Ease((hit - 0.7f) / 1.1f)));
        raysMaterial.SetFloat(GlowId, shown * (0.14f + 0.12f * CueRevealScreen.EaseOut(hit / 0.5f)));

        sparksMaterial.SetVector(LensId, lens);
        sparksMaterial.SetVector(CenterId, center);
        sparksMaterial.SetVector(CanvasId, size);
        sparksMaterial.SetFloat(ClockId, t);
        sparksMaterial.SetFloat(BurstId, hit > 0f ? hit : -1f);
        sparksMaterial.SetFloat(FadeId, shown);

        SetAlpha(flash, Mathf.Max(hit > 0f ? flashLevel * Mathf.Exp(-hit * 7f) : 0f, cut));
    }

    static void SetAlpha(Image image, float alpha)
    {
        Color c = image.color;
        c.a = alpha;
        image.color = c;
        image.enabled = alpha > 0.001f;
    }

#if UNITY_EDITOR
    public float DoneTime => endTime;

    /// <summary>Nhảy tới giây <paramref name="t"/> và dừng ở đó, để chụp hình kiểm tra.</summary>
    public void FreezeAt(float t)
    {
        enabled = false;
        time = lightTime = t;
        cover.Hide(transform);
        rig.gameObject.SetActive(true);
        Pose();
    }
#endif
}
