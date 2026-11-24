
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// [RequireComponent(typeof(NavMeshAgent))]

public class EnemyController : MonoBehaviour
{
    [Header("Enemy Settings")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Detection")]
    [SerializeField] private Transform target;
    [SerializeField] private float sightRange = 12f;
    [Range(0f, 360f)] [SerializeField] private float fieldOfView = 120f;
    [SerializeField] private float eyeHeight = 1.5f;
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float detectionInterval = 0.15f;
    [SerializeField] private float memoryDuration = 2f;

    [Header("Combat")]
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private float attackDamage = 10f;
    private Collider enemyCollider;
    [SerializeField] private float guardDamageMultiplier = 0.25f;
    [SerializeField] private EnemyAttackHitbox attackHitbox;
    public EnemyAttackHitbox AttackHitbox => attackHitbox;

    [Header("Melee Attack Lunge")]
    [SerializeField] private float attackLungeSpeed = 4f;
    [SerializeField] private float attackLungeDuration = 0.2f;
    [SerializeField] private float attackLungeMinDistance = 1.2f;

    private float attackLungeEndTime;
    private bool isAttackLunging;
    private Vector3 attackLungeDirection;

    [Header("Knockback")]
    [SerializeField] private float knockbackForce = 4f;
    [SerializeField] private float knockbackDecay = 12f;
    [SerializeField] private float knockbackDuration = 0.2f;
    private Vector3 knockbackVelocity;
    private float knockbackEndTime;
    private bool isKnockedBack;
    public bool IsKnockedBack => isKnockedBack;

    [Header("Invincibility Frames")]
    [SerializeField] private float invincibilityDuration = 0.5f;
    private float invincibilityEndTime;
    public bool IsInvincible => Time.time < invincibilityEndTime;

    [Header("Animation")]
    private EnemyAnimationController enemyAnimator;
    public EnemyAnimationController Animator => enemyAnimator;

    [Header("Healthbar")]
    [SerializeField] private GameObject healthbarObject;
    [SerializeField] private Image healthBarFill;
    [SerializeField] private bool hideHealthbarAtFull = true;
    private Camera mainCamera;

    [Header("Z-Target Icon")]
    [SerializeField] private GameObject targetIcon;
    public bool IsTargeted { get; private set; }

    [Header("Hitflash")]
    [SerializeField] private Material hitflashMaterial;
    [SerializeField] private Renderer[] flashRenderers;

    private readonly List<Material[]> originalMaterialArrays = new();
    private float flashEndTime;
    [SerializeField] private float flashDuration = 0.1f;

    private NavMeshAgent agent;
    private IEnemyType enemyType;

    private float currentHealth;
    private float nextAttackTime;
    private float nextDetectionTime;
    private float lastSeenTime = -Mathf.Infinity;
    private bool isDead;
    private bool isGuarding;
    private bool hasLineOfSight;

    private EnemyState currentState = EnemyState.Idle;

    public EnemyState CurrentState => currentState;
    public Transform Target => target;
    public NavMeshAgent Agent => agent;
    public Vector3 LastKnownTargetPosition { get; private set; }

    public float Health => currentHealth;
    public float MaxHealth => maxHealth;
    public float AttackRange => attackRange;
    public float AttackDamage => attackDamage;
    public float DistanceToTarget => target == null ? Mathf.Infinity : Vector3.Distance(transform.position, target.position);

    public bool HasLineOfSight => hasLineOfSight;
    public bool IsDead => isDead;
    public bool IsGuarding => isGuarding;
    public bool CanAttack => Time.time >= nextAttackTime;
    public bool CanSeeTarget => target != null && hasLineOfSight;
    public bool HasTargetMemory => target != null && Time.time - lastSeenTime <= memoryDuration;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyAnimator = GetComponentInChildren<EnemyAnimationController>();
        enemyCollider = GetComponent<Collider>();
        mainCamera = Camera.main;
        SetTargeted(false);

        if (attackHitbox == null) attackHitbox = GetComponentInChildren<EnemyAttackHitbox>(true);

        foreach (MonoBehaviour component in GetComponents<MonoBehaviour>())
        {
            if (component is IEnemyType type)
            {
                enemyType = type;
                break;
            }
        }

        currentHealth = maxHealth;
        agent.speed = moveSpeed;
        agent.updateRotation = false;

        InitializeMaterials();
        UpdateHealthbar();
    }

