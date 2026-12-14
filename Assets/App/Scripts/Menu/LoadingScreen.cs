using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sống trong scene <c>Loading</c>: tải scene đích ở <see cref="SceneFlow.TargetScene"/> rồi
/// chuyển qua. Theo docs/menu-ui.md, mọi lần đổi giữa Menu và CaromTable đều qua màn này.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    [Tooltip("Tuỳ chọn, 0..1")]
    [SerializeField] Slider progressBar;
    [Tooltip("Giây tối thiểu hiện màn chờ, tránh chớp màn hình khi tải rất nhanh")]
    [SerializeField] float minShowSeconds = 0.3f;

    void Start()
    {
        StartCoroutine(LoadTarget());
    }

    IEnumerator LoadTarget()
    {
        string target = SceneFlow.TargetScene;
        if (string.IsNullOrEmpty(target))
        {
            Debug.LogWarning("LoadingScreen: SceneFlow.TargetScene rỗng, không biết tải scene nào.");
            yield break;
        }

        float startTime = Time.unscaledTime;
        AsyncOperation op = SceneManager.LoadSceneAsync(target);
        op.allowSceneActivation = false;

        while (op.progress < 0.9f)
        {
            if (progressBar != null) progressBar.value = Mathf.Clamp01(op.progress / 0.9f);
            yield return null;
        }

        if (progressBar != null) progressBar.value = 1f;

        float elapsed = Time.unscaledTime - startTime;
        if (elapsed < minShowSeconds) yield return new WaitForSecondsRealtime(minShowSeconds - elapsed);

        op.allowSceneActivation = true;
    }
}
