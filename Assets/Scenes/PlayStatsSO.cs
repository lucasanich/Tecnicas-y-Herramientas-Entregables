using UnityEngine;

[CreateAssetMenu(fileName="PlayerStats", menuName="Game/Stats/Player")]
public class PlayerStatsSO : ScriptableObject
{
    [Header("Vida")]
    public int maxHealth = 100;

    [Header("Stamina")]
    public int maxStamina = 10;
    public float staminaRegenPerSecond = 1f;

    [Header("Movimiento")]
    public float moveSpeed = 4f;
    public float rotationSharpness = 12f;
}
