using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;
using static RankedUiBuilder;

/// <summary>
/// Dựng ba prefab của phần tài khoản (task 71) theo docs/menu-ui/prototype/login: màn đăng nhập, dòng tài khoản trong
/// Cài đặt, các hộp thoại. Đều nằm trong Resources và tự tạo lúc chạy, không đụng scene nào.
/// Menu Carom/Tài khoản/Dựng giao diện, hoặc -executeMethod AccountUiBuilder.BuildAll.
/// </summary>
public static class AccountUiBuilder
{
    const string Folder = "Assets/App/Resources/Account";
    const string GoogleLogo = "Account/T_UI_Logo_Google.png", FacebookLogo = "Account/T_UI_Logo_Facebook.png";

    static readonly Color Cream = new Color32(0xF3, 0xE3, 0xC3, 0xFF), Sub = new Color32(0xD9, 0xB9, 0x8A, 0xFF), Line2 = new Color32(0x7E, 0x66, 0x42, 0xFF);
    static readonly Color BoxFill = new Color32(0x4A, 0x18, 0x21, 0xFF), NoteFill = new Color32(0x5E, 0x21, 0x2B, 0xFF);
    static readonly Color ErrorLine = new Color32(0xC9, 0x8A, 0x78, 0xFF), ErrorFill = new Color32(0x7F, 0x18, 0x23, 0xFF);
    static readonly Color Lost = new Color32(0xFF, 0x9F, 0x8A, 0xFF), Kept = new Color32(0x8F, 0xD6, 0xA8, 0xFF);

    // Màu nút theo hướng dẫn thương hiệu của Google và Facebook.
    static readonly Color GoogleFill = Color.white, GoogleLine = new Color32(0x74, 0x77, 0x75, 0xFF), GoogleInk = new Color32(0x1F, 0x1F, 0x1F, 0xFF);
    static readonly Color FacebookBlue = new Color32(0x18, 0x77, 0xF2, 0xFF);

    [MenuItem("Carom/Tài khoản/Dựng giao diện")]
    public static void BuildAll()
    {
        Directory.CreateDirectory(Folder);
        SetUpLogos();
        SavePrefab(BuildLogin(), Folder + "/Login.prefab");
        SavePrefab(BuildRow(), Folder + "/AccountRow.prefab");
        SavePrefab(BuildDialogs(), Folder + "/AccountDialogs.prefab");
        AssetDatabase.SaveAssets();
        Debug.Log("Đã dựng giao diện tài khoản ở " + Folder);
    }

    static void SetUpLogos()
    {
        foreach (string logo in new[] { GoogleLogo, FacebookLogo })
        {
            string path = ArtRoot + "/" + logo;
            if (!File.Exists(path)) continue;
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = true; // vẽ nhỏ hơn ảnh gốc nhiều
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 256; // file gốc của Facebook rộng 2084
            importer.textureCompression = TextureImporterCompression.Uncompressed; // nén làm lem màu logo
            importer.SaveAndReimport();
        }
    }

    // ---------------------------------------------------------------- mảnh dùng chung

    /// <summary>Tấm phẳng góc bo có viền, <paramref name="corner"/> lớn hơn thì góc nhỏ hơn.</summary>
    static GameObject Box(Transform parent, string name, float x, float y, float w, float h, Color line, Color fill, float corner, out Image lineImage, out Image fillImage)
    {
        GameObject go = CreateSlicedImage(parent, name, LoadSprite("Ranked/T_UI_RoundRect.png"));
        At(go, x, y, w, h);
        lineImage = go.GetComponent<Image>();
        lineImage.color = line;
        lineImage.pixelsPerUnitMultiplier = corner;
        GameObject inner = CreateSlicedImage(go.transform, "Fill", LoadSprite("Ranked/T_UI_RoundRect.png"));
        var rect = (RectTransform)inner.transform;
        StretchFull(rect);
        rect.offsetMin = Vector2.one * 3f;
        rect.offsetMax = Vector2.one * -3f;
        fillImage = inner.GetComponent<Image>();
        fillImage.color = fill;
        fillImage.raycastTarget = false;
        fillImage.pixelsPerUnitMultiplier = corner;
        return go;
    }

