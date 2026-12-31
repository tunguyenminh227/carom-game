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

    GoldDust dust;
    Material whiteMaterial, yellowMaterial;
    Texture2D backdropTexture;
    float animStart;

    void Start()
    {
        animStart = Time.unscaledTime;
        SetupCarpet();
        SetupBackdrop();
        SetupBalls();
        if (particleLayer != null && particleCount > 0) dust = new GoldDust(particleLayer, particleCount);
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
        dust?.Dispose();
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
        LoungeBackdrop.FitCarpet(carpet, carpetTile);
    }

    void SetupBackdrop()
    {
        if (backdrop == null) return;
        backdropTexture = LoungeBackdrop.CreateTexture();
        backdrop.texture = backdropTexture;
        backdrop.color = Color.white;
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

    // ---------- Mỗi khung hình ----------

    void Animate(float t)
    {
        float off = BallOffset(t);
        if (whiteBall != null) SetX(whiteBall.rectTransform, -off);
        if (yellowBall != null) SetX(yellowBall.rectTransform, off);
        // Lăn không trượt: góc xoay bằng quãng đã đi chia bán kính. Bi vàng trơn nên không cần.
        if (whiteMaterial != null) whiteMaterial.SetFloat("_Roll", (ballRestOffset - off) / ballRadius);

        dust?.Animate(t);
    }

    static void SetX(RectTransform rect, float x)
    {
        Vector2 pos = rect.anchoredPosition;
        pos.x = x;
        rect.anchoredPosition = pos;
    }
}
