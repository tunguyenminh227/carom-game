using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ảnh đại diện tạm: chữ cái đầu của tên trên đĩa màu. Màu tính từ tên nên máy nào cũng giống nhau.</summary>
public class PlayerAvatar : MonoBehaviour
{
    static readonly Color32[] Colors =
    {
        new Color32(0x2F, 0x6B, 0x4F, 255), new Color32(0x2D, 0x5F, 0x93, 255), new Color32(0x8E, 0x3B, 0x2E, 255),
        new Color32(0x5B, 0x2D, 0x86, 255), new Color32(0x2F, 0x7F, 0x86, 255), new Color32(0x8A, 0x6A, 0x2A, 255)
    };

    [SerializeField] Image disc;
    [SerializeField] TextMeshProUGUI initials;

    public void Show(string playerName, bool isMe = false)
    {
        int sum = 0;
        foreach (char c in playerName) sum = sum * 31 + c & 0xFFFF;
        // Mình luôn màu xanh lá, người khác không dùng màu đó.
        disc.color = isMe ? Colors[0] : Colors[1 + sum % (Colors.Length - 1)];

        string[] words = playerName.Split(' ');
        string text = playerName.Length > 0 ? playerName.Substring(0, 1) : "?";
        if (words.Length > 1 && words[1].Length > 0) text += words[1][0];
        initials.text = text.ToUpperInvariant();
    }
}
