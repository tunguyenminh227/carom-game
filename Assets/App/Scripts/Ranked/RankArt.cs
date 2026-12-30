using UnityEngine;

/// <summary>Ảnh huy hiệu theo bậc (Art/UI/Ranks), xếp theo số của <see cref="RankLadder"/>. Dựng bằng RankedUiBuilder.</summary>
public class RankArt : ScriptableObject
{
    public Sprite[] badges, banners, rods;

    static RankArt instance;

    public static RankArt Instance => instance != null ? instance : instance = Resources.Load<RankArt>("Ranked/RankArt");
}
