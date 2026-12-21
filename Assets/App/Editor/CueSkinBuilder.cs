using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Dựng 6 cây cơ của màn Cây cơ: prefab, vật liệu và ảnh xem trước.
///
/// Mỗi cây là prefab variant của prefab <c>Cue</c> (gốc ở đầu cơ, cơ theo +Z), nên code và trục
/// giữ nguyên. Walnut Classic là chính <c>Cue</c>. 5 cây còn lại (task 62) có model riêng ở
/// <c>Art/Cue_&lt;Asset&gt;/</c> (<c>Models/Cue_&lt;Asset&gt;.fbx</c>, <c>Textures/</c>, <c>Materials/</c>),
/// xuất từ Blender cùng kiểu trục với <c>Carom_Cue.fbx</c> và cùng tên object con (Cue_Tip, Cue_Shaft…).
/// Variant thay mesh của từng object con bằng mesh cùng tên trong FBX của cây, và thay ba vật liệu
/// riêng của cây: <c>MAT_Cue_&lt;Asset&gt;_Forearm</c> (thân khảm và đoạn sát đầu cán), <c>_Grip</c>,
/// <c>_Rings</c> (vòng, đầu cán, vòng khớp). Thân trên, tip, ống nối, ferrule, đệm đuôi dùng chung
/// vật liệu của <c>Art/CaromCue/</c>. Vật liệu chỉ dùng ảnh PNG theo chuẩn URP
/// (<c>_BaseColor</c> sRGB, <c>_Normal</c>, <c>_MetallicSmoothness</c> tắt sRGB).
///
/// Prefab nằm ở <c>Resources/Cues/Cue_&lt;Asset&gt;.prefab</c>, ảnh ở
/// <c>Resources/Cues/T_UI_Cue_&lt;Asset&gt;.png</c> để <see cref="CueCatalog"/> đọc theo id.
/// Ảnh là ảnh chụp chính prefab (nhìn ngang, nền trong suốt), nên đổi model hay vật liệu thì chạy lại.
/// Chạy lại không đổi GUID: vật liệu, prefab và ảnh đã có thì ghi đè tại chỗ.
/// Chạy không mở cửa sổ: Unity -batchmode -executeMethod CueSkinBuilder.BuildAll
/// </summary>
public static class CueSkinBuilder
{
    const string BasePrefabPath = "Assets/App/Prefabs/Cue.prefab";
    const string ResourcesFolder = "Assets/App/Resources/Cues";
    const string ArtFolder = "Assets/App/Art/";
    const string SharedFolder = "Assets/App/Art/CaromCue/";

    /// <summary>Vật liệu của Carom_Cue mà cây mới thay, và phần thay (MAT_Cue_&lt;Asset&gt;_&lt;phần&gt;).</summary>
    static readonly Dictionary<string, string> PartOf = new Dictionary<string, string>
    {
        { "MAT_Butt_Inlay", "Forearm" }, { "MAT_Butt_Walnut", "Grip" }, { "MAT_Decorative_Rings", "Rings" },
    };

    /// <summary>Phần nào có normal map; phần nào lấy texture mẫu cài đặt nhập từ ảnh nào của Carom_Cue.</summary>
    static readonly Dictionary<string, (bool normal, string importLike)> Parts = new Dictionary<string, (bool, string)>
    {
        { "Forearm", (false, "Cue_Inlay") }, { "Grip", (true, "Cue_Walnut") }, { "Rings", (false, "Cue_Rings") },
    };

