
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ShieldHitbox : MonoBehaviour
{
    [Header("Shield Settings")]
    [SerializeField] private PlayerController player;
    [SerializeField] private float blockAngle = 120f;
    [SerializeField] private float blockedDamageMultiplier = 0f;
    
    private Collider hitbox;

    private void Awake()
    {
        hitbox = GetComponent<Collider>();
        hitbox.isTrigger = true;

        if (player == null) player = GetComponentInParent<PlayerController>();
    }

    public bool CanBlock(Vector3 attackerPosition)
    {
        if (player == null || !player.IsBlocking) return false;

        Vector3 direction = attackerPosition - player.transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f) return true;

        float angle = Vector3.Angle(player.transform.forward, direction);
        return angle <= blockAngle * 0.5f;
    }

    public float CalculateDamage(float damage, Vector3 attackerPosition)
    {
        return CanBlock(attackerPosition) ? damage * blockedDamageMultiplier : damage;
    }
}