    private void Start()
    {
        if (enemyType == null)
        {
            Debug.LogError($"{name} has no IEnemyType component.", this);
            enabled = false;
            return;
        }

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        enemyType.Initialize(this);
        enemyType.EnterState(currentState);
    }

    private void Update()
    {
        UpdateHitflash();
        HandleKnockback();
        HandleAttackLunge();

        if (isDead || enemyType == null || isKnockedBack) return;

        if (Time.time >= nextDetectionTime)
        {
            UpdateDetection();
            nextDetectionTime = Time.time + detectionInterval;
        }

        EnemyState nextState = enemyType.GetNextState();
        ChangeState(nextState);
        enemyType.Tick(currentState);
    }

    private void LateUpdate()
    {
        if (mainCamera == null || isDead) return;

        if (healthbarObject != null)
            healthbarObject.transform.rotation = mainCamera.transform.rotation;

        if (targetIcon != null && IsTargeted)
            targetIcon.transform.rotation = mainCamera.transform.rotation;
    }

    public void ChangeState(EnemyState newState)
    {
        if (isDead || currentState == newState) return;

        enemyType.ExitState(currentState);
        currentState = newState;
        enemyType.EnterState(currentState);
    }

    private void UpdateDetection()
    {
        hasLineOfSight = false;
        if (target == null) return;

        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Vector3 destination = target.position + Vector3.up;
        Vector3 direction = destination - origin;
        float distance = direction.magnitude;

        if (distance > sightRange || distance < 0.001f) return;
        if (Physics.Raycast(origin, direction.normalized, distance, obstacleMask, QueryTriggerInteraction.Ignore)) return;

        hasLineOfSight = true;
        lastSeenTime = Time.time;
        LastKnownTargetPosition = target.position;
    }

    public void MoveTo(Vector3 position)
    {
        if (isDead || isKnockedBack || isAttackLunging || !agent.isOnNavMesh) return;

        agent.isStopped = false;
        agent.SetDestination(position);
    }

    public void StopMoving()
    {
        if (!agent.isOnNavMesh) return;

        agent.isStopped = true;
        agent.ResetPath();
    }

    public void FaceTarget()
    {
        if (target == null) return;
        FaceDirection(target.position - transform.position);
    }

    public void FaceDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;

