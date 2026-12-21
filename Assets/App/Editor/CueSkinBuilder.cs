using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Dựng 6 cây cơ của màn Cây cơ (task 61): prefab, vật liệu tạm và ảnh xem trước.
///
/// Model 5 cây mới là task 62, chưa có. Trong lúc chờ, mỗi cây là prefab variant của prefab
/// <c>Cue</c> (cùng mesh <c>Carom_Cue.fbx</c>, cùng gốc ở đầu cơ, cơ theo +Z), chỉ thay vật liệu
/// ở phần ống cầm, thân có khảm và các vòng bằng vật liệu TẠM tô màu theo prototype
/// (<c>Art/CaromCue/Materials/Tam/</c>: màu đơn, hoặc PNG sẵn có nhân màu; không node procedural).
/// Task 62 thay bằng cách ghi đè các file vật liệu đó, hoặc đổi Visual trong từng variant
/// (giữ gốc prefab ở đầu cơ, cơ theo +Z).
///
/// Prefab nằm ở <c>Resources/Cues/Cue_&lt;Asset&gt;.prefab</c>, ảnh ở
/// <c>Resources/Cues/T_UI_Cue_&lt;Asset&gt;.png</c> để <see cref="CueCatalog"/> đọc theo id.
/// Ảnh là ảnh chụp chính prefab (nhìn ngang, nền trong suốt), nên đổi vật liệu thì chạy lại.
/// Chạy lại không đổi GUID: vật liệu, prefab và ảnh đã có thì ghi đè tại chỗ.
/// </summary>
public static class CueSkinBuilder
{
    const string BasePrefabPath = "Assets/App/Prefabs/Cue.prefab";
    const string ResourcesFolder = "Assets/App/Resources/Cues";
    const string MaterialsFolder = "Assets/App/Art/CaromCue/Materials/Tam";
    const string MaterialsSource = "Assets/App/Art/CaromCue/Materials/";

    /// <summary>Màu tạm theo prototype (CueEn.dc.html): ống cầm, thân có khảm, vòng.</summary>
    sealed class Skin
    {
        public string Asset;
        /// <summary>MAT_Butt_Walnut (ống cầm): màu đơn, bỏ ảnh màu, giữ normal map vân gỗ.</summary>
        public Color Sleeve;
        /// <summary>MAT_Butt_Inlay (thân có khảm mũi nhọn): giữ ảnh khảm, nhân với màu này.</summary>
        public Color InlayTint;
        /// <summary>MAT_Decorative_Rings (các vòng): giữ ảnh, nhân với màu này.</summary>
        public Color RingTint;
    }

    static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

    // Walnut Classic là cây hiện có, không thay vật liệu.
    static readonly Skin[] Skins =
    {
        new Skin { Asset = "IvoryCrown", Sleeve = Hex("#efe6d2"), InlayTint = Hex("#fff8ec"), RingTint = Hex("#e8c47c") },
        new Skin { Asset = "BurgundyVelvet", Sleeve = Hex("#3d0b14"), InlayTint = Hex("#b2394d"), RingTint = Hex("#f0cf86") },
        new Skin { Asset = "EmeraldFelt", Sleeve = Hex("#0f2e21"), InlayTint = Hex("#3f9a70"), RingTint = Hex("#e8d8a8") },
        new Skin { Asset = "EbonyNight", Sleeve = Hex("#0b0908"), InlayTint = Hex("#4a4644"), RingTint = Hex("#c9ccd3") },
        new Skin { Asset = "GoldenEra", Sleeve = Hex("#7a5420"), InlayTint = Hex("#e2b252"), RingTint = Hex("#fff0c2") },
    };

    [MenuItem("Carom/Cây cơ/Dựng prefab và ảnh (task 61)")]
    public static void BuildAll()
    {
        EnsureFolder(ResourcesFolder);
        EnsureFolder(MaterialsFolder);

        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
        if (basePrefab == null)
        {
            Debug.LogError("Không thấy " + BasePrefabPath);
            return;
        }

        var prefabs = new List<GameObject>();
        foreach (CueCatalog.Cue cue in CueCatalog.All)
        {
            Skin skin = System.Array.Find(Skins, s => s.Asset == cue.Asset);
            string prefabPath = ResourcesFolder + "/Cue_" + cue.Asset + ".prefab";
            BuildVariant(basePrefab, skin, prefabPath);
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

    static void BuildVariant(GameObject basePrefab, Skin skin, string prefabPath)
    {
        var overrides = new Dictionary<string, Material>();
        if (skin != null)
        {
            overrides["MAT_Butt_Walnut"] = MakeMaterial("MAT_Butt_Walnut", skin.Asset + "_Sleeve", skin.Sleeve, keepBaseMap: false);
            overrides["MAT_Butt_Inlay"] = MakeMaterial("MAT_Butt_Inlay", skin.Asset + "_Inlay", skin.InlayTint, keepBaseMap: true);
            overrides["MAT_Decorative_Rings"] = MakeMaterial("MAT_Decorative_Rings", skin.Asset + "_Rings", skin.RingTint, keepBaseMap: true);
        }

        // Dựng trong scene xem trước để không đụng scene đang mở.
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, scene);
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

    /// <summary>Vật liệu tạm: bản sao vật liệu gốc, đổi màu. Đã có file thì ghi đè, giữ GUID.</summary>
    static Material MakeMaterial(string sourceName, string suffix, Color color, bool keepBaseMap)
    {
        var source = AssetDatabase.LoadAssetAtPath<Material>(MaterialsSource + sourceName + ".mat");
        var material = new Material(source) { name = "MAT_Cue_" + suffix };
        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);
        if (!keepBaseMap)
        {
            material.SetTexture("_BaseMap", null);
            material.SetTexture("_MainTex", null);
        }

        string path = MaterialsFolder + "/MAT_Cue_" + suffix + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
        EditorUtility.CopySerialized(material, existing);
        existing.name = Path.GetFileNameWithoutExtension(path);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(material);
        return existing;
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
