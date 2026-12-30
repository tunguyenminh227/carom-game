using UnityEngine;

/// <summary>Chuyển động nhỏ của màn Ranked, chạy theo giờ thật: xoay đều, hoặc nảy một lần lúc hiện ra.</summary>
public class RankedMotion : MonoBehaviour
{
    const float PopSeconds = 0.4f;

    [Tooltip("Độ mỗi giây, 0 là không xoay")]
    [SerializeField] float spin;
    [Tooltip("Nảy mỗi khi được bật lên")]
    [SerializeField] bool popOnEnable;

    float time = PopSeconds;

    void OnEnable()
    {
        if (popOnEnable) Pop();
    }

    void OnDisable() => Finish();

    public void Pop()
    {
        time = 0f;
        Apply();
    }

    void Update()
    {
        if (spin != 0f) transform.Rotate(0f, 0f, spin * Time.unscaledDeltaTime);
        if (time >= PopSeconds) return;
        time += Time.unscaledDeltaTime;
        if (time >= PopSeconds) Finish(); else Apply();
    }

    void Apply()
    {
        float t = Mathf.Clamp01(time / PopSeconds);
        float scale = t < 0.6f ? Mathf.Lerp(0.75f, 1.06f, Mathf.Sin(t / 0.6f * Mathf.PI / 2f)) : Mathf.Lerp(1.06f, 1f, (t - 0.6f) / 0.4f);
        transform.localScale = new Vector3(scale, scale, 1f);
    }

    void Finish()
    {
        time = PopSeconds;
        transform.localScale = Vector3.one;
    }
}
