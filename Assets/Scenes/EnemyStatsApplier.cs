using UnityEngine;

[DisallowMultipleComponent]
public class EnemyStatsApplier : MonoBehaviour
{
    public EnemyAI enemy;        // arrastrá el Enemy (EnemyAI)
    public EnemyStatsSO stats;   // arrastrá el SO

    void Awake()
    {
        if (!enemy || !stats) return;

        enemy.maxHealth = stats.maxHealth;
        enemy.currentHealth = Mathf.Clamp(enemy.currentHealth, 0, stats.maxHealth);

        enemy.visionDistance = stats.visionDistance;
        enemy.visionAngle = stats.visionAngle;
        enemy.eyeHeight = stats.eyeHeight;
        enemy.requireLineOfSight = stats.requireLineOfSight;
        enemy.obstructionMask = stats.obstructionMask;

        enemy.moveSpeed = stats.moveSpeed;
        enemy.rotationSharpness = stats.rotationSharpness;

        enemy.staminaDrainPerSecond = stats.staminaDrainPerSecond;
    }
}
