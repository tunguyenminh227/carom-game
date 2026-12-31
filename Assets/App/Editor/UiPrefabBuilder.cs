using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng các prefab dùng chung ở <c>Prefabs/UI</c>: ba loại nút hành động (cùng khuôn, chỉ khác màu), nút hero ở Menu chính,
/// nút tròn và hộp menu tạm dừng. Mọi builder khác lấy nút từ đây qua <see cref="EditorUiKit"/>.
/// Đổi màu hay kích thước: sửa ở đây (hoặc xuat-sprite.py) rồi chạy Carom/Giao diện/Dựng prefab nút và khung.
/// </summary>
public static class UiPrefabBuilder
{
    public const string Folder = "Assets/App/Prefabs/UI/";
    public const string IconCirclePath = Folder + "UI_IconCircle.prefab", MenuModalPath = Folder + "UI_MenuModal.prefab";

    public static string ButtonPath(ButtonKind kind) => Folder + "UI_Button_" + kind + ".prefab";

    [MenuItem("Carom/Giao diện/Dựng prefab nút và khung")]
    public static void BuildAll()
    {
        SetUpSprites();
        Directory.CreateDirectory(Folder);

        GameObject primary = BuildPrimary();
        Variant(primary, ButtonKind.Secondary, CreamText);
        Variant(primary, ButtonKind.Destructive, OnCrimson);
        Variant(primary, ButtonKind.Velvet, CreamText);
        BuildIconCircle();
        BuildMenuModal();
        AssetDatabase.SaveAssets();
        Debug.Log("Đã dựng prefab giao diện ở " + Folder);
    }

    // ---------------------------------------------------------------- ảnh

    static void SetUpSprites()
    {
        // Border ảnh theo xuat-sprite.py: trái, dưới, phải, trên.
        var button = new Vector4(40, 45, 40, 40);
        foreach (ButtonKind kind in System.Enum.GetValues(typeof(ButtonKind))) SetUp("Plates/T_UI_Button_" + kind, button);
        SetUp("Plates/T_UI_Plate_Wine", new Vector4(44, 49, 44, 44));
        SetUp("Plates/T_UI_Plate_WineSmall", new Vector4(34, 39, 34, 34));
        SetUp("Plates/T_UI_Plate_Wood", new Vector4(34, 39, 34, 34));
        SetUp("Segments/T_UI_Segment_Track", new Vector4(16, 16, 16, 28));
        SetUp("Segments/T_UI_Segment_Tile", new Vector4(16, 18, 16, 16));
        SetUp("Segments/T_UI_Badge", new Vector4(16, 16, 16, 16));
        foreach (string icon in new[] { "Pause", "Menu", "Leave" }) SetUp("Icons/T_UI_Icon_" + icon, Vector4.zero, "Icons/T_UI_Icon_Settings");
    }

    static void SetUp(string file, Vector4 border, string like = "Plates/T_UI_Plate_WoodCard")
    {
        AssetDatabase.ImportAsset(ArtRoot + "/" + file + ".png");
        var importer = (TextureImporter)AssetImporter.GetAtPath(ArtRoot + "/" + file + ".png");
        var source = (TextureImporter)AssetImporter.GetAtPath(ArtRoot + "/" + like + ".png");
        var settings = new TextureImporterSettings();
        source.ReadTextureSettings(settings);
        settings.spriteBorder = border;
        importer.SetTextureSettings(settings);
        importer.textureCompression = source.textureCompression;
        importer.SaveAndReimport();
    }

    // ---------------------------------------------------------------- nút

    static GameObject BuildPrimary()
    {
        GameObject go = CreateSlicedImage(null, "UI_Button", LoadSprite("Plates/T_UI_Button_Primary.png"));
        ((RectTransform)go.transform).sizeDelta = new Vector2(465, 140);
        MakePressable(go, 7f);

        TextMeshProUGUI title = CreateTMPText(go.transform, "Title", "", TitleFont, 48, InkOnGold);
        StretchFull(title.rectTransform);
        title.rectTransform.offsetMin = new Vector2(ButtonTextMargin, PlateFaceOffsetY);
        title.rectTransform.offsetMax = new Vector2(-ButtonTextMargin, PlateFaceOffsetY);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.raycastTarget = false;
        FitText(title, 48);
        return Save(go, ButtonPath(ButtonKind.Primary));
    }

    /// <summary>Prefab variant của nút Primary: chỉ đổi ảnh (nền, màu viền) và màu chữ.</summary>
    static void Variant(GameObject basePrefab, ButtonKind kind, Color text)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        go.GetComponent<Image>().sprite = LoadSprite("Plates/T_UI_Button_" + kind + ".png");
        go.transform.Find("Title").GetComponent<TextMeshProUGUI>().color = text;
        Save(go, ButtonPath(kind));
    }

    static void BuildIconCircle()
    {
        GameObject go = CreateCoinBadge(null, "UI_IconCircle", LoadSprite("Coins/T_UI_Coin_Wine.png"), LoadSprite("Icons/T_UI_Icon_Settings.png"),
            GlyphCream, IconCircleSize);
        // Icon neo theo tỉ lệ để nút co giãn được.
        var icon = (RectTransform)go.transform.Find("Icon");
        icon.anchorMin = Vector2.one * 0.24f;
        icon.anchorMax = Vector2.one * 0.76f;
        icon.offsetMin = icon.offsetMax = Vector2.zero;
        icon.GetComponent<Image>().raycastTarget = false;
        MakePressable(go, 5f);
        Save(go, IconCirclePath);
    }

    /// <summary>Hộp menu tạm dừng dùng chung cho Giải thế và Ranked: bốn nút cùng cỡ, thừa nút nào thì tắt nút đó, hộp tự thu lại.</summary>
    static void BuildMenuModal()
    {
        GameObject box = CreateSlicedImage(null, "UI_MenuModal", LoadSprite("Plates/T_UI_Plate_Wine.png"));
        var rect = (RectTransform)box.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(1000, 900);
        var layout = box.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(100, 100, 44, 64);
        layout.spacing = 20f;
        layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        box.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TextMeshProUGUI title = CreateTMPText(box.transform, "Title", "Tạm dừng", TitleFont, 68, Color.white);
        ApplyGoldGradient(title);
        Row(title, 84);
        TextMeshProUGUI detail = CreateTMPText(box.transform, "Detail", "", BodyFont, 34, BronzeBright);
        FitText(detail, 34);
        Row(detail, 62);

        ModalButton(box.transform, "ResumeButton", ButtonKind.Primary, "Icons/T_UI_Icon_Play.png", "Tiếp tục");
        ModalButton(box.transform, "RestartButton", ButtonKind.Secondary, "Icons/T_UI_Icon_Restart.png", "Chơi lại thế");
        ModalButton(box.transform, "SettingsButton", ButtonKind.Secondary, "Icons/T_UI_Icon_Settings.png", "Cài đặt");
        ModalButton(box.transform, "ExitButton", ButtonKind.Secondary, "Icons/T_UI_Icon_Home.png", "Về menu");
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        Save(box, MenuModalPath);
    }

    static void ModalButton(Transform box, string name, ButtonKind kind, string icon, string title)
    {
        Button button = CreateMenuRowButton(box, name, kind, icon, 90, title, 46, out _);
        button.gameObject.AddComponent<LayoutElement>().preferredHeight = 140;
    }

    static void Row(TextMeshProUGUI label, float height)
    {
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
    }

    static GameObject Save(GameObject go, string path)
    {
        RecordOverrides(go);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }
}
