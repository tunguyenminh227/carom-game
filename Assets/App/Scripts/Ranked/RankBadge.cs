using UnityEngine;
using UnityEngine.UI;

/// <summary>Huy hiệu rank: lá cờ đung đưa nhẹ dưới thanh cơ. Không có <see cref="rod"/> thì là ảnh liền, đứng yên.</summary>
public class RankBadge : MonoBehaviour
{
    const float SwayAngle = 2.6f, SwaySeconds = 3.4f;

    [SerializeField] Image banner;
    [SerializeField] Image rod;

    public void Show(int rank)
    {
        RankArt art = RankArt.Instance;
        if (art == null || banner == null) return;
        banner.sprite = rod != null ? art.banners[rank] : art.badges[rank];
        if (rod != null) rod.sprite = art.rods[rank];
    }

    void Update()
    {
        if (rod == null) return;
        float angle = -SwayAngle * Mathf.Cos(Time.unscaledTime * 2f * Mathf.PI / SwaySeconds);
        banner.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
    }
}
