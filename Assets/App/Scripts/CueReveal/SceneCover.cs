using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tạm tắt phần nhìn của scene khi một màn diễn phủ kín có camera riêng (mở cơ, thăng hạng): camera khác, đèn
/// directional, và mọi Canvas khác vì UI overlay luôn nằm trên thứ camera vẽ. <see cref="Show"/> bật lại đúng những
/// thứ đã tắt.
/// </summary>
public sealed class SceneCover
{
    readonly List<Behaviour> turnedOff = new List<Behaviour>();

    public bool IsHidden { get; private set; }

    /// <param name="owner">Gốc của màn đang diễn, mọi thứ dưới nó giữ nguyên.</param>
    public void Hide(Transform owner)
    {
        if (IsHidden) return;
        IsHidden = true;
        foreach (Camera c in Camera.allCameras) if (!c.transform.IsChildOf(owner)) TurnOff(c);
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.enabled && c.isRootCanvas && !c.transform.IsChildOf(owner)) TurnOff(c);
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.enabled && l.type == LightType.Directional && !l.transform.IsChildOf(owner)) TurnOff(l);
    }

    void TurnOff(Behaviour b)
    {
        b.enabled = false;
        turnedOff.Add(b);
    }

    public void Show()
    {
        IsHidden = false;
        foreach (Behaviour b in turnedOff) if (b != null) b.enabled = true;
        turnedOff.Clear();
    }
}