        Quaternion rotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotation, 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime));
    }

    public bool TryAttack()
    {
        if (isDead || !CanAttack || target == null) return false;

        nextAttackTime = Time.time + attackCooldown + Random.Range(0.25f, 0.5f);
        return true;
    }

    public void SetGuarding(bool guarding)
    {
        isGuarding = guarding && !isDead;
    }

    public void TakeDamage(float damage, Vector3? attackerPosition = null)
    {
        if (isDead || IsInvincible || damage <= 0f) return;

        if (isGuarding) damage *= guardDamageMultiplier;
        if (damage <= 0f) return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);
        invincibilityEndTime = Time.time + invincibilityDuration;

        TriggerHitflash();
        UpdateHealthbar();

        if (currentHealth <= 0f)
        {
            Die();
            return;
        }

        StopAttackLunge();
        StopMoving();
        enemyAnimator?.PlayHit();

        if (attackerPosition.HasValue) ApplyKnockback(attackerPosition.Value);
    }

    private void UpdateHealthbar()
    {
        if (healthBarFill != null)
        {
            healthBarFill.fillAmount = maxHealth > 0f ? currentHealth / maxHealth : 0f;
            healthBarFill.fillAmount = Mathf.Clamp(healthBarFill.fillAmount, 0f, 1f);
        }

        if (healthbarObject != null)
        {
            bool visible = !hideHealthbarAtFull || currentHealth < maxHealth;
            healthbarObject.SetActive(visible && !isDead);
        }
    }

    private void InitializeMaterials()
    {
        originalMaterialArrays.Clear();
        if (flashRenderers == null || flashRenderers.Length == 0) flashRenderers = GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in flashRenderers)
        {
            if (renderer == null) { originalMaterialArrays.Add(null); continue; }
            originalMaterialArrays.Add(renderer.sharedMaterials);
        }
    }

    private void TriggerHitflash()
    {
        if (hitflashMaterial == null) return;

        flashEndTime = Time.time + flashDuration;

        for (int i = 0; i < flashRenderers.Length; i++)
        {
            Renderer renderer = flashRenderers[i];
            if (renderer == null) continue;

            Material[] flashMaterials = new Material[originalMaterialArrays[i].Length];
            for (int j = 0; j < flashMaterials.Length; j++) flashMaterials[j] = hitflashMaterial;

            renderer.sharedMaterials = flashMaterials;
        }
    }

    private void UpdateHitflash()
    {
        if (flashEndTime <= 0f || Time.time < flashEndTime) return;

        RestoreMaterials();
        flashEndTime = 0f;
    }

    private void RestoreMaterials()
    {
        for (int i = 0; i < flashRenderers.Length; i++)
        {
            if (flashRenderers[i] != null && originalMaterialArrays[i] != null)
                flashRenderers[i].sharedMaterials = originalMaterialArrays[i];
        }
    }

    private void ApplyKnockback(Vector3 attackerPosition)
    {
        if (!agent.isOnNavMesh) return;

        Vector3 direction = transform.position - attackerPosition;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) direction = -transform.forward;

        knockbackVelocity = direction.normalized * knockbackForce;
        knockbackEndTime = Time.time + knockbackDuration;
        isKnockedBack = true;

        agent.ResetPath();
        agent.isStopped = true;
        agent.updatePosition = true;
    }

    private void HandleKnockback()
    {
        if (!isKnockedBack) return;

        if (Time.time >= knockbackEndTime)
        {
            isKnockedBack = false;
            knockbackVelocity = Vector3.zero;
            agent.isStopped = false;
            return;
        }

        if (agent.isOnNavMesh) agent.Move(knockbackVelocity * Time.deltaTime);
        knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackDecay * Time.deltaTime);
    }

    public void StartAttackLunge()
    {
        if (isDead || isKnockedBack || target == null || !agent.isOnNavMesh) return;
        if (DistanceToTarget <= attackLungeMinDistance) return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f) return;

        attackLungeDirection = direction.normalized;
        attackLungeEndTime = Time.time + attackLungeDuration;
        isAttackLunging = true;

        StopMoving();
    }

    public void StopAttackLunge()
    {
        isAttackLunging = false;
    }

    private void HandleAttackLunge()
    {
        if (!isAttackLunging) return;

        if (isDead || isKnockedBack || Time.time >= attackLungeEndTime ||
            target == null || DistanceToTarget <= attackLungeMinDistance)
        {
            StopAttackLunge();
            return;
        }

        float remainingDistance = DistanceToTarget - attackLungeMinDistance;
        float movement = Mathf.Min(attackLungeSpeed * Time.deltaTime, remainingDistance);

        agent.Move(attackLungeDirection * movement);
    }

    private void Die()
    {
        isDead = true;
        isGuarding = false;
        isKnockedBack = false;
        knockbackVelocity = Vector3.zero;

        StopAttackLunge();
        SetTargeted(false);
        StopMoving();

        if (healthbarObject != null) { Destroy(healthbarObject); };
        if (agent != null) { Destroy(agent); }
        if (enemyCollider != null) { Destroy(enemyCollider); }

        attackHitbox?.DisableHitbox();
        enemyAnimator?.PlayDeath();

    }

    public void SetTargeted(bool targeted)
    {
        IsTargeted = targeted && !isDead;
        if (targetIcon != null) targetIcon.SetActive(IsTargeted);
    }

    private void OnDisable()
    {
        RestoreMaterials();
    }

    [ContextMenu("Test Damage")]
    private void TestDamage()
    {
        Vector3 attackerPosition = transform.position - transform.forward * 2f;
        TakeDamage(25f, attackerPosition);
    }
}