    static TextMeshProUGUI Center(Transform parent, string name, string text, float y, float w, float size, Face face, Color color, bool gold = false)
    {
        TextMeshProUGUI label = Line(parent, name, text, 50, y, w - 100, size, face, color, TextAlignmentOptions.Center, gold);
        return Shrink(label, 28);
    }

    static void Spinner(Transform parent, float x, float y, float size) =>
        Spin(Recenter(Picture(parent, "Spinner", "Ranked/T_UI_Spinner.png", x, y, size, size, GoldFill).gameObject), -360f);

    static void SetColor(Object target, params (string field, Color value)[] values)
    {
        var so = new SerializedObject(target);
        foreach ((string field, Color value) in values) so.FindProperty(field).colorValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- màn đăng nhập

    static GameObject BuildLogin()
    {
        GameObject root = CreateCanvas("Login");
        root.GetComponent<Canvas>().sortingOrder = 1010; // trên cả màn logo (1000), vì logo của màn này nối tiếp logo ở đó
        var screen = root.AddComponent<LoginScreen>();

        GameObject dim = Full(root.transform, "Dim", typeof(Image), typeof(CanvasGroup)); // chặn chạm xuyên xuống Menu
        dim.GetComponent<Image>().color = new Color(8 / 255f, 4 / 255f, 5 / 255f, 0.2f);

        // Khung cắt: mép trên là chỗ form trượt ra, ngang giữa logo.
        GameObject mask = Node(Frame(root.transform), "FormMask", typeof(RectMask2D));
        At(mask, 760, 225, 880, 830);
        GameObject form = Plate(mask.transform, "Form", "Wine", 10, 0, 860, 700);
        var formGroup = form.AddComponent<CanvasGroup>();

        GameObject buttons = Node(form.transform, "Buttons");
        At(buttons, 0, 0, 860, 700);
        Transform b = buttons.transform;
        Social(b, "GoogleButton", 215, GoogleLogo, "Đăng nhập bằng " + UiTranslations.GoogleWord, GoogleLine, GoogleFill, GoogleInk, screen.OnGoogleClicked);
        Social(b, "FacebookButton", 347, FacebookLogo, "Đăng nhập bằng Facebook", FacebookBlue, FacebookBlue, Color.white, screen.OnFacebookClicked);
        ActionButton(b, "GuestButton", ButtonKind.Secondary, "Chơi khách", 46, 80, 479, 700, 112, screen.OnGuestClicked);

        // Chữ có gạch chân, vùng chạm rộng hơn chữ.
        GameObject link = Node(b, "PrivacyButton", typeof(Image), typeof(Button));
        At(link, 180, 591, 500, 104);
        link.GetComponent<Image>().color = Color.clear;
        UnityEventTools.AddPersistentListener(link.GetComponent<Button>().onClick, screen.OnPrivacyClicked);
        TextMeshProUGUI linkText = CreateTMPText(link.transform, "Label", "Chính sách quyền riêng tư", BodyFont, 32, Sub);
        StretchFull(linkText.rectTransform);
        linkText.fontStyle = FontStyles.Underline;
        linkText.raycastTarget = false;
        linkText.textWrappingMode = TextWrappingModes.NoWrap;

        GameObject message = Box(form.transform, "Message", 80, 214, 700, 80, Line2, NoteFill, 2f, out Image line, out Image fill);
        TextMeshProUGUI messageLabel = CreateTMPText(message.transform, "Label", "Login cancelled", BodyFont, 34, CreamText);
        StretchFull(messageLabel.rectTransform);
        messageLabel.rectTransform.offsetMin = new Vector2(24, 0);
        messageLabel.rectTransform.offsetMax = new Vector2(-24, 0);
        messageLabel.textWrappingMode = TextWrappingModes.NoWrap;
        FitText(messageLabel, 34, 28);

        GameObject busy = Node(form.transform, "Busy");
        At(busy, 0, 0, 860, 700);
        Spinner(busy.transform, 375, 250, 110);
        Center(busy.transform, "Title", "Đang đăng nhập…", 390, 860, 56, Face.Title, Color.white, true);
        ActionButton(busy.transform, "CancelButton", ButtonKind.Secondary, "Huỷ", 46, 190, 508, 480, 120, screen.OnCancelClicked);

        message.SetActive(false);
        busy.SetActive(false);

        Image logo = CreateImage(root.transform, "Logo", Color.white).GetComponent<Image>();
        logo.sprite = LoadSprite("Logo/T_UI_Logo_V1.png");
        logo.raycastTarget = false;
        MenuSceneBuilder.PlaceCentered(logo.rectTransform, 0f, 315f, 1240f, 696f);
        logo.rectTransform.localScale = Vector3.one * 0.56f;

        Wire(screen, ("dim", dim.GetComponent<CanvasGroup>()), ("logo", logo.rectTransform), ("form", form.transform), ("formGroup", formGroup),
            ("buttons", buttons.transform), ("busy", busy), ("message", message), ("messageLine", line), ("messageFill", fill), ("messageLabel", messageLabel));
        SetColor(screen, ("noteLine", Line2), ("noteFill", NoteFill), ("errorLine", ErrorLine), ("errorFill", ErrorFill));
        return root;
    }

    /// <summary>Nút Google, Facebook. Logo là file chính thức, giữ nguyên màu và tỉ lệ. Thiếu file thì hiện vòng nét đứt.</summary>
    static void Social(Transform parent, string name, float y, string logo, string text, Color line, Color fill, Color ink, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = Box(parent, name, 80, y, 700, 112, line, fill, 2.2f, out _, out _);
        Button button = MakePressable(go, 7f);
        // Mặt nút là lớp Fill phủ gần hết viền, nên màu lúc ấn đặt ở đó.
        button.targetGraphic = go.transform.Find("Fill").GetComponent<Image>();
        UnityEventTools.AddPersistentListener(button.onClick, onClick);
        if (File.Exists(ArtRoot + "/" + logo)) Picture(go.transform, "Logo", logo, 36, 28, 56, 56).preserveAspect = true;
        else
        {
            Image spot = Picture(go.transform, "LogoSpot", "Ranked/T_UI_DashRing.png", 34, 26, 60, 60, ink);
            TextMeshProUGUI hint = CreateTMPText(spot.transform, "Label", "logo", BodyFont, 18, ink);
            StretchFull(hint.rectTransform);
            hint.raycastTarget = false;
        }
        TextMeshProUGUI label = CreateTMPText(go.transform, "Title", text, BodyFont, 40, ink);
        StretchFull(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(110, 0);
        label.rectTransform.offsetMax = new Vector2(-42, 0);
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        FitText(label, 40, 32);
    }

    // ---------------------------------------------------------------- dòng tài khoản trong Cài đặt

    static GameObject BuildRow()
    {
        var root = new GameObject("AccountRow", typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(60, -710);
        rect.offsetMax = new Vector2(-60, -570);
        var row = root.AddComponent<AccountRow>();

        PlayerAvatar avatar = Avatar(root.transform, 0, 15, 110);
        GameObject guest = Node(root.transform, "GuestIcon");
        At(guest, 0, 15, 110, 110);
        Picture(guest.transform, "Disc", "Ranked/T_UI_Disc.png", 0, 0, 110, 110, new Color32(0x2F, 0x6B, 0x4F, 0xFF));
        Picture(guest.transform, "Ring", "Ranked/T_UI_Ring.png", 0, 0, 110, 110, new Color32(0xC9, 0x9B, 0x4F, 0xFF));
        // Hình người: đầu và vai, vai cắt theo đĩa.
        GameObject body = Node(guest.transform, "Body", typeof(Image), typeof(Mask));
        At(body, 8, 8, 94, 94);
        body.GetComponent<Image>().sprite = LoadSprite("Ranked/T_UI_Disc.png");
        body.GetComponent<Mask>().showMaskGraphic = false;
        Picture(body.transform, "Head", "Ranked/T_UI_Disc.png", 30, 17, 34, 34, GlyphCream);
        Picture(body.transform, "Shoulders", "Ranked/T_UI_Disc.png", 17, 57, 60, 60, GlyphCream);

        TextMeshProUGUI title = RowText(root.transform, "Title", "Player 4821", BodyFontBold, 36, IvoryText, 23f);
        TextMeshProUGUI detail = RowText(root.transform, "Detail", "Gold III · 1 268", BodyFont, 32, Sub, -23f);

        GameObject logIn = RowButton(root.transform, "LogInButton", ButtonKind.Primary, "Đăng nhập", 0, 480, row.OnLogInClicked);
        GameObject delete = RowButton(root.transform, "DeleteAccountButton", ButtonKind.Secondary, "Xoá tài khoản", 0, 480, row.OnDeleteClicked);
        GameObject logOut = RowButton(root.transform, "LogOutButton", ButtonKind.Secondary, "Đăng xuất", 510, 370, row.OnLogOutClicked);
        Wire(row, ("avatar", avatar), ("guestIcon", guest), ("title", title), ("detail", detail),
            ("logInButton", logIn), ("logOutButton", logOut), ("deleteButton", delete));
        return root;
    }

    static TextMeshProUGUI RowText(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, float y)
    {
        TextMeshProUGUI label = CreateTMPText(parent, name, text, font, size, color, TextAlignmentOptions.Left);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(-150f - 910f, 48f); // chừa đồng xu bên trái, hai nút bên phải
        rect.anchoredPosition = new Vector2(150f, y);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        FitText(label, size, 28);
        return label;
    }

    static GameObject RowButton(Transform parent, string name, ButtonKind kind, string title, float right, float w, UnityEngine.Events.UnityAction onClick)
    {
        Button button = CreateActionButton(parent, name, kind, title, 42, out RectTransform rect);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(w, 120);
        rect.anchoredPosition = new Vector2(-right, 0f);
        UnityEventTools.AddPersistentListener(button.onClick, onClick);
        return button.gameObject;
    }

    // ---------------------------------------------------------------- hộp thoại

    static GameObject BuildDialogs()
    {
        GameObject root = CreateCanvas("AccountDialogs");
        root.GetComponent<Canvas>().sortingOrder = 1020; // trên màn đăng nhập
        var dialogs = root.AddComponent<AccountDialogs>();

        GameObject dim = Full(root.transform, "Dim", typeof(Image));
        dim.GetComponent<Image>().color = new Color(0.03f, 0.016f, 0.02f, 0.66f);
        Transform frame = Frame(root.transform);

        GameObject offline = Dialog(frame, "Offline", 1200, 500, "Không có mạng", "Vẫn chơi được Giải thế và Bài học.");
        Pair(offline.transform, 1200, 300, 500, (ButtonKind.Secondary, "CloseButton", "Đóng", dialogs.OnCloseClicked), (ButtonKind.Primary, "RetryButton", "Thử lại", dialogs.OnRetryClicked));

        GameObject logOut = Dialog(frame, "LogOut", 1200, 500, "Đăng xuất?", "Cây cơ và tiến độ vẫn còn trên máy.");
        Pair(logOut.transform, 1200, 300, 500, (ButtonKind.Secondary, "ConfirmButton", "Đăng xuất", dialogs.OnLogOutClicked), (ButtonKind.Primary, "CancelButton", "Huỷ", dialogs.OnCloseClicked));

        GameObject delete = Dialog(frame, "Delete", 1400, 700, "Xoá tài khoản?", null);
        ListBox(delete.transform, "Lost", 80, "Mất hẳn", Lost, "• Điểm và bậc hạng\n• Lịch sử trận");
        ListBox(delete.transform, "Kept", 714, "Còn trên máy này", Kept, "• Cây cơ và mảnh cơ\n• Tiến độ Giải thế, Bài học");
        Pair(delete.transform, 1400, 490, 590, (ButtonKind.Destructive, "DeleteButton", "Xoá tài khoản", dialogs.OnDeleteClicked), (ButtonKind.Primary, "KeepButton", "Giữ tài khoản", dialogs.OnCloseClicked));
        // Chữ nút này đổi khi bấm lần đầu, nên do AccountDialogs đặt.
        var deleteLabel = delete.transform.Find("DeleteButton/Title").GetComponent<TextMeshProUGUI>();
        Object.DestroyImmediate(deleteLabel.GetComponent<LocalizedText>());

        GameObject deleting = Dialog(frame, "Deleting", 1100, 400, null, null);
        Spinner(deleting.transform, 490, 70, 120);
        Center(deleting.transform, "Title", "Đang xoá tài khoản…", 230, 1100, 58, Face.Title, Color.white, true);

        GameObject failed = Dialog(frame, "DeleteFailed", 1200, 500, "Chưa xoá được", "Kiểm tra mạng rồi thử lại.");
        Pair(failed.transform, 1200, 300, 500, (ButtonKind.Secondary, "CloseButton", "Đóng", dialogs.OnCloseClicked), (ButtonKind.Primary, "RetryButton", "Thử lại", dialogs.StartDelete));

        GameObject picker = Dialog(frame, "FakePicker", 1300, 760, "Đăng nhập thử", "Chỉ có ở bản thử. Bản thật sẽ hiện hộp của Google hoặc Facebook.");
        ActionButton(picker.transform, "PickButton", ButtonKind.Primary, "Đăng nhập xong", 44, 300, 260, 700, 120, dialogs.OnPickClicked);
        ActionButton(picker.transform, "ClosePickerButton", ButtonKind.Secondary, "Đóng lại", 44, 300, 410, 700, 120, dialogs.OnCloseClicked);
        ActionButton(picker.transform, "ErrorButton", ButtonKind.Secondary, "Báo lỗi", 44, 300, 560, 700, 120, dialogs.OnPickErrorClicked);

        // Dòng báo ngắn, giữa phần trống bên trái các nút Menu.
        GameObject toast = Box(root.transform, "Toast", 0, 0, 460, 84, Line2, NoteFill, 2f, out Image toastLine, out _);
        toastLine.raycastTarget = false;
        var toastRect = (RectTransform)toast.transform;
        toastRect.anchorMin = toastRect.anchorMax = toastRect.pivot = new Vector2(0.5f, 0f);
        toastRect.anchoredPosition = new Vector2(-295, 70);
        TextMeshProUGUI toastLabel = CreateTMPText(toast.transform, "Label", "Logged in", BodyFont, 34, CreamText);
        StretchFull(toastLabel.rectTransform);
        toastLabel.raycastTarget = false;
        toastLabel.textWrappingMode = TextWrappingModes.NoWrap;
        var toastGroup = toast.AddComponent<CanvasGroup>();
        toastGroup.blocksRaycasts = false;

        var views = new Object[] { offline, logOut, delete, deleting, failed, picker }; // thứ tự của AccountDialogs.View
        foreach (Object view in views) ((GameObject)view).SetActive(false);
        dim.SetActive(false);
        Wire(dialogs, ("dim", dim), ("deleteLabel", deleteLabel), ("toast", toastGroup), ("toastLabel", toastLabel));
        WireArray(dialogs, "views", views);
        return root;
    }

    static GameObject Dialog(Transform frame, string name, float w, float h, string title, string detail)
    {
        GameObject box = Plate(frame, name, "Wine", (RefWidth - w) / 2f, (RefHeight - h) / 2f, w, h);
        if (title != null) Center(box.transform, "Title", title, 62, w, 66, Face.Title, Color.white, true);
        if (detail != null) Center(box.transform, "Detail", detail, 170, w, 36, Face.Body, Cream);
        return box;
    }

    static void Pair(Transform box, float w, float y, float buttonWidth, params (ButtonKind kind, string name, string title, UnityEngine.Events.UnityAction onClick)[] buttons)
    {
        const float gap = 30f;
        float x = (w - buttonWidth * 2f - gap) / 2f;
        foreach (var b in buttons)
        {
            ActionButton(box, b.name, b.kind, b.title, 46, x, y, buttonWidth, 140, b.onClick);
            x += buttonWidth + gap;
        }
    }

    static void ListBox(Transform parent, string name, float x, string title, Color titleColor, string items)
    {
        GameObject box = Box(parent, name, x, 180, 606, 260, Line2, BoxFill, 1.6f, out _, out _);
        Shrink(Line(box.transform, "Title", title, 36, 34, 534, 36, Face.Bold, titleColor), 30);
        TextMeshProUGUI list = Line(box.transform, "Items", items, 36, 100, 534, 34, Face.Body, Cream, TextAlignmentOptions.TopLeft);
        list.rectTransform.sizeDelta = new Vector2(534, 130);
        list.lineSpacing = 12;
        FitText(list, 34, 30);
    }
}