    [MenuItem("Carom/Cây cơ/Dựng prefab và ảnh")]
    public static void BuildAll()
    {
        EnsureFolder(ResourcesFolder);

        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
        if (basePrefab == null)
        {
            Debug.LogError("Không thấy " + BasePrefabPath);
            return;
        }

        var prefabs = new List<GameObject>();
        foreach (CueCatalog.Cue cue in CueCatalog.All)
        {
            string prefabPath = ResourcesFolder + "/Cue_" + cue.Asset + ".prefab";
            BuildVariant(basePrefab, cue.Asset, prefabPath);
            prefabs.Add(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
        }

        // Chụp hết rồi mới ghi file và nhập ảnh, khi scene chụp tạm đã đóng.
        List<byte[]> pngs = RenderPreviews(prefabs);
        for (int i = 0; i < pngs.Count; i++)
        {
            string pngPath = ResourcesFolder + "/T_UI_Cue_" + CueCatalog.All[i].Asset + ".png";
            File.WriteAllBytes(pngPath, pngs[i]);
            ImportAsSprite(pngPath);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Đã dựng " + CueCatalog.All.Length + " cây cơ trong " + ResourcesFolder);
    }

    static string ModelFolder(string asset) => ArtFolder + "Cue_" + asset + "/";

    static void BuildVariant(GameObject basePrefab, string asset, string prefabPath)
    {
        var meshes = new Dictionary<string, Mesh>();
        var overrides = new Dictionary<string, Material>();
        string fbx = ModelFolder(asset) + "Models/Cue_" + asset + ".fbx";
        bool hasModel = File.Exists(fbx);
        if (hasModel)
        {
            ImportModel(fbx);
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (o is Mesh m) meshes[m.name] = m;
            foreach (var pair in PartOf) overrides[pair.Key] = MakeMaterial(asset, pair.Value);
        }
        else if (asset != "WalnutClassic")
        {
            Debug.LogError("Thiếu model " + fbx);
        }

        // Dựng trong scene xem trước để không đụng scene đang mở.
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, scene);
            foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!hasModel) break;
                if (meshes.TryGetValue(filter.gameObject.name, out Mesh mesh)) filter.sharedMesh = mesh;
                else Debug.LogError(asset + ": FBX thiếu mesh " + filter.gameObject.name);
            }
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != null && overrides.TryGetValue(materials[i].name, out Material replacement))
                    {
                        materials[i] = replacement;
                        changed = true;
                    }
                }
                if (changed) renderer.sharedMaterials = materials;
            }
            PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>FBX của cây mới nhập giống Carom_Cue.fbx (Bake Axis Conversion, scale 1), không tạo vật liệu:
    /// prefab chỉ lấy mesh, vật liệu gán ở variant.</summary>
    static void ImportModel(string fbx)
    {
        var source = (ModelImporter)AssetImporter.GetAtPath(SharedFolder + "Models/Carom_Cue.fbx");
        var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
        importer.globalScale = source.globalScale;
        importer.useFileScale = source.useFileScale;
        importer.bakeAxisConversion = true;
        importer.importNormals = source.importNormals;
        importer.normalSmoothingAngle = source.normalSmoothingAngle;
        importer.importTangents = source.importTangents;
        importer.meshCompression = source.meshCompression;
        importer.meshOptimizationFlags = source.meshOptimizationFlags;
        importer.isReadable = source.isReadable;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importVisibility = false;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();
    }

    /// <summary>Vật liệu URP Lit của một phần: bản sao vật liệu Carom_Cue tương ứng, thay ảnh.
    /// Đã có file thì ghi đè, giữ GUID.</summary>
    static Material MakeMaterial(string asset, string part)
    {
        string sourceName = null;
        foreach (var pair in PartOf) if (pair.Value == part) sourceName = pair.Key;
        string tex = ModelFolder(asset) + "Textures/Cue_" + asset + "_" + part + "_";
        (bool hasNormal, string importLike) = Parts[part];

        Texture2D baseMap = ImportTexture(tex + "BaseColor.png", SharedFolder + "Textures/" + importLike + "_BaseColor.png", true, false);
        Texture2D msMap = ImportTexture(tex + "MetallicSmoothness.png", SharedFolder + "Textures/Cue_Walnut_MetallicSmoothness.png", false, false);
        Texture2D normal = hasNormal ? ImportTexture(tex + "Normal.png", SharedFolder + "Textures/Cue_Walnut_Normal.png", false, true) : null;

        var source = AssetDatabase.LoadAssetAtPath<Material>(SharedFolder + "Materials/" + sourceName + ".mat");
        string name = "MAT_Cue_" + asset + "_" + part;
        var material = new Material(source) { name = name };
        material.color = Color.white;
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", baseMap);
        material.SetTexture("_MainTex", baseMap);
        material.SetTexture("_MetallicGlossMap", msMap);
        material.SetFloat("_Smoothness", 1f);
        material.SetFloat("_SmoothnessTextureChannel", 0f);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.SetTexture("_BumpMap", normal);
        material.SetFloat("_BumpScale", 1f);
        if (normal != null) material.EnableKeyword("_NORMALMAP");
        else material.DisableKeyword("_NORMALMAP");

        string folder = ModelFolder(asset) + "Materials";
        EnsureFolder(folder);
        string path = folder + "/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
        EditorUtility.CopySerialized(material, existing);
        existing.name = name;
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(material);
        return existing;
    }

    /// <summary>Nhập ảnh với cài đặt của ảnh mẫu Carom_Cue (cỡ tối đa, nén, mipmap), rồi đặt đúng loại:
    /// màu sRGB, normal map, hay MetallicSmoothness tắt sRGB.</summary>
    static Texture2D ImportTexture(string path, string likePath, bool srgb, bool normalMap)
    {
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var like = (TextureImporter)AssetImporter.GetAtPath(likePath);
        var settings = new TextureImporterSettings();
        like.ReadTextureSettings(settings);
        importer.SetTextureSettings(settings);
        foreach (string platform in new[] { "Android", "iPhone", "Standalone" })
        {
            TextureImporterPlatformSettings p = like.GetPlatformTextureSettings(platform);
            p.name = platform;
            importer.SetPlatformTextureSettings(p);
        }
        TextureImporterPlatformSettings d = like.GetDefaultPlatformTextureSettings();
        importer.textureCompression = d.textureCompression;
        importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = srgb;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // Ảnh ngang 2048 × 128 (16:1): cây dài 1,40 m vừa khít chiều ngang.
    const int PreviewWidth = 2048, PreviewHeight = 128;
    /// <summary>Layer riêng lúc chụp, để camera chỉ thấy cây cơ, không thấy scene đang mở.</summary>
    const int CaptureLayer = 31;

    /// <summary>
    /// Chụp từng cây nhìn ngang, đầu cơ bên phải, nền trong suốt, trả về PNG. Dựng camera, đèn và cây
    /// trong một scene tạm mở thêm (không lưu), chỉ chụp layer <see cref="CaptureLayer"/>. Chụp hai lần
    /// trên nền đen và nền trắng rồi tính độ trong, để không phụ thuộc kênh alpha của pipeline.
    /// </summary>
    static List<byte[]> RenderPreviews(List<GameObject> prefabs)
    {
        var results = new List<byte[]>();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            var camGO = new GameObject("CueCaptureCamera");
            SceneManager.MoveGameObjectToScene(camGO, scene);
            Camera cam = camGO.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.cullingMask = 1 << CaptureLayer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 4f;

            Light key = CreateLight(scene, "Key", 1.3f, Quaternion.Euler(40f, -70f, 0f));
            Light fill = CreateLight(scene, "Fill", 0.5f, Quaternion.Euler(-25f, -120f, 0f));

            foreach (GameObject prefab in prefabs)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                go.transform.SetPositionAndRotation(new Vector3(0f, -50f, 0f), Quaternion.identity);
                Bounds bounds = default;
                bool any = false;
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CaptureLayer;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                {
                    if (!any) { bounds = r.bounds; any = true; }
                    else bounds.Encapsulate(r.bounds);
                }

                // Cơ theo +Z. Camera đứng bên +X nhìn sang −X: trục +Z (đầu cơ) nằm bên phải ảnh.
                cam.orthographicSize = bounds.size.z * 1.02f / ((float)PreviewWidth / PreviewHeight) / 2f;
                cam.transform.SetPositionAndRotation(bounds.center + Vector3.right * 2f, Quaternion.LookRotation(Vector3.left, Vector3.up));

                // Lần render đầu trong phiên (nhất là batchmode) có thể chưa nạp xong texture: chụp bỏ một lần.
                if (prefab == prefabs[0]) Render(cam, Color.black);
                Color[] onBlack = Render(cam, Color.black);
                Color[] onWhite = Render(cam, Color.white);
                var pixels = new Color[onBlack.Length];
                for (int i = 0; i < pixels.Length; i++)
                {
                    // Trên nền đen: c = a·màu. Trên nền trắng: c = a·màu + (1 − a).
                    float alpha = Mathf.Clamp01(1f - (onWhite[i].g - onBlack[i].g));
                    Color c = alpha > 0.001f ? onBlack[i] / alpha : Color.clear;
                    c.a = alpha;
                    pixels[i] = c;
                }
                var tex = new Texture2D(PreviewWidth, PreviewHeight, TextureFormat.RGBA32, false);
                tex.SetPixels(pixels);
                tex.Apply();
                results.Add(tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(go);
            }
            Object.DestroyImmediate(key.gameObject);
            Object.DestroyImmediate(fill.gameObject);
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
        return results;
    }

    static Light CreateLight(Scene scene, string name, float intensity, Quaternion rotation)
    {
        var go = new GameObject("CueCapture" + name);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.rotation = rotation;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = intensity;
        light.cullingMask = 1 << CaptureLayer;
        light.shadows = LightShadows.None;
        return light;
    }

    static Color[] Render(Camera cam, Color background)
    {
        var rt = RenderTexture.GetTemporary(PreviewWidth, PreviewHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.backgroundColor = background;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(PreviewWidth, PreviewHeight, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, PreviewWidth, PreviewHeight), 0, 0);
        tex.Apply();
        RenderTexture.active = previous;
        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);

        Color[] pixels = tex.GetPixels();
        Object.DestroyImmediate(tex);
        return pixels;
    }

    static void ImportAsSprite(string pngPath)
    {
        AssetDatabase.ImportAsset(pngPath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(pngPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.sRGBTexture = true;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    [MenuItem("Carom/Cây cơ/Mở hết để thử (chỉ máy này)")]
    static void GrantAllForTesting()
    {
        foreach (CueCatalog.Cue cue in CueCatalog.All) CueCatalog.Grant(cue);
        Debug.Log("Đã mở cả 6 cây cơ trong PlayerPrefs của Editor. Khoá lại: Carom/Cây cơ/Khoá lại như mới.");
    }

    [MenuItem("Carom/Cây cơ/Khoá lại như mới")]
    static void ResetForTesting()
    {
        CueCatalog.ResetOwnership();
        Debug.Log("Chỉ còn " + CueCatalog.Find(CueCatalog.DefaultId).NameEn + " mở và đang dùng.");
    }
}
