using UnityEngine;

[DisallowMultipleComponent]
public class PlayerStatsApplier : MonoBehaviour
{
    public PlayerController player;   // arrastrá tu Player
    public PlayerStatsSO stats;       // arrastrá el SO

    void Awake()
    {
        if (!player || !stats) return;

        player.maxHealth = stats.maxHealth;
        player.currentHealth = Mathf.Clamp(player.currentHealth, 0, stats.maxHealth);

        player.maxStamina = stats.maxStamina;
        player.currentStamina = Mathf.Clamp(player.currentStamina, 0, stats.maxStamina);
        player.staminaRegenPerSecond = stats.staminaRegenPerSecond;

        player.moveSpeed = stats.moveSpeed;
        player.rotationSharpness = stats.rotationSharpness;
    }
}
