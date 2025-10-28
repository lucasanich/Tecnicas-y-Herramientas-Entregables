using UnityEngine;

public enum CollectibleType { Heal, Stamina, KeyItem }

[CreateAssetMenu(fileName="Collectible", menuName="Game/Collectible")]
public class CollectibleSO : ScriptableObject
{
    public string id = "item_001";
    public string displayName = "Batería Roja";
    [TextArea] public string description = "Recupera stamina.";
    public Sprite icon;
    public CollectibleType type = CollectibleType.Stamina;
    public int amount = 3; // puntos de heal/stamina; KeyItem = cantidad simbólica
}
