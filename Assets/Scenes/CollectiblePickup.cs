using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CollectiblePickup : MonoBehaviour
{
    public CollectibleSO data;              // arrastrá tu Scriptable Object acá
    public bool destroyOnPickup = true;     // se destruye al agarrar
    public AudioClip pickupSfx;             // opcional
    [Range(0f,1f)] public float sfxVolume = 0.8f;

    void Reset()
    {
        // Asegura que el collider sea Trigger
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        // Buscamos al jugador (usa tu PlayerController)
        var player = other.GetComponentInParent<PlayerController>();
        if (!player || !data) return;

        switch (data.type)
        {
            case CollectibleType.Heal:
                player.Heal(data.amount);
                Debug.Log($"Collected HEAL: +{data.amount} HP");
                break;

            case CollectibleType.Stamina:
                player.currentStamina = Mathf.Clamp(player.currentStamina + data.amount, 0, player.maxStamina);
                Debug.Log($"Collected STAMINA: +{data.amount}");
                break;

            case CollectibleType.KeyItem:
                Debug.Log($"Collected KEY ITEM: {data.displayName} ({data.id})");
                // acá podrías marcar flags en un GameManager, etc.
                break;
        }

        // SFX opcional
        if (pickupSfx)
            AudioSource.PlayClipAtPoint(pickupSfx, transform.position, sfxVolume);

        if (destroyOnPickup)
            Destroy(gameObject);
    }
}
