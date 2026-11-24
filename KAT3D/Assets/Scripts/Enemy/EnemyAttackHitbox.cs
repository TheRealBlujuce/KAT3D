
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class EnemyAttackHitbox : MonoBehaviour
{
    [SerializeField] private EnemyController enemy;
    [SerializeField] private LayerMask playerLayers;

    private Collider hitbox;
    private readonly HashSet<PlayerHealth> hitTargets = new();
    private bool isActive;

    private void Awake()
    {
        hitbox = GetComponent<Collider>();
        hitbox.isTrigger = true;
        hitbox.enabled = false;
        if (enemy == null) enemy = GetComponentInParent<EnemyController>();
    }

    public void EnableHitbox()
    {
        hitTargets.Clear();
        isActive = true;
        hitbox.enabled = true;
    }

    public void DisableHitbox()
    {
        isActive = false;
        hitbox.enabled = false;
    }

    private void OnTriggerEnter(Collider other) { TryHit(other); }
    private void OnTriggerStay(Collider other) { TryHit(other); }

    private void TryHit(Collider other)
    {
        if (!isActive || enemy == null || enemy.IsDead) return;
        if ((playerLayers.value & (1 << other.gameObject.layer)) == 0) return;

        PlayerHurtbox hurtbox = other.GetComponent<PlayerHurtbox>();
        if (hurtbox == null || hurtbox.Health == null || hurtbox.Health.IsDead) return;

        PlayerHealth player = hurtbox.Health;
        if (!hitTargets.Add(player)) return;

        hurtbox.TakeDamage(enemy.AttackDamage, enemy.transform.position);
    }
}
