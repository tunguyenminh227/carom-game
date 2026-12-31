using System.Collections.Generic;
using Carom.Core;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng vòng quay thưởng (task 63): prefab máy từ model <c>Art/PrizeWheel/</c> (xuất từ Carom_PrizeWheel.blend),
/// đặt đè lên máy phi tiêu bên trái trong scene Menu, nút bánh xe ở góc dưới trái, UI trước máy và bảng tỉ lệ.
/// Máy chỉ có ở scene Menu, không đụng CaromTable.
///
/// <see cref="MenuSceneBuilder"/> gọi <see cref="Attach"/> mỗi lần dựng lại scene Menu. Thêm vào scene Menu đang có:
/// menu Carom/Vòng quay/Thêm vào Menu, hoặc -executeMethod PrizeWheelBuilder.AddToMenuScene.
/// </summary>
public static class PrizeWheelBuilder
{
    const string MenuScenePath = "Assets/App/Scenes/Menu.unity";
    const string Art = "Assets/App/Art/PrizeWheel/";
    const string ModelPath = Art + "Models/Carom_PrizeWheel.fbx";
    const string MaterialPath = Art + "Materials/MAT_PrizeWheel.mat";
    const string PrefabPath = "Assets/App/Prefabs/PrizeWheel.prefab";
    const string MachineName = "PrizeWheel";
    const string PanelName = "PrizeWheelPanel";
    const string EntryName = "PrizeWheelButton";

    /// <summary>Máy phi tiêu bên trái: tường X = 5, tâm Z = −0,95 (docs/phong-bida.md). Mặt trước máy quay về −X.</summary>
    static readonly Vector3 MachinePosition = new Vector3(5f, 0f, -0.95f);
    static readonly Quaternion MachineRotation = Quaternion.Euler(0f, 90f, 0f);

    /// <summary>Nhân độ tự sáng của đĩa, đèn viền và nút: góc phòng này tối, để 1 thì đĩa khó nhìn trên điện thoại.</summary>
    const float DiscGlow = 1.7f;

    /// <summary>Màu ô trên đĩa, trùng bảng TIER trong Carom_PrizeWheel.blend.</summary>
    static readonly Color[] TierColors =
    {
        new Color32(0x7A, 0x58, 0x3C, 0xFF), new Color32(0x2C, 0x64, 0xA0, 0xFF), new Color32(0x74, 0x38, 0x9E, 0xFF),
        new Color32(0xC8, 0x57, 0x1A, 0xFF), new Color32(0xF0, 0xB8, 0x40, 0xFF),
    };

