using Carom.Shared;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hình nhỏ ở góc phải trên, chỉ hiện khi vạch ngắm chạm một bi: hai bi nhìn từ sau cơ đúng
/// lúc chạm nhau, để thấy đánh dày hay mỏng, trái hay phải. Chỉ xét đường thẳng như vạch ngắm.
/// </summary>
public class ContactPreview : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] Image targetBall;
    [Tooltip("Bi cái, nằm trước và hơi trong để thấy phần bi kia bị che")]
    [SerializeField] Image cueBall;
    [Tooltip("Xếp theo BallId: trắng, vàng, đỏ")]
    [SerializeField] Sprite[] ballSprites;

    void Awake() => Hide();

    public void Hide()
    {
        if (panel != null && panel.activeSelf) panel.SetActive(false);
    }

    /// <param name="side">Tâm bi mục tiêu lệch bao nhiêu đường kính bi so với hướng ngắm,
    /// phải là dương. 0 là chính diện, ±1 là vừa sượt qua.</param>
    public void Show(BallId cue, BallId target, float side)
    {
        if (panel == null) return;
        if (!panel.activeSelf) panel.SetActive(true);

        cueBall.sprite = ballSprites[(int)cue];
        targetBall.sprite = ballSprites[(int)target];

        // Bi nằm bên phải luôn sát mép phải, bi kia lệch sang trái.
        float shift = side * cueBall.rectTransform.rect.width;
        targetBall.rectTransform.anchoredPosition = new Vector2(Mathf.Min(shift, 0f), 0f);
        cueBall.rectTransform.anchoredPosition = new Vector2(Mathf.Min(-shift, 0f), 0f);
    }
}
