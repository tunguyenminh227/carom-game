using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Đặt cây cơ đang dùng (<see cref="CueCatalog.Equipped"/>) vào scene lúc chạy (task 61), không
/// phải sửa scene: mỗi lần nạp scene, thay object gốc "Cue" (prefab Cue mặc định) bằng prefab của
/// cây đang dùng, ở đúng chỗ và hướng cũ, rồi báo <see cref="AimController"/> điều khiển cây mới.
///
/// Chỉ thay cả gốc prefab, không đụng mesh hay object con Visual (CLAUDE.md, Quy tắc model 3D).
/// Mọi prefab cây cơ đều có gốc ở đầu cơ, cơ theo +Z, nên vị trí mũi cơ và vật lý không đổi.
/// Ở Menu (cây cơ trang trí trên bàn) đổi cây trong màn Cây cơ thì thay ngay.
/// </summary>
public static class CueSkinSwapper
{
    const string CueRootName = "Cue";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        CueCatalog.Changed -= ApplyToLoadedScenes;
        CueCatalog.Changed += ApplyToLoadedScenes;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Apply(scene);

    static void ApplyToLoadedScenes()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++) Apply(SceneManager.GetSceneAt(i));
    }

    /// <summary>Thay cây cơ trong <paramref name="scene"/> bằng cây đang dùng nếu khác.</summary>
    public static void Apply(Scene scene)
    {
        // Chỉ lúc chơi: sự kiện tĩnh còn sống sau khi thoát Play nếu tắt domain reload.
        if (!Application.isPlaying || !scene.isLoaded) return;

        AimController aim = null;
        Transform current = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (aim == null) aim = root.GetComponentInChildren<AimController>(true);
            if (current == null && root.name == CueRootName) current = root.transform;
        }
        if (aim != null && aim.CueVisual != null) current = aim.CueVisual;
        if (current == null) return;

        CueCatalog.Cue cue = CueCatalog.Equipped;
        var marker = current.GetComponent<CueSkinMarker>();
        string currentId = marker != null ? marker.CueId : CueCatalog.DefaultId;
        int pattern = CueCatalog.EquippedPattern;
        if (currentId == cue.Id && (marker != null ? marker.Pattern : 0) == pattern) return;

        GameObject prefab = CueCatalog.LoadPrefab(cue);
        if (prefab == null)
        {
            Debug.LogWarning("Thiếu prefab Resources/Cues/Cue_" + cue.Asset + ", giữ cây cơ cũ. Chạy Carom/Cây cơ/Dựng prefab và ảnh.");
            return;
        }

        GameObject replacement = Object.Instantiate(prefab, current.parent);
        replacement.name = CueRootName;
        replacement.transform.SetPositionAndRotation(current.position, current.rotation);
        replacement.transform.localScale = current.localScale;
        if (replacement.transform.parent == null && replacement.scene != scene) SceneManager.MoveGameObjectToScene(replacement, scene);
        CuePattern.Apply(replacement, cue, pattern);
        var newMarker = replacement.AddComponent<CueSkinMarker>();
        newMarker.CueId = cue.Id;
        newMarker.Pattern = pattern;
        replacement.SetActive(current.gameObject.activeSelf);

        if (aim != null) aim.CueVisual = replacement.transform;
        Object.Destroy(current.gameObject);
    }
}
