using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Một mục của segmented control: đang chọn thì hiện tấm đồng nổi và chữ sẫm, không thì chỉ còn chữ trên máng gỗ.</summary>
[RequireComponent(typeof(Toggle))]
public class SegmentToggleVisual : MonoBehaviour
{
    [SerializeField] Image tile;
    [SerializeField] TextMeshProUGUI label;
    [SerializeField] Color onTextColor = Color.black;
    [SerializeField] Color offTextColor = Color.white;

    Toggle toggle;

    void Awake()
    {
        toggle = GetComponent<Toggle>();
        toggle.onValueChanged.AddListener(Apply);
    }

    void OnEnable() => Apply(toggle.isOn);

    void Apply(bool isOn)
    {
        if (tile != null) tile.enabled = isOn;
        if (label != null) label.color = isOn ? onTextColor : offTextColor;
    }
}
