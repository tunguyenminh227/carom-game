using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static EditorUiKit;

/// <summary>
/// Dựng prefab màn mở cơ (task 65): <c>Resources/CueReveal/CueReveal.prefab</c> từ model hộp <c>Art/CueCase/</c>.
/// Màn này nằm riêng trong prefab, không có gì trong scene, nên nhận cơ ở scene nào cũng mở được.
///
/// Chạy: menu Carom/Cây cơ/Dựng màn mở cơ, hoặc -executeMethod CueRevealBuilder.Build.
/// </summary>
public static class CueRevealBuilder
{
    const string Art = "Assets/App/Art/CueCase/";
    const string PrefabPath = "Assets/App/Resources/CueReveal/CueReveal.prefab";

    [MenuItem("Carom/Cây cơ/Dựng màn mở cơ (task 65)")]
    public static void Build()
    {
        ImportModel();
        var root = new GameObject("CueReveal", typeof(CueRevealScreen));
        var so = new SerializedObject(root.GetComponent<CueRevealScreen>());
        BuildLooks(so.FindProperty("looks"));
        BuildRig(root.transform, so);
        BuildUi(root.transform, so);
        so.ApplyModifiedPropertiesWithoutUndo();

        Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Đã dựng " + PrefabPath);
    }

    static void Set(SerializedObject so, string name, Object value)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null || value == null) Debug.LogError("CueReveal: không nối được " + name);
        else p.objectReferenceValue = value;
    }

    // Viên bậc trùng CueSelectPanel.ApplyRarityColors. Màu chùm sáng đã duyệt ở prototype: Epic cam, Mythic tím.
    static void BuildLooks(SerializedProperty list)
    {
        list.arraySize = 0;
        Add(list, CueCatalog.Rarity.Common, "2A211A", "E2C48A", "B08D57", "1D1612", "B9BCC0", 0f, 0.7f, 0.4f, 0, 0, 20, 0f);
        Add(list, CueCatalog.Rarity.Rare, "23415F", "CFE3FF", "4F95D8", "0C1A2B", "B9BCC0", 0.9f, 0.8f, 0.65f, 20, 0, 50, 0f);
        Add(list, CueCatalog.Rarity.Epic, "4A2462", "ECD2FF", "FF7A2A", "271006", "8D8A99", 1.3f, 0.9f, 0.85f, 20, 0, 90, 0f);
        Add(list, CueCatalog.Rarity.Mythic, "C25514", "FFF3E0", "A45BE0", "1B0E28", "C07A48", 1.7f, 1f, 1f, 0, 60, 130, 0f);
        Add(list, CueCatalog.Rarity.Legend, "E0B86E", "2A1408", "F3C765", "2A1B07", "E2B04E", 2f, 1.1f, 1.25f, 20, 0, 200, 0.4f);
    }

    static void Add(SerializedProperty list, CueCatalog.Rarity rarity, string pill, string pillText, string glow, string backdrop,
        string metal, float zoom, float pull, float rays, int dust, int embers, int burst, float flash)
    {
        list.arraySize++;
        SerializedProperty p = list.GetArrayElementAtIndex(list.arraySize - 1);
        p.FindPropertyRelative("rarity").intValue = (int)rarity;
        p.FindPropertyRelative("pill").colorValue = Hex(pill);
        p.FindPropertyRelative("pillText").colorValue = Hex(pillText);
        p.FindPropertyRelative("glow").colorValue = Hex(glow);
        p.FindPropertyRelative("backdrop").colorValue = Hex(backdrop);
        p.FindPropertyRelative("metal").colorValue = Hex(metal);
        p.FindPropertyRelative("zoom").floatValue = zoom;
        p.FindPropertyRelative("pull").floatValue = pull;
        p.FindPropertyRelative("rays").floatValue = rays;
        p.FindPropertyRelative("dust").intValue = dust;
        p.FindPropertyRelative("embers").intValue = embers;
        p.FindPropertyRelative("burst").intValue = burst;
        p.FindPropertyRelative("flash").floatValue = flash;
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }

    // ---------------------------------------------------------------- cảnh 3D

    static void BuildRig(Transform root, SerializedObject so)
    {
        Transform rig = Child(root, "Rig");
        Transform tilt = Child(rig, "Tilt");
        Transform yaw = Child(tilt, "Yaw");
        yaw.localRotation = Quaternion.Euler(0f, -0.82f * Mathf.Rad2Deg, 0f); // đuôi cơ quay về phía người xem
        Transform spin = Child(yaw, "Spin");
        Transform caseRoot = Child(yaw, "Case");

        Camera camera = AddCamera(rig);

        // Phản chiếu riêng để kim loại và lớp bóng có gì mà soi, không tuỳ scene đang mở.
        var probe = Child(rig, "Studio").gameObject.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Custom;
        probe.customBakedTexture = ImportStudio();
        probe.size = Vector3.one * 20f;
        probe.importance = 100;
        probe.intensity = 1f;

        Light key = AddLight(rig, "Key", LightType.Directional, new Color32(0xFF, 0xEF, 0xDC, 0xFF), 2.7f);
        key.transform.rotation = Quaternion.LookRotation(new Vector3(0.8f, -1.4f, 2f));
        Light rim = AddLight(rig, "Rim", LightType.Directional, Color.white, 1.6f);
        rim.transform.rotation = Quaternion.LookRotation(new Vector3(-0.5f, -1.2f, -2f));
        Light sweep = AddLight(yaw, "Sweep", LightType.Point, Color.white, 0.1f);
        sweep.range = 0.7f;

        Texture2D leatherNormal = ImportNormal("T_CueCase_Leather_Normal"), velvetNormal = ImportNormal("T_CueCase_Velvet_Normal");
        var materials = new Dictionary<string, Material>
        {
            { "MAT_CueCase_Leather", Lit("MAT_CueCase_Leather", Hex("1D1814"), 0f, 0.45f, leatherNormal) },
            { "MAT_CueCase_Velvet", Lit("MAT_CueCase_Velvet", Hex("4A0E1A"), 0f, 0.12f, velvetNormal) },
            { "MAT_CueCase_Metal", Lit("MAT_CueCase_Metal", Hex("E2B04E"), 1f, 0.72f, null) },
        };
        var renderers = new List<Renderer>();
        Transform AddPart(string mesh)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/Carom_CueCase.fbx");
            MeshFilter source = null;
            foreach (MeshFilter f in model.GetComponentsInChildren<MeshFilter>(true)) if (f.name == mesh) source = f;
            if (source == null) { Debug.LogError("Thiếu mesh " + mesh); return null; }
            if (Quaternion.Angle(source.transform.rotation, Quaternion.identity) > 0.01f || (source.transform.lossyScale - Vector3.one).sqrMagnitude > 1e-8f)
                Debug.LogError(mesh + ": FBX phải nhập với góc 0, scale 1.");
            Transform pivot = Child(caseRoot, mesh.Replace("SM_CueCase_", "") + "Pivot");
            pivot.localPosition = source.transform.position;
            Transform part = Child(pivot, mesh);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var r = part.gameObject.AddComponent<MeshRenderer>();
            Material[] slots = source.GetComponent<MeshRenderer>().sharedMaterials;
            for (int i = 0; i < slots.Length; i++) slots[i] = materials[slots[i].name];
            r.sharedMaterials = slots;
            NoShadow(r);
            renderers.Add(r);
            return pivot;
        }
        AddPart("SM_CueCase_Base");
        Transform lid = AddPart("SM_CueCase_Lid"), latchLeft = AddPart("SM_CueCase_LatchL"), latchRight = AddPart("SM_CueCase_LatchR");

        Renderer beam = AddQuad(caseRoot, "Beam", Effect("MAT_CueReveal_Beam", "Carom/Cue Reveal Glow", m => m.SetFloat("_Seam", 0f)));
        Renderer seam = AddQuad(caseRoot, "Seam", Effect("MAT_CueReveal_Seam", "Carom/Cue Reveal Glow", m => m.SetFloat("_Seam", 1f)));
        seam.transform.localPosition = new Vector3(0f, 0.002f, -0.0672f); // ngay trước khe, mặt trước hộp
        seam.transform.localScale = new Vector3(1.5f, 0.022f, 1f);

        AddLightBurst(rig, out Renderer rays, out Renderer sparks);

        foreach (Transform t in rig.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CuePreview3D.PreviewLayer;

        Set(so, "rig", rig); Set(so, "view", camera); Set(so, "tilt", tilt); Set(so, "yaw", yaw); Set(so, "spin", spin);
        Set(so, "caseRoot", caseRoot); Set(so, "lid", lid); Set(so, "latchLeft", latchLeft); Set(so, "latchRight", latchRight);
        Set(so, "caseMetal", materials["MAT_CueCase_Metal"]);
        Set(so, "rays", rays); Set(so, "sparks", sparks); Set(so, "beam", beam); Set(so, "seam", seam);
        Set(so, "rim", rim); Set(so, "sweep", sweep);
        SerializedProperty list = so.FindProperty("caseRenderers");
        list.arraySize = renderers.Count;
        for (int i = 0; i < renderers.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
    }

    /// <summary>Camera của cảnh diễn, chỉ thấy lớp xem trước. Màn thăng hạng (RankedUiBuilder) dùng chung.</summary>
    public static Camera AddCamera(Transform rig)
    {
        var camera = Child(rig, "Camera").gameObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.cullingMask = 1 << CuePreview3D.PreviewLayer;
        camera.fieldOfView = 28f;
        camera.nearClipPlane = 0.02f;
        camera.farClipPlane = 20f;
        // Phải giống camera của phòng: khác kiểu thì URP đổi MSAA của màn hình, lúc đóng Android vẽ thiếu nửa màn trong vài khung.
        camera.allowHDR = true;
        camera.depth = 50f;
        UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
        data.renderShadows = false;
        data.renderPostProcessing = false;
        return camera;
    }

    /// <summary>Nền có chùm sáng và bụi sáng, phủ kín hình. Màn thăng hạng dùng chung.</summary>
    public static void AddLightBurst(Transform rig, out Renderer rays, out Renderer sparks)
    {
        // Mesh phủ kín hình: đỉnh ở -1..1, shader tự đặt trước camera.
        Transform raysObject = Child(rig, "Rays");
        raysObject.gameObject.AddComponent<MeshFilter>().sharedMesh = FullscreenMesh();
        rays = raysObject.gameObject.AddComponent<MeshRenderer>();
        Texture2D noise = ImportNoise();
        rays.sharedMaterial = Effect("MAT_CueReveal_Rays", "Carom/Cue Reveal Rays", m => m.SetTexture("_Noise", noise));
        NoShadow(rays);
        Transform sparksObject = Child(rig, "Sparks");
        sparksObject.gameObject.AddComponent<MeshFilter>();
        sparks = sparksObject.gameObject.AddComponent<MeshRenderer>();
        sparks.sharedMaterial = Effect("MAT_CueReveal_Sparks", "Carom/Cue Reveal Sparks", null);
        NoShadow(sparks);
    }

    static Transform Child(Transform parent, string name)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static Light AddLight(Transform parent, string name, LightType type, Color color, float intensity)
    {
        var light = Child(parent, name).gameObject.AddComponent<Light>();
        light.type = type;
        light.color = color;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        light.cullingMask = 1 << CuePreview3D.PreviewLayer;
        return light;
    }

    static void NoShadow(Renderer r)
    {
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    static Renderer AddQuad(Transform parent, string name, Material material)
    {
        Transform t = Child(parent, name);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        NoShadow(r);
        return r;
    }

    static Mesh FullscreenMesh()
    {
        const string path = Art + "Models/SM_CueReveal_Fullscreen.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh != null) return mesh;
        mesh = new Mesh
        {
            name = "SM_CueReveal_Fullscreen",
            vertices = new[] { new Vector3(-1f, -1f), new Vector3(-1f, 1f), new Vector3(1f, 1f), new Vector3(1f, -1f) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
            bounds = new Bounds(Vector3.zero, Vector3.one * 1000f),
        };
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static Material Load(string name, string shader)
    {
        string path = Art + "Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Directory.CreateDirectory(Art + "Materials");
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    static Material Effect(string name, string shader, System.Action<Material> setup)
    {
        Material m = Load(name, shader);
        setup?.Invoke(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Lit(string name, Color color, float metallic, float smoothness, Texture2D normal)
    {
        Material m = Load(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void ImportModel()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Art + "Models/Carom_CueCase.fbx");
        importer.bakeAxisConversion = true;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importVisibility = false;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; // chỉ để đọc tên vật liệu, prefab không dùng
        importer.SaveAndReimport();
    }

    static TextureImporter Importer(string name) => (TextureImporter)AssetImporter.GetAtPath(Art + "Textures/" + name + ".png");

    static Texture2D ImportNormal(string name)
    {
        TextureImporter importer = Importer(name);
        importer.textureType = TextureImporterType.NormalMap;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.anisoLevel = 4;
        importer.maxTextureSize = 256;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(importer.assetPath);
    }

    static Texture2D ImportNoise()
    {
        TextureImporter importer = Importer("T_CueReveal_Rays");
        importer.sRGBTexture = false;
        importer.mipmapEnabled = false; // chỗ nối góc 0/360 sẽ lộ vệt nếu có mip
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.Uncompressed; // 1024 x 64, nén thì tia bị nấc
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(importer.assetPath);
    }

    static Texture ImportStudio()
    {
        TextureImporter importer = Importer("T_CueReveal_Studio");
        importer.textureShape = TextureImporterShape.TextureCube;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
        settings.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
        importer.SetTextureSettings(settings);
        importer.mipmapEnabled = true;
        importer.maxTextureSize = 128;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Cubemap>(importer.assetPath);
    }

    static Sprite ImportScrim()
    {
        TextureImporter importer = Importer("T_CueReveal_Scrim");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(importer.assetPath);
    }

    // ---------------------------------------------------------------- giao diện

    static void BuildUi(Transform root, SerializedObject so)
    {
        GameObject canvasGO = CreateCanvas("Canvas");
        canvasGO.transform.SetParent(root, false);
        canvasGO.GetComponent<Canvas>().sortingOrder = 100; // trên mọi màn khác
        var canvas = (RectTransform)canvasGO.transform;

        Image fade = Cover(canvas, "Fade", new Color(0f, 0f, 0f, 0f));
        Image scrimImage = Cover(canvas, "Scrim", Color.white);
        scrimImage.sprite = ImportScrim();
        Image flash = Cover(canvas, "Flash", new Color32(0xFF, 0xF6, 0xDC, 0x00));
        // Chạm đâu cũng bỏ qua được; cũng là lớp chặn chạm vào phòng và màn phía dưới.
        Image tapImage = Cover(canvas, "TapArea", Color.clear);
        tapImage.raycastTarget = true;
        var tap = tapImage.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.navigation = new Navigation { mode = Navigation.Mode.None };

        var safeGO = new GameObject("SafeArea", typeof(RectTransform), typeof(SafeArea));
        safeGO.transform.SetParent(canvas, false);
        var safe = (RectTransform)safeGO.transform;
        StretchFull(safe);

        // Góc trái dưới: bậc, tên, mô tả, xếp từ dưới lên.
        RectTransform info = Group(safe, "Info");
        info.anchorMin = Vector2.zero;
        info.anchorMax = new Vector2(1f, 0f);
        info.pivot = Vector2.zero;
        info.offsetMin = new Vector2(0f, 30f);
        info.offsetMax = new Vector2(-930f, 370f);
        var layout = info.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.LowerLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 4f;

        var pillRow = new GameObject("PillRow", typeof(RectTransform), typeof(LayoutElement));
        pillRow.transform.SetParent(info, false);
        pillRow.GetComponent<LayoutElement>().preferredHeight = 72f;
        GameObject pillGO = CreateSlicedImage(pillRow.transform, "RarityPill", LoadSprite("Pills/T_UI_Bar_Fill.png"));
        var pill = pillGO.GetComponent<Image>();
        pill.raycastTarget = false;
        pill.pixelsPerUnitMultiplier = 14f / 34f; // viền sprite 14 px, phóng cho hai đầu tròn hẳn ở viên cao 68
        pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = pill.rectTransform.pivot = new Vector2(0f, 0.5f);
        pill.rectTransform.sizeDelta = new Vector2(260f, 68f);
        TextMeshProUGUI pillText = Label(pill.transform, "Rarity", "LEGEND", BodyFontBold, 36f, IvoryText, TextAlignmentOptions.Center);
        StretchFull(pillText.rectTransform);
        pillText.characterSpacing = 6f;

        // Mã pattern đứng ngay sau viên bậc, viên dài ra thì chữ dời theo.
        TextMeshProUGUI patternText = Label(pill.transform, "Pattern", "Pattern #042", BodyFontBold, 40f, new Color32(0xF3, 0xE3, 0xC3, 0xFF), TextAlignmentOptions.MidlineLeft);
        patternText.rectTransform.anchorMin = patternText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        patternText.rectTransform.pivot = new Vector2(0f, 0.5f);
        patternText.rectTransform.sizeDelta = new Vector2(420f, 68f);
        patternText.rectTransform.anchoredPosition = new Vector2(26f, 0f);

        TextMeshProUGUI nameText = Label(info, "Name", "Sapphire Tide", TitleFont, 124f, Color.white, TextAlignmentOptions.Left);
        ApplyGoldGradient(nameText);
        nameText.enableAutoSizing = true;
        nameText.fontSizeMin = 70f;
        nameText.fontSizeMax = 124f;
        nameText.gameObject.AddComponent<LayoutElement>().preferredHeight = 150f;
        TextMeshProUGUI description = Label(info, "Description", "", BodyFont, 40f, new Color32(0xF3, 0xE3, 0xC3, 0xFF), TextAlignmentOptions.TopLeft);
        description.textWrappingMode = TextWrappingModes.Normal;

        // Góc phải dưới, trong tầm ngón cái.
        RectTransform buttons = Group(safe, "Buttons");
        buttons.anchorMin = buttons.anchorMax = buttons.pivot = new Vector2(1f, 0f);
        buttons.sizeDelta = new Vector2(888f, 176f);
        buttons.anchoredPosition = new Vector2(0f, 20f);
        Button later = Plate(buttons, "LaterButton", "Wood", "Later", new Color32(0xF3, 0xE3, 0xC3, 0xFF), 0f, 360f, out TextMeshProUGUI laterText);
        Button use = Plate(buttons, "UseButton", "Gold", "Use now", new Color32(0x2A, 0x14, 0x08, 0xFF), 388f, 500f, out TextMeshProUGUI useText);

        RectTransform hint = Group(safe, "Hint");
        hint.anchorMin = Vector2.zero;
        hint.anchorMax = new Vector2(1f, 0f);
        hint.pivot = new Vector2(0.5f, 0f);
        hint.sizeDelta = new Vector2(0f, 60f);
        hint.anchoredPosition = new Vector2(0f, 30f);
        TextMeshProUGUI hintText = Label(hint, "Text", "Tap to skip", BodyFont, 38f, IvoryText, TextAlignmentOptions.Center);
        StretchFull(hintText.rectTransform);

        Set(so, "canvasRect", canvas); Set(so, "safeArea", safe); Set(so, "fade", fade); Set(so, "flash", flash);
        Set(so, "scrim", scrimImage.gameObject.AddComponent<CanvasGroup>());
        Set(so, "info", info.GetComponent<CanvasGroup>()); Set(so, "buttons", buttons.GetComponent<CanvasGroup>()); Set(so, "hint", hint.GetComponent<CanvasGroup>());
        Set(so, "pill", pill); Set(so, "pillText", pillText); Set(so, "patternText", patternText); Set(so, "nameText", nameText); Set(so, "descriptionText", description);
        Set(so, "hintText", hintText); Set(so, "useText", useText); Set(so, "laterText", laterText);
        Set(so, "tapArea", tap); Set(so, "useButton", use); Set(so, "laterButton", later);
    }

    static Image Cover(Transform parent, string name, Color color)
    {
        var image = CreateImage(parent, name, color).GetComponent<Image>();
        image.raycastTarget = false;
        StretchFull(image.rectTransform);
        return image;
    }

    static RectTransform Group(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        go.GetComponent<CanvasGroup>().blocksRaycasts = false; // chạm lên chữ vẫn bỏ qua được
        return (RectTransform)go.transform;
    }

    static TextMeshProUGUI Label(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI label = CreateTMPText(parent, name, text, font, size, color, alignment);
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

    static Button Plate(RectTransform parent, string name, string plate, string text, Color color, float x, float width, out TextMeshProUGUI label)
    {
        Button button = CreatePlateButton(parent, name, LoadSprite("Plates/T_UI_Plate_" + plate + ".png"), text, color, 50f, out RectTransform rect);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.sizeDelta = new Vector2(width, 176f);
        rect.anchoredPosition = new Vector2(x, 0f);
        label = button.GetComponentInChildren<TextMeshProUGUI>();
        label.font = BodyFontBold;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return button;
    }
}
