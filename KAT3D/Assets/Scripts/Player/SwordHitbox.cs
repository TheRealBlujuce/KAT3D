
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class SwordHitbox : MonoBehaviour
{
    [Header("Sword Settings")]
    [SerializeField] private float damage = 25f;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private Transform owner;

    private CameraController cameraController;
    private Collider hitbox;
    private bool isActive;
    private readonly HashSet<EnemyController> hitEnemies = new();

    private void Awake()
    {
        hitbox = GetComponent<Collider>();
        hitbox.isTrigger = true;
        hitbox.enabled = false;

        if (owner == null)
        {
            PlayerController player = GetComponentInParent<PlayerController>();
            if (player != null) 
            {
                owner = player.transform;
                cameraController = player.CamController;
            }
        }

    
    }

    public void EnableHitbox()
    {
        hitEnemies.Clear();
        isActive = true;
        hitbox.enabled = true;
    }

    public void DisableHitbox()
    {
        isActive = false;
        hitbox.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryHit(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryHit(other);
    }

    private void TryHit(Collider other)
    {
        if (!isActive) return;
        if ((enemyLayers.value & (1 << other.gameObject.layer)) == 0) return;

        EnemyController enemy = other.GetComponentInParent<EnemyController>();
        if (enemy == null || enemy.IsDead || !hitEnemies.Add(enemy)) return;

        Vector3 attackerPosition = owner != null ? owner.position : transform.position;
        enemy.TakeDamage(damage,attackerPosition);
        cameraController?.ShakeCamera(0.2f,0.15f);
        ControllerRumble.Instance?.Rumble(0.25f,0.5f,0.12f);
    }

    private void OnDisable()
    {
        isActive = false;
        hitEnemies.Clear();
    }
}
