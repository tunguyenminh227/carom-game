using UnityEngine;
using UnityEngine.UI;

/// <summary>Hình trên nút đổi góc camera: vẽ góc sẽ chuyển tới khi bấm.</summary>
public class CameraViewButton : MonoBehaviour
{
    [SerializeField] ShotCamera shotCamera;
    [SerializeField] Image icon;
    [SerializeField] Sprite topIcon, tiltedIcon;

    void Update()
    {
        Sprite next = shotCamera.TopDown ? tiltedIcon : topIcon;
        if (icon.sprite != next) icon.sprite = next;
    }
}
