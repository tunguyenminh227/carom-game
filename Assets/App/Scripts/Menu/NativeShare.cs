using UnityEngine;

/// <summary>
/// Chia sẻ một đoạn chữ qua hộp thoại chia sẻ của hệ điều hành (task 25, nút chia sẻ ở Thế
/// ngày). Chỉ có thật trên Android; nơi khác (Editor) chỉ ghi log để xem thử nội dung.
/// </summary>
public static class NativeShare
{
    public static void Text(string text)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent");
        AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent");
        intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
        intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text);
        intent.Call<AndroidJavaObject>("setType", "text/plain");

        AndroidJavaObject chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, null);

        AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
        activity.Call("startActivity", chooser);
#else
        Debug.Log("[NativeShare] " + text);
#endif
    }
}
