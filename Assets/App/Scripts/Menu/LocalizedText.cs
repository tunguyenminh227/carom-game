using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chữ cố định có hai ngôn ngữ (task 57). Gắn cạnh TextMeshPro hoặc Text, tự đổi theo
/// <see cref="UiText.Language"/>. Các Editor script dựng giao diện tự gắn, xem UiTranslations.
/// </summary>
public class LocalizedText : MonoBehaviour
{
    [SerializeField] string english;
    [SerializeField] string vietnamese;

    void OnEnable()
    {
        UiText.Changed += Apply;
        Apply();
    }

    void OnDisable() => UiText.Changed -= Apply;

    void Apply()
    {
        string text = UiText.Pick(english, vietnamese);
        if (TryGetComponent(out TMP_Text tmp)) tmp.text = text;
        else if (TryGetComponent(out Text legacy)) legacy.text = text;
    }
}
