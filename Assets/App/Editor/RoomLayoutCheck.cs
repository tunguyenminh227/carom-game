using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Kiểm tra bố cục phòng bida trong scene CaromTable: vùng trống quanh bàn chính và vị trí camera.</summary>
/// <remarks>
/// Chạy từ menu Carom/Kiểm tra phòng, hoặc batchmode:
/// <c>-executeMethod RoomLayoutCheck.RunBatch</c> (thoát mã 1 nếu có lỗi).
/// So từng tam giác của mesh phòng (theo hộp bao của tam giác) nên mesh lớn như tường không báo nhầm.
/// </remarks>
public static class RoomLayoutCheck
{
    const string ScenePath = "Assets/App/Scenes/CaromTable.unity";
    const string RoomName = "Room_Blockout";
    const string TableName = "CaromTable";

    /// <summary>Khoảng trống tối thiểu quanh mép ngoài bàn chính, cho người đứng và kéo cơ (m).</summary>
    const float Clearance = 1.5f;
    /// <summary>Vùng trống tính từ ngay trên sàn tới dưới đáy chụp đèn bàn (đáy chụp ở 1,76 m).</summary>
    const float ClearMinY = 0.02f, ClearMaxY = 1.7f;
    /// <summary>Khoảng hở thêm ngoài mặt phẳng cắt gần của camera tới mọi mặt của phòng (m).</summary>
    const float CameraMargin = 0.1f;

    /// <summary>Mesh nằm dưới vùng kiểm tra theo thiết kế, bỏ qua khi xét vùng trống.</summary>
    static readonly HashSet<string> ClearanceIgnore = new() { "SM_Room_Floor" };

    [MenuItem("Carom/Kiểm tra phòng")]
    static void RunMenu()
    {
        var errors = Check(out var report);
        Debug.Log(report);
        if (errors.Count == 0) Debug.Log("RoomLayoutCheck: đạt");
        foreach (var e in errors) Debug.LogError("RoomLayoutCheck: " + e);
    }

    public static void RunBatch()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var errors = Check(out var report);
        Debug.Log(report);
        foreach (var e in errors) Debug.LogError("RoomLayoutCheck: " + e);
        Debug.Log(errors.Count == 0 ? "RoomLayoutCheck: đạt" : $"RoomLayoutCheck: {errors.Count} lỗi");
        EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
    }

    /// <summary>Kiểm tra scene đang mở. Trả về danh sách lỗi, rỗng nếu đạt.</summary>
    public static List<string> Check(out string report)
    {
        var errors = new List<string>();
        var log = new System.Text.StringBuilder("RoomLayoutCheck\n");
        var room = GameObject.Find(RoomName);
        var table = FindRoot(TableName);
        var cam = Camera.main;
        if (room == null) errors.Add($"không thấy {RoomName} trong scene");
        if (table == null) errors.Add($"không thấy {TableName} trong scene");
        if (cam == null) errors.Add("không thấy camera có tag MainCamera");
        if (errors.Count > 0) { report = log.ToString(); return errors; }

        var tableBounds = RendererBounds(table);
        var clear = new Bounds();
        clear.SetMinMax(
            new Vector3(tableBounds.min.x - Clearance, ClearMinY, tableBounds.min.z - Clearance),
            new Vector3(tableBounds.max.x + Clearance, ClearMaxY, tableBounds.max.z + Clearance));
        log.AppendLine($"bàn chính {Fmt(tableBounds)}; vùng trống {Fmt(clear)}");

        var meshes = room.GetComponentsInChildren<MeshFilter>();
        var roomBounds = new Bounds(room.transform.position, Vector3.zero);
        foreach (var mf in meshes)
        {
            var r = mf.GetComponent<MeshRenderer>();
            if (r == null || mf.sharedMesh == null) continue;
            roomBounds.Encapsulate(r.bounds);
            if (ClearanceIgnore.Contains(mf.name)) continue;
            int hits = CountTriangles(mf, clear);
            float gap = Gap(r.bounds, tableBounds);
            log.AppendLine($"  {Path(mf.transform, room.transform)}: cách mép bàn {gap:F2} m, {hits} tam giác trong vùng trống");
            if (hits > 0) errors.Add($"{Path(mf.transform, room.transform)} lấn vùng trống {Clearance} m quanh bàn ({hits} tam giác)");
        }

        var p = cam.transform.position;
        var camBox = new Bounds(p, Vector3.one * 2 * (CameraMargin + cam.nearClipPlane));
        log.AppendLine($"camera {p}, near {cam.nearClipPlane}, phòng {Fmt(roomBounds)}");
        if (!roomBounds.Contains(p)) errors.Add($"camera {p} nằm ngoài phòng");
        foreach (var mf in meshes)
        {
            if (mf.sharedMesh == null) continue;
            int hits = CountTriangles(mf, camBox);
            if (hits > 0) errors.Add($"camera cách {Path(mf.transform, room.transform)} chưa tới {CameraMargin + cam.nearClipPlane:F2} m ({hits} tam giác)");
        }
        report = log.ToString();
        return errors;
    }

    static GameObject FindRoot(string name)
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == name) return go;
        return null;
    }

    static Bounds RendererBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    /// <summary>Đếm tam giác có hộp bao chạm hộp <paramref name="box"/> (tọa độ thế giới).</summary>
    static int CountTriangles(MeshFilter mf, Bounds box)
    {
        if (!mf.GetComponent<MeshRenderer>().bounds.Intersects(box)) return 0;
        var m = mf.sharedMesh;
        var v = m.vertices;
        var t = m.triangles;
        var w = mf.transform.localToWorldMatrix;
        int hits = 0;
        for (int i = 0; i < t.Length; i += 3)
        {
            var a = w.MultiplyPoint3x4(v[t[i]]);
            var tb = new Bounds(a, Vector3.zero);
            tb.Encapsulate(w.MultiplyPoint3x4(v[t[i + 1]]));
            tb.Encapsulate(w.MultiplyPoint3x4(v[t[i + 2]]));
            if (tb.Intersects(box)) hits++;
        }
        return hits;
    }

    /// <summary>Khoảng cách ngang (XZ) giữa hai hộp, 0 nếu chồng nhau.</summary>
    static float Gap(Bounds a, Bounds b)
    {
        float dx = Mathf.Max(0, Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x));
        float dz = Mathf.Max(0, Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z));
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static string Path(Transform t, Transform root)
    {
        var s = t.name;
        for (var p = t.parent; p != null && p != root; p = p.parent) s = p.name + "/" + s;
        return s;
    }

    static string Fmt(Bounds b) => $"({b.min.x:F2}, {b.min.y:F2}, {b.min.z:F2})…({b.max.x:F2}, {b.max.y:F2}, {b.max.z:F2})";
}
