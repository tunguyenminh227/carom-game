using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng scene <c>Logo</c> (task 70) và đặt nó đứng đầu Build Settings. Chạy từ menu Carom/Dựng scene
/// Logo. Sprite và vị trí từng lớp lấy từ docs/menu-ui/prototype/logo-dau-game/nguon/tach-lop.py.
/// </summary>
public static class LogoIntroBuilder
{
    const string ScenePath = "Assets/App/Scenes/Logo.unity";
    const string HitClipPath = "Assets/App/Audio/SFX/ball_ball_clack_01.wav";

    /// <summary>Trùng màu T_UI_AndroidSplash.png, ảnh Android hiện trước khi Unity chạy.</summary>
    static readonly Color LaunchColor = new Color32(0x1C, 0x08, 0x0D, 0xFF);

    [MenuItem("Carom/Dựng scene Logo")]
    public static void BuildLogoScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ImportSprites();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        Camera.main.backgroundColor = LaunchColor;

        GameObject canvasGO = CreateCanvas("LogoIntro");
        canvasGO.GetComponent<Canvas>().sortingOrder = 1000; // phủ trên mọi Canvas của Menu lúc chuyển
        Transform root = canvasGO.transform;

        var backgroundGO = new GameObject("Background", typeof(RectTransform), typeof(CanvasGroup));
        backgroundGO.transform.SetParent(root, false);
        StretchFull((RectTransform)backgroundGO.transform);
        Transform background = backgroundGO.transform;

        RawImage carpet = CreateRaw(background, "Carpet", true); // chặn chạm xuyên xuống nút của Menu
        carpet.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(MenuSceneBuilder.CarpetTexturePath);
        carpet.uvRect = new Rect(0f, 0f, 2400f / MenuSceneBuilder.LoadingCarpetTile, 1080f / MenuSceneBuilder.LoadingCarpetTile);
        RawImage backdrop = CreateRaw(background, "Backdrop", false);
        backdrop.color = new Color(0f, 0f, 0f, 0.3f); // xem trước; lúc chạy thay bằng texture tự tạo

        var particles = new GameObject("Particles", typeof(RectTransform));
        particles.transform.SetParent(background, false);
        StretchFull((RectTransform)particles.transform);

        var cover = CreateImage(background, "Cover", LaunchColor).GetComponent<Image>();
        StretchFull(cover.rectTransform);
        cover.raycastTarget = false;

        RawImage flash = CreateRaw(background, "Flash", false);
        MenuSceneBuilder.PlaceCentered(flash.rectTransform, 0f, 30f, 240f, 240f);
        flash.enabled = false;

        // Logo cao hơn tâm màn 30, chừa chỗ cho thanh tải phía dưới.
        var logoGO = new GameObject("Logo", typeof(RectTransform));
        logoGO.transform.SetParent(root, false);
        var logoRoot = (RectTransform)logoGO.transform;
        MenuSceneBuilder.PlaceCentered(logoRoot, 0f, 30f, 1240f, 696f);

        var layersGO = new GameObject("Layers", typeof(RectTransform));
        layersGO.transform.SetParent(logoRoot, false);
        StretchFull((RectTransform)layersGO.transform);
        Transform layers = layersGO.transform;
        Image cueLeft = CreateLayer(layers, "CueLeft", "CueLeft", -1.5f, -10.5f);
        Image cueRight = CreateLayer(layers, "CueRight", "CueLeft", 1.5f, -10.5f);
        cueRight.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // hai cây đối xứng, dùng chung ảnh
        Image plate = CreateLayer(layers, "Plate", "Plate", 0f, 10f);
        Image white = CreateLayer(layers, "BallWhite", "BallWhite", -99f, 248f);
        Image red = CreateLayer(layers, "BallRed", "BallRed", 99f, 248f);
        Image yellow = CreateLayer(layers, "BallYellow", "BallYellow", 0f, 264.5f);
        Image letters = CreateLayer(layers, "Letters", "Letters", 5.5f, -8f);
        Image ribbon = CreateLayer(layers, "Ribbon", "Ribbon", 0f, -237f);

