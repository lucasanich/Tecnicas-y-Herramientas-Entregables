using UnityEngine;

[CreateAssetMenu(fileName="EnemyStats", menuName="Game/Stats/Enemy")]
public class EnemyStatsSO : ScriptableObject
{
    [Header("Vida")]
    public int maxHealth = 50;

    [Header("Visión (cono)")]
    public float visionDistance = 8f;
    [Range(1f,180f)] public float visionAngle = 90f;
    public float eyeHeight = 1.5f;
    public bool requireLineOfSight = true;
    public LayerMask obstructionMask = ~0;

    [Header("Chase")]
    public float moveSpeed = 2.5f;
    public float rotationSharpness = 10f;

    [Header("Stamina del jugador")]
    public float staminaDrainPerSecond = 1f;
}
