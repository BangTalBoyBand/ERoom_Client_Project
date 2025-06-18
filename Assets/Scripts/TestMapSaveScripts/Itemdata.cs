using UnityEngine;

public enum ItemType
{
    Heal,
    Key,
    Tool
}

[CreateAssetMenu(menuName = "EscapeRoom/Item")]
public class ItemData : ScriptableObject
{
    public string itemName;
    public Sprite icon;
    public ItemType itemType;
    public int value; // Heal일 경우 회복량 등
}
