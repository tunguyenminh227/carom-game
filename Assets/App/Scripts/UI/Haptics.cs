using UnityEngine;

/// <summary>Rung nhẹ khi chạm nút. Nhờ Android rung kiểu phím ảo nên không cần quyền VIBRATE và theo đúng công tắc
/// "rung khi chạm" của máy. Nền tảng khác thì không làm gì.</summary>
public static class Haptics
{
#if UNITY_ANDROID && !UNITY_EDITOR
    const int VirtualKey = 1; // HapticFeedbackConstants.VIRTUAL_KEY
    static AndroidJavaObject activity, view;

    public static void Tap()
    {
        try
        {
            if (activity == null)
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("runOnUiThread", new AndroidJavaRunnable(Perform));
        }
        catch (AndroidJavaException e) { Debug.LogWarning("Haptics: " + e.Message); }
    }

    static void Perform()
    {
        if (view == null)
            using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                view = window.Call<AndroidJavaObject>("getDecorView");
        view.Call<bool>("performHapticFeedback", VirtualKey);
    }
#else
    public static void Tap() { }
#endif
}
