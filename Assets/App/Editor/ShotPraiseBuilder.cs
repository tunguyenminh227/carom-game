using TMPro;
using UnityEditor;
using UnityEngine;
using static EditorUiKit;

/// <summary>
/// Chữ khen giữa bàn sau cú ăn điểm (task 60). <see cref="ShotHudBuilder"/> gọi <see cref="Create"/>
/// mỗi lần dựng lại giao diện trong trận, đặt sau cùng trong Canvas để chữ nằm trên mọi thứ.
/// Không nhận chạm. Vòng sáng, tia và hạt sao do <see cref="ShotPraise"/> tạo lúc chạy.
/// </summary>
public static class ShotPraiseBuilder
{
    /// <summary>Tâm chữ cao hơn giữa màn 50 (prototype: 20 px ở khung 960 x 432).</summary>
    const float CenterY = 50f;
    /// <summary>Độ lệch xuống của lớp nổi khối (prototype 5 px x 2,5).</summary>
    const float ExtrudeDrop = 12f;

    const string SfxRoot = "Assets/App/Audio/SFX/";
    static readonly string[] ClipNames = { "praise_nice_01", "praise_great_01", "praise_perfect_01", "praise_brilliant_01" };

    internal static void Create(Transform canvas, PuzzleSession session, ShotPlayer shotPlayer, CollisionSoundPlayer collisionSound)
    {
        var root = new GameObject("ShotPraise", typeof(RectTransform), typeof(CanvasGroup));
        root.transform.SetParent(canvas, false);
        root.transform.SetAsLastSibling();
        StretchFull(root.GetComponent<RectTransform>());
        var group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var fx = new GameObject("Fx", typeof(RectTransform));
        fx.transform.SetParent(root.transform, false);
        StretchFull(fx.GetComponent<RectTransform>());

        var textGO = new GameObject("Text", typeof(RectTransform));
        textGO.transform.SetParent(root.transform, false);
        var textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(2200f, 300f);
        textRect.anchoredPosition = new Vector2(0f, CenterY);

        // Chữ điền lúc chạy theo mức khen, nên không gắn bản dịch.
        TextMeshProUGUI extrude = CreatePraiseText(textGO.transform, "Extrude", new Color32(90, 21, 34, 255));
        extrude.rectTransform.anchoredPosition = new Vector2(0f, -ExtrudeDrop);
        TextMeshProUGUI face = CreatePraiseText(textGO.transform, "Face", Color.white);

        // Âm 2D, không phụ thuộc vị trí camera.
        var audio = root.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;

        var praise = root.AddComponent<ShotPraise>();
        var so = new SerializedObject(praise);
        so.FindProperty("session").objectReferenceValue = session;
        so.FindProperty("shotPlayer").objectReferenceValue = shotPlayer;
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("face").objectReferenceValue = face;
        so.FindProperty("extrude").objectReferenceValue = extrude;
        so.FindProperty("fxLayer").objectReferenceValue = fx.GetComponent<RectTransform>();
        so.FindProperty("collisionSound").objectReferenceValue = collisionSound;
        so.FindProperty("audioSource").objectReferenceValue = audio;
        SerializedProperty clips = so.FindProperty("clips");
        clips.arraySize = ClipNames.Length;
        for (int i = 0; i < ClipNames.Length; i++)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxRoot + ClipNames[i] + ".wav");
            if (clip == null) Debug.LogWarning("Thiếu âm thanh chữ khen " + ClipNames[i]);
            clips.GetArrayElementAtIndex(i).objectReferenceValue = clip;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static TextMeshProUGUI CreatePraiseText(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        StretchFull(tmp.rectTransform);
        tmp.text = "GREAT!";
        tmp.font = TitleFont;
        tmp.fontSize = 230;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.characterSpacing = 3;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        return tmp;
    }
}
