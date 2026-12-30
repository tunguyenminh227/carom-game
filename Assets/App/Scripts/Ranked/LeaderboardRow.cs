using TMPro;
using UnityEngine;

/// <summary>Một dòng của bảng xếp hạng ở màn Ranked.</summary>
public class LeaderboardRow : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI place, playerName, rankName, rating;
    [SerializeField] PlayerAvatar avatar;

    public void Show(string placeText, string displayName, int value, bool isMe)
    {
        place.text = placeText;
        playerName.text = displayName;
        rankName.text = RankLadder.Name(RankLadder.For(value)).ToUpper();
        rating.text = RankLadder.Format(value);
        avatar.Show(displayName, isMe);
    }
}
