
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Animator))]
public class EnemyAnimationController : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private float movementSmoothTime = 0.1f;
    [SerializeField] private float movementTransitionTime = 0.1f;
    [SerializeField] private float attackTransitionTime = 0.05f;
    [SerializeField] private float hitTransitionTime = 0.05f;
    [SerializeField] private float deathTransitionTime = 0.1f;

    [Header("Animation States")]
    [SerializeField] private string movementState = "Movement";
    [SerializeField] private string attackState = "Attack";
    [SerializeField] private string guardState = "Guard";
    [SerializeField] private string hitState = "Hit";
    [SerializeField] private string deathState = "Death";

    [Header("Combat Animation")]
    [SerializeField] private bool useHitReaction = true;
    [SerializeField, Min(1)] private int attackAnimationCount = 1;
    [SerializeField] private EnemyAttackHitbox attackHitbox;
    public void EnableAttackHitbox() { attackHitbox?.EnableHitbox(); }
    public void DisableAttackHitbox() { attackHitbox?.DisableHitbox(); }

    private int nextAttackIndex;

    private EnemyController enemy;
    private NavMeshAgent agent;
    private Animator animController;

    private bool attackInProgress;
    private bool hitInProgress;
    private bool isDead;

    public bool IsAttacking => attackInProgress;
    public bool IsHit => hitInProgress;
    public Animator Animator => animController;

    private void Awake()
    {
        enemy = GetComponentInParent<EnemyController>();
        agent = GetComponentInParent<NavMeshAgent>();
        animController = GetComponent<Animator>();
        attackHitbox = enemy.AttackHitbox;

        if (enemy == null || agent == null || animController == null)
        {
            Debug.LogError($"{name}: Missing EnemyController, NavMeshAgent, or Animator.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        animController.SetFloat("x", 0f);
        animController.SetFloat("y", 0f);
        animController.SetFloat("attackAnim", 0f);
        animController.SetBool("isAttacking", false);
        animController.SetBool("isGuarding", false);
        animController.SetBool("isDead", false);
    }

    private void Update()
    {
        if (isDead) return;

        UpdateMovementAnimation();
        UpdateStateAnimation();
    }

    private void LateUpdate()
    {
        if (isDead || animController.IsInTransition(0)) return;

        AnimatorStateInfo state = animController.GetCurrentAnimatorStateInfo(0);

        if (attackInProgress && state.IsName(attackState) && state.normalizedTime >= 0.98f) FinishAttack();
        if (hitInProgress && state.IsName(hitState) && state.normalizedTime >= 0.98f) FinishHit();
    }

    private void UpdateMovementAnimation()
    {
        Vector3 velocity = agent.isOnNavMesh && !enemy.IsKnockedBack ? agent.velocity : Vector3.zero;
        Vector3 localVelocity = enemy.transform.InverseTransformDirection(velocity);

        float x = localVelocity.x / Mathf.Max(agent.speed, 0.01f);
        float y = localVelocity.z / Mathf.Max(agent.speed, 0.01f);

        animController.SetFloat("x", Mathf.Clamp(x, -1f, 1f), movementSmoothTime, Time.deltaTime);
        animController.SetFloat("y", Mathf.Clamp(y, -1f, 1f), movementSmoothTime, Time.deltaTime);
    }

    private void UpdateStateAnimation()
    {
        if (attackInProgress || hitInProgress) return;

        if (enemy.IsGuarding)
        {
            PlayState(guardState);
            return;
        }

        PlayState(movementState);
    }

    private void PlayState(string state)
    {
        if (!animController.IsInTransition(0) && animController.GetCurrentAnimatorStateInfo(0).IsName(state)) return;
        if (animController.IsInTransition(0) && animController.GetNextAnimatorStateInfo(0).IsName(state)) return;

        animController.CrossFadeInFixedTime(state, movementTransitionTime, 0);
    }

    public bool TryAttack()
    {
        if (isDead || attackInProgress || hitInProgress) return false;

        attackInProgress = true;
        animController.SetFloat("attackAnim", nextAttackIndex);
        animController.SetBool("isAttacking", true);
        animController.CrossFadeInFixedTime(attackState, attackTransitionTime, 0, 0f);

        nextAttackIndex = (nextAttackIndex + 1) % Mathf.Max(1, attackAnimationCount);
        return true;
    }

    public void AttackHit()
    {
        if (isDead || !attackInProgress) return;

        // TODO: Apply melee damage or spawn projectile.
    }

    public void FinishAttack()
    {
        if (!attackInProgress) return;

        attackInProgress = false;
        animController.SetBool("isAttacking", false);
        animController.CrossFadeInFixedTime(movementState, movementTransitionTime, 0);
    }

    public void FinishHit()
    {
        if (!hitInProgress) return;

        hitInProgress = false;
        animController.ResetTrigger("onHit");
        animController.CrossFadeInFixedTime(movementState, movementTransitionTime, 0);
        DisableAttackHitbox();
    }

    public void StartAttackLunge()
    {
        enemy?.StartAttackLunge();
    }

    public void StopAttackLunge()
    {
        enemy?.StopAttackLunge();
    }

    public void StartGuard()
    {
        if (isDead || attackInProgress || hitInProgress) return;

        animController.SetBool("isGuarding", true);
        animController.CrossFadeInFixedTime(guardState, movementTransitionTime);
    }

    public void StopGuard()
    {
        animController.SetBool("isGuarding", false);
    }

    public void PlayHit()
    {
        if (isDead || !useHitReaction) return;

        attackInProgress = false;
        hitInProgress = true;
        DisableAttackHitbox();

        animController.SetBool("isAttacking", false);
        animController.SetTrigger("onHit");
        animController.CrossFadeInFixedTime(hitState, hitTransitionTime, 0, 0f);
    }

    public void PlayDeath()
    {
        if (isDead) return;

        isDead = true;
        attackInProgress = false;
        hitInProgress = false;

        DisableAttackHitbox();
        animController.SetBool("isDead", true);
        animController.SetBool("isAttacking", false);
        animController.SetBool("isGuarding", false);
        animController.CrossFadeInFixedTime(deathState, deathTransitionTime, 0, 0f);
    }
}