        Sprite wholeSprite = LoadSprite("Logo/T_UI_Logo_V1.png");
        Image whole = CreateWhole(logoRoot, "WholeLogo", wholeSprite);

        // Vệt sáng chỉ ăn vào bảng: dùng cả logo làm mặt nạ thì bóng mờ của cây cơ cũng sáng theo.
        Image maskImage = CreateLayer(logoRoot, "ShineMask", "Plate", 0f, 10f);
        maskImage.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var shineGO = new GameObject("Shine", typeof(RectTransform));
        shineGO.transform.SetParent(maskImage.transform, false);
        var shine = (RectTransform)shineGO.transform;
        MenuSceneBuilder.PlaceCentered(shine, 0f, 0f, 240f, 900f);
        shine.localRotation = Quaternion.Euler(0f, 0f, -24f);
        Sprite glow = LoadSprite("LogoIntro/T_UI_LogoIntro_Shine.png");
        var shineImage = shineGO.AddComponent<Image>();
        shineImage.sprite = glow;
        shineImage.color = new Color(1f, 246f / 255f, 214f / 255f, 0.45f);
        shineImage.raycastTarget = false;
        maskImage.gameObject.SetActive(false);

        Slider slider = MenuSceneBuilder.CreateGoldProgressBar(root);
        MenuSceneBuilder.PlaceCentered((RectTransform)slider.transform, 0f, -390f, 750f, 18f);
        var progressGroup = slider.gameObject.AddComponent<CanvasGroup>();
        progressGroup.blocksRaycasts = false;

        var so = new SerializedObject(canvasGO.AddComponent<LogoIntro>());
        void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
        Set("hitClip", AssetDatabase.LoadAssetAtPath<AudioClip>(HitClipPath));
        Set("background", backgroundGO.GetComponent<CanvasGroup>());
        Set("carpet", carpet);
        so.FindProperty("carpetTile").floatValue = MenuSceneBuilder.LoadingCarpetTile;
        Set("backdrop", backdrop);
        Set("particleLayer", particles.transform);
        Set("cover", cover);
        Set("flash", flash);
        Set("progressGroup", progressGroup);
        Set("progressBar", slider);
        Set("logoRoot", logoRoot);
        Set("wholeLogo", whole);
        Set("layers", layersGO);
        Set("cueLeft", cueLeft);
        Set("cueRight", cueRight);
        Set("plate", plate);
        Set("letters", letters);
        Set("ribbon", ribbon);
        Set("shineMask", maskImage.gameObject);
        Set("shine", shine);
        SerializedProperty balls = so.FindProperty("balls");
        balls.arraySize = 3;
        balls.GetArrayElementAtIndex(0).objectReferenceValue = white;
        balls.GetArrayElementAtIndex(1).objectReferenceValue = yellow;
        balls.GetArrayElementAtIndex(2).objectReferenceValue = red;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        PutFirstInBuildSettings();
        Debug.Log("Đã dựng " + ScenePath);
    }

    static RawImage CreateRaw(Transform parent, string name, bool raycast)
    {
        var go = new GameObject(name, typeof(RawImage));
        go.transform.SetParent(parent, false);
        var raw = go.GetComponent<RawImage>();
        raw.raycastTarget = raycast;
        StretchFull(raw.rectTransform);
        return raw;
    }

    static Image CreateLayer(Transform parent, string name, string sprite, float x, float y)
    {
        var img = CreateImage(parent, name, Color.white).GetComponent<Image>();
        img.sprite = LoadSprite("LogoIntro/T_UI_LogoIntro_" + sprite + ".png");
        img.raycastTarget = false;
        MenuSceneBuilder.PlaceCentered(img.rectTransform, x, y, img.sprite.rect.width, img.sprite.rect.height);
        return img;
    }

    static Image CreateWhole(Transform parent, string name, Sprite sprite)
    {
        var img = CreateImage(parent, name, Color.white).GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        StretchFull(img.rectTransform);
        return img;
    }

    static void ImportSprites()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot + "/LogoIntro" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }

    static void PutFirstInBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == ScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
