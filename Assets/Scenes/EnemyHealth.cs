using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    public int maxHealth = 50;
    public int currentHealth;

    void Awake() => currentHealth = maxHealth;

    public void TakeDamage(int damage)
    {
        currentHealth -= Mathf.Max(0, damage);
        Debug.Log($"{name} took {damage} dmg. HP={currentHealth}/{maxHealth}");
        if (currentHealth <= 0) Die();
    }

    void Die() => Destroy(gameObject);
}
