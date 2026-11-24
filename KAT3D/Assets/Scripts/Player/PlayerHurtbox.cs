
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PlayerHurtbox : MonoBehaviour
{
    private PlayerHealth playerHealth;

    public PlayerHealth Health => playerHealth;

    private void Awake()
    {
        playerHealth = GetComponentInParent<PlayerHealth>();

        Collider hitbox = GetComponent<Collider>();
        hitbox.isTrigger = true;
    }

    public void TakeDamage(float damage, Vector3 attackerPosition)
    {
        if (playerHealth == null || playerHealth.IsDead) return;

        playerHealth.TakeDamage(damage, attackerPosition);
    }
}
