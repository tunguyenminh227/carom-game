using UnityEngine;
using UnityEngine.UI;

/// <summary>Nút bật/tắt hình đồng xu: tắt thì đổi icon và làm tối cả đồng xu.</summary>
[RequireComponent(typeof(Toggle))]
public class CoinToggleVisual : MonoBehaviour
{
    [SerializeField] Image coin;
    [SerializeField] Image icon;
    [SerializeField] Sprite onIcon;
    [SerializeField] Sprite offIcon;
    [SerializeField] Color iconColor = Color.white;
    [SerializeField] Color offTint = new Color(0.5f, 0.5f, 0.5f, 1f);

    Toggle toggle;

    void Awake()
    {
        toggle = GetComponent<Toggle>();
        toggle.onValueChanged.AddListener(Show);
    }

    void OnEnable() => Show(toggle.isOn);

    void OnDestroy()
    {
        if (toggle != null) toggle.onValueChanged.RemoveListener(Show);
    }

    void Show(bool on)
    {
        if (coin != null) coin.color = on ? Color.white : offTint;
        if (icon == null) return;
        icon.sprite = on ? onIcon : offIcon;
        icon.color = on ? iconColor : iconColor * offTint;
    }
}