    [MenuItem("Carom/Vòng quay/Thêm vào Menu (task 63)")]
    static void AddToMenuSceneMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AddToMenuScene();
    }

    [MenuItem("Carom/Vòng quay/Xoá lượt đã quay (để thử)")]
    static void ResetSpins() => PrizeWheelStore.ResetForTesting();

    /// <summary>Dựng lại prefab và sửa tại chỗ scene Menu: bỏ bản cũ (nếu có), thêm lại và lưu.</summary>
    public static void AddToMenuScene()
    {
        var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        GameObject canvas = GameObject.Find("Canvas");
        GameObject safeArea = GameObject.Find("Canvas/SafeArea");
        if (canvas == null || safeArea == null)
        {
            Debug.LogError("Scene Menu thiếu Canvas hoặc Canvas/SafeArea. Chạy Carom/Dựng scene Menu trước.");
            return;
        }
        Remove(canvas.transform.Find(PanelName));
        Remove(safeArea.transform.Find(EntryName));
        GameObject oldMachine = GameObject.Find(MachineName);
        if (oldMachine != null) Object.DestroyImmediate(oldMachine);

        Attach(canvas.transform, safeArea);
        SaveUiScene(scene, MenuScenePath);
        Debug.Log("Đã thêm vòng quay vào " + MenuScenePath);
    }

    static void Remove(Transform t)
    {
        if (t != null) Object.DestroyImmediate(t.gameObject);
    }

    public static PrizeWheelPanel Attach(Transform canvas, GameObject menuSafeArea)
    {
        var machineGO = (GameObject)PrefabUtility.InstantiatePrefab(BuildPrefab());
        machineGO.name = MachineName;
        machineGO.transform.SetPositionAndRotation(MachinePosition, MachineRotation);

        Button entry = CreateEntry((RectTransform)menuSafeArea.transform);
        PrizeWheelPanel panel = BuildPanel(canvas, menuSafeArea, machineGO.GetComponent<PrizeWheelMachine>());
        UnityEventTools.AddPersistentListener(entry.onClick, panel.Open);
        return panel;
    }

    // ---------------------------------------------------------------- prefab

    static GameObject BuildPrefab()
    {
        ImportModel();
        Material material = MakeMaterial();
        var meshes = new Dictionary<string, MeshFilter>();
        foreach (MeshFilter f in AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentsInChildren<MeshFilter>(true)) meshes[f.name] = f;

        var root = new GameObject(MachineName, typeof(PrizeWheelMachine));
        AddPart(root.transform, null, meshes["SM_PrizeWheel_Frame"], material);
        Transform disc = AddPart(root.transform, "DiscPivot", meshes["SM_PrizeWheel_Disc"], material);
        Transform pointer = AddPart(root.transform, "PointerPivot", meshes["SM_PrizeWheel_Pointer"], material);
        Transform button = AddPart(root.transform, "ButtonPivot", meshes["SM_PrizeWheel_Button"], material);

        // Vùng chạm rộng gấp đôi nút: khoảng 8 mm trên máy 6 inch.
        var hitGO = new GameObject("COL_Button", typeof(SphereCollider));
        hitGO.transform.SetParent(root.transform, false);
        hitGO.transform.localPosition = button.localPosition;
        var hit = hitGO.GetComponent<SphereCollider>();
        hit.radius = 0.1f;
        hit.isTrigger = true;

        var bodyGO = new GameObject("COL_Body", typeof(BoxCollider));
        bodyGO.transform.SetParent(root.transform, false);
        Bounds bounds = meshes["SM_PrizeWheel_Frame"].sharedMesh.bounds;
        var body = bodyGO.GetComponent<BoxCollider>();
        body.center = bounds.center;
        body.size = bounds.size;
        body.isTrigger = true;

        TextMeshPro title = CreateScreenText(root.transform, "ScreenTitle", 1.288f, 8.5f, 76f, "1 SPIN", GoldFill);
        TextMeshPro detail = CreateScreenText(root.transform, "ScreenDetail", 1.205f, 5f, 40f, "Press to spin", IvoryText);

        // Ngay trước mặt máy (máy sâu 0,6 m). Ảnh rộng 4 m, chỉ đổi theo chiều ngang nên kéo dọc cho phủ kín.
        var shadeGO = new GameObject("SideShade", typeof(SpriteRenderer));
        shadeGO.transform.SetParent(root.transform, false);
        shadeGO.transform.localPosition = new Vector3(0f, 1.5f, -0.65f);
        var shade = shadeGO.GetComponent<SpriteRenderer>();
        shade.sprite = ImportShade();
        shade.enabled = false;
        shadeGO.transform.localScale = new Vector3(1f, 4f / shade.sprite.bounds.size.y, 1f);

        var so = new SerializedObject(root.GetComponent<PrizeWheelMachine>());
        so.FindProperty("sideShade").objectReferenceValue = shade;
        so.FindProperty("disc").objectReferenceValue = disc;
        so.FindProperty("pointer").objectReferenceValue = pointer;
        so.FindProperty("button").objectReferenceValue = button;
        so.FindProperty("buttonCollider").objectReferenceValue = hit;
        so.FindProperty("bodyCollider").objectReferenceValue = body;
        so.FindProperty("titleText").objectReferenceValue = title;
        so.FindProperty("detailText").objectReferenceValue = detail;
        so.FindProperty("tickClip").objectReferenceValue = LoadClip("Resources/Audio/ui_cue_tap_01.wav");
        string[] wins = { "praise_nice_01", "praise_nice_01", "praise_great_01", "praise_brilliant_01", "praise_perfect_01" };
        SerializedProperty clips = so.FindProperty("winClips");
        clips.arraySize = wins.Length;
        for (int i = 0; i < wins.Length; i++) clips.GetArrayElementAtIndex(i).objectReferenceValue = LoadClip("Audio/SFX/" + wins[i] + ".wav");
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static AudioClip LoadClip(string path)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/App/" + path);
        if (clip == null) Debug.LogError("Thiếu âm thanh " + path);
        return clip;
    }

    /// <summary>Mesh nằm trong object con của pivot, nên code chỉ xoay pivot.</summary>
    static Transform AddPart(Transform root, string pivotName, MeshFilter source, Material material)
    {
        if (Quaternion.Angle(source.transform.rotation, Quaternion.identity) > 0.01f || (source.transform.lossyScale - Vector3.one).sqrMagnitude > 1e-8f)
            Debug.LogError(source.name + ": FBX phải nhập với góc 0, scale 1.");
        Transform parent = root;
        if (pivotName != null)
        {
            parent = new GameObject(pivotName).transform;
            parent.SetParent(root, false);
            parent.localPosition = source.transform.position;
        }
        var go = new GameObject(source.name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return parent;
    }

    /// <summary>Chữ trên màn hình của máy. Scale 0,01 để cỡ chữ là số thường; kích thước tính bằng cm.</summary>
    static TextMeshPro CreateScreenText(Transform root, string name, float y, float height, float size, string text, Color color)
    {
        var go = new GameObject(name, typeof(TextMeshPro));
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(0f, y, -0.318f);
        go.transform.localScale = Vector3.one * 0.01f;
        var tmp = go.GetComponent<TextMeshPro>();
        tmp.rectTransform.sizeDelta = new Vector2(42f, height);
        tmp.font = BodyFontBold;
        tmp.text = text;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 18f;
        tmp.fontSizeMax = size;
        return tmp;
    }

    static void ImportModel()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.bakeAxisConversion = true;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importVisibility = false;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();
    }

    static Material MakeMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", ImportTexture("BaseColor", true, false));
        material.SetTexture("_BumpMap", ImportTexture("Normal", false, true));
        material.EnableKeyword("_NORMALMAP");
        material.SetTexture("_MetallicGlossMap", ImportTexture("MetallicSmoothness", false, false));
        material.SetFloat("_Smoothness", 1f);
        material.SetFloat("_SmoothnessTextureChannel", 0f);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.SetTexture("_EmissionMap", ImportTexture("Emission", true, false));
        material.SetColor("_EmissionColor", Color.white * DiscGlow);
        // URP tự gỡ _EMISSION nếu cờ này không phải một loại Emissive. Máy không static nên không bake gì.
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        material.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(material);
        return material;
    }

    static Sprite ImportShade()
    {
        const string path = Art + "Textures/T_PrizeWheel_Shade.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 128f;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed; // 512 x 4, nén sẽ loang vệt
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Texture2D ImportTexture(string kind, bool srgb, bool normal)
    {
        string path = Art + "Textures/T_PrizeWheel_" + kind + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = srgb && !normal;
        importer.alphaSource = kind == "MetallicSmoothness" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.anisoLevel = 4;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ---------------------------------------------------------------- giao diện

    /// <summary>Nút bánh xe ở góc dưới trái Menu, không khung, không chữ. Các lớp hình cùng cỡ, cùng tâm.</summary>
    static Button CreateEntry(RectTransform safeArea)
    {
        var go = new GameObject(EntryName, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Button), typeof(PrizeWheelIcon));
        go.transform.SetParent(safeArea, false);
        var rect = (RectTransform)go.transform;
        PlaceCorner(rect, Vector2.zero, new Vector2(60f, 60f), new Vector2(270f, 270f));
        Transform logo = safeArea.Find("Logo");
        if (logo != null) rect.SetSiblingIndex(logo.GetSiblingIndex() + 1);

        Image rays = CreateLayer(rect, "Rays", 420f);
        Image disc = CreateLayer(rect, "Disc", 270f);
        Image frame = CreateLayer(rect, "Frame", 270f);
        Image bulbs = CreateLayer(rect, "Bulbs", 270f);
        CreateLayer(rect, "Top", 270f);
        frame.raycastTarget = true; // vùng chạm của nút, cả hình vuông 270
        var button = go.GetComponent<Button>();
        button.targetGraphic = frame;
        ApplyPressColors(button);
        go.AddComponent<ButtonPressFeedback>();

        var so = new SerializedObject(go.GetComponent<PrizeWheelIcon>());
        so.FindProperty("rays").objectReferenceValue = rays;
        so.FindProperty("disc").objectReferenceValue = disc.rectTransform;
        so.FindProperty("bulbs").objectReferenceValue = bulbs.rectTransform;
        so.ApplyModifiedPropertiesWithoutUndo();
        return button;
    }

    static Image CreateLayer(RectTransform parent, string name, float size)
    {
        var go = new GameObject(name, typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = LoadSprite("PrizeWheel/T_UI_PrizeWheel_" + name + ".png");
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = new Vector2(size, size);
        return image;
    }

    static PrizeWheelPanel BuildPanel(Transform canvas, GameObject menuSafeArea, PrizeWheelMachine machine)
    {
        var rootGO = new GameObject(PanelName, typeof(RectTransform), typeof(PrizeWheelPanel));
        rootGO.transform.SetParent(canvas, false);
        StretchFull((RectTransform)rootGO.transform);
        var script = rootGO.GetComponent<PrizeWheelPanel>();

        var panelGO = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeArea));
        panelGO.transform.SetParent(rootGO.transform, false);
        var safeArea = (RectTransform)panelGO.transform;
        StretchFull(safeArea);

        GameObject backGO = CreateIconCircle(safeArea, "BackButton", "Icons/T_UI_Icon_Back.png", out Button back);
        PlaceCorner((RectTransform)backGO.transform, new Vector2(0f, 1f), new Vector2(10f, -10f), Vector2.one * IconCircleSize);

        Button odds = CreateActionButton(safeArea, "OddsButton", ButtonKind.Secondary, "Bảng tỉ lệ", 42, out RectTransform oddsRect);
        PlaceCorner(oddsRect, new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(400f, IconCircleSize));

        // Nút quay chính, giữa mép dưới. Nút đỏ trên máy vẫn bấm được.
        Button spin = CreateActionButton(safeArea, "SpinButton", ButtonKind.Primary, "", 56, out RectTransform spinRect);
        PlaceCorner(spinRect, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(560f, 140f));

        // Bảng tỉ lệ ở giữa, che hẳn máy: máy nằm giữa hình nên để lệch bên sẽ che nửa đĩa.
        GameObject tableGO = CreateSlicedImage(safeArea, "OddsPanel", LoadSprite("Plates/T_UI_Plate_Wine.png"));
        var table = (RectTransform)tableGO.transform;
        table.anchorMin = table.anchorMax = table.pivot = new Vector2(0.5f, 0.5f);
        table.sizeDelta = new Vector2(900f, 930f);
        table.anchoredPosition = Vector2.zero;

        TextMeshProUGUI title = CreateTMPText(table, "Title", "Tỉ lệ trúng", TitleFont, 60, Color.white);
        ApplyGoldGradient(title);
        PlaceRow(title.rectTransform, 80f, 740f, -105f, 80f);

        int count = PrizeWheelRules.TierCount;
        var names = new TextMeshProUGUI[count];
        var counts = new TextMeshProUGUI[count];
        var percents = new TextMeshProUGUI[count];
        for (int i = 0; i < count; i++)
        {
            float y = -225f - i * 105f;
            GameObject swatchGO = CreateSlicedImage(table, "Swatch" + i, LoadSprite("Pills/T_UI_Bar_Fill.png"));
            var swatch = swatchGO.GetComponent<Image>();
            swatch.color = TierColors[i];
            swatch.raycastTarget = false;
            PlaceRow(swatch.rectTransform, 90f, 70f, y, 54f);
            CueCatalog.Rarity rarity = PrizeWheelStore.RarityOf((PrizeTier)i);
            names[i] = CreateTMPText(table, "Name" + i, CueCatalog.RarityLabel(rarity), BodyFontBold, 40, IvoryText, TextAlignmentOptions.MidlineLeft);
            PlaceRow(names[i].rectTransform, 185f, 330f, y, 60f);
            counts[i] = CreateTMPText(table, "Count" + i, "", BodyFont, 34, BronzeBright, TextAlignmentOptions.MidlineRight);
            PlaceRow(counts[i].rectTransform, 490f, 150f, y, 60f);
            percents[i] = CreateTMPText(table, "Percent" + i, "", BodyFontBold, 46, IvoryText, TextAlignmentOptions.MidlineRight);
            PlaceRow(percents[i].rectTransform, 660f, 150f, y, 60f);
        }
        TextMeshProUGUI note = CreateTMPText(table, "Note",
            "Các cây cùng bậc có tỉ lệ như nhau.\nMỗi ngày một lượt miễn phí.", BodyFont, 27, BronzeBright);
        PlaceRow(note.rectTransform, 70f, 760f, -790f, 100f);

        GameObject closeGO = CreateIconCircle(table, "CloseButton", "Icons/T_UI_Icon_Close.png", out Button close);
        var closeRect = (RectTransform)closeGO.transform;
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-40f, -40f);

        var so = new SerializedObject(script);
        so.FindProperty("machine").objectReferenceValue = machine;
        so.FindProperty("menuCamera").objectReferenceValue = Camera.main;
        so.FindProperty("panel").objectReferenceValue = panelGO;
        SerializedProperty hide = so.FindProperty("hideWhileOpen");
        hide.arraySize = 1;
        hide.GetArrayElementAtIndex(0).objectReferenceValue = menuSafeArea;
        so.FindProperty("spinButton").objectReferenceValue = spin;
        so.FindProperty("spinLabel").objectReferenceValue = spinRect.Find("Title").GetComponent<TextMeshProUGUI>();
        so.FindProperty("oddsPanel").objectReferenceValue = tableGO;
        SetArray(so.FindProperty("oddsNames"), names);
        SetArray(so.FindProperty("oddsCounts"), counts);
        SetArray(so.FindProperty("oddsPercents"), percents);
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(back.onClick, script.Close);
        UnityEventTools.AddPersistentListener(spin.onClick, script.PressMachineButton);
        UnityEventTools.AddPersistentListener(odds.onClick, script.OpenOdds);
        UnityEventTools.AddPersistentListener(close.onClick, script.CloseOdds);

        // Ẩn sẵn lúc lưu scene, vì Awake() ẩn nó chỉ chạy khi Play.
        tableGO.SetActive(false);
        panelGO.SetActive(false);
        return script;
    }

    static void SetArray(SerializedProperty property, TextMeshProUGUI[] labels)
    {
        property.arraySize = labels.Length;
        for (int i = 0; i < labels.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = labels[i];
    }

    static void PlaceCorner(RectTransform rect, Vector2 corner, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    /// <summary>Một ô chữ trong bảng: mép trái, rộng, tâm dọc tính từ mép trên bảng.</summary>
    static void PlaceRow(RectTransform rect, float x, float width, float y, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
    }
}
