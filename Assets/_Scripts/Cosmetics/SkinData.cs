using UnityEngine;

[CreateAssetMenu(menuName = "Skin Data")]
public class SkinData : ScriptableObject
{
    public ESkinUnlockType unlockType = ESkinUnlockType.Coins;
    public int cost;
    public string displayName;
    public Sprite fillSprite;
    public Sprite headSprite;
    public Sprite bodySprite;
    public Sprite handSprite;
}
