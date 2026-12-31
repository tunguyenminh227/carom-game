using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Dòng tài khoản trong Cài đặt (task 71): khách thì có nút Đăng nhập, đã đăng nhập thì có Đăng xuất và Xoá tài khoản.
/// Chỉ có ở Menu, không có khi mở Cài đặt trong trận. <see cref="SettingsPanel"/> gọi <see cref="Attach"/> lúc mở, nên
/// không sửa scene Menu.
/// </summary>
public class AccountRow : MonoBehaviour
{
    const string PrefabPath = "Account/AccountRow";
    /// <summary>Tấm đỏ dài thêm chừng này để đủ chỗ cho dòng thứ tư.</summary>
    const float ExtraHeight = 180f;

    [SerializeField] PlayerAvatar avatar;
    [SerializeField] GameObject guestIcon;
    [SerializeField] TextMeshProUGUI title, detail;
    [SerializeField] GameObject logInButton, logOutButton, deleteButton;

    TextMeshProUGUI subtitle;

    public static void Attach(RectTransform box)
    {
        if (!AccountClient.Available || SceneManager.GetActiveScene().name != SceneFlow.MenuScene) return;
        if (box.GetComponentInChildren<AccountRow>(true) != null) return;
        var prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null) return;
        box.offsetMin -= new Vector2(0f, ExtraHeight);
        var row = Instantiate(prefab, box).GetComponent<AccountRow>();
        row.name = "AccountRow";

        Transform line = box.parent.Find("Subtitle");
        if (line == null || !line.TryGetComponent(out row.subtitle)) return;
        if (line.TryGetComponent(out LocalizedText localized)) localized.enabled = false;
        row.Refresh();
    }

    void OnEnable()
    {
        AccountClient.Changed += Refresh;
        UiText.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        AccountClient.Changed -= Refresh;
        UiText.Changed -= Refresh;
    }

    void Refresh()
    {
        AccountInfo me = AccountClient.Service.Current;
        bool signedIn = me != null;
        avatar.gameObject.SetActive(signedIn);
        guestIcon.SetActive(!signedIn);
        detail.gameObject.SetActive(signedIn);
        logInButton.SetActive(!signedIn);
        logOutButton.SetActive(signedIn);
        deleteButton.SetActive(signedIn);
        title.rectTransform.anchoredPosition = new Vector2(title.rectTransform.anchoredPosition.x, signedIn ? 23f : 0f);
        if (signedIn)
        {
            avatar.Show(me.name, true);
            title.text = me.name;
            int rating = RankedClient.Service.Profile.rating;
            detail.text = RankLadder.Name(RankLadder.For(rating)) + " · " + RankLadder.Format(rating);
        }
        else title.text = UiText.Pick("Playing as guest", "Đang chơi khách");
        if (subtitle != null) subtitle.text = UiText.Pick("SOUND · LANGUAGE · ACCOUNT", "ÂM THANH · NGÔN NGỮ · TÀI KHOẢN");
    }

    void CloseSettings() => GetComponentInParent<SettingsOverlay>().Close();

    public void OnLogInClicked()
    {
        CloseSettings();
        LoginScreen.Open();
    }

    public void OnLogOutClicked() => AccountDialogs.ShowLogOut(CloseSettings);
    public void OnDeleteClicked() => AccountDialogs.ShowDelete(CloseSettings);
}
