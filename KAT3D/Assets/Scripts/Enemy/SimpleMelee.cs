
using UnityEngine;

public class SimpleMelee : MonoBehaviour, IEnemyType
{
    private EnemyController enemy;

    [Header("Melee Settings")]
    [SerializeField] private float stoppingDistance = 1.5f;
    [SerializeField] private float attackRangeBuffer = 0.3f;

    public void Initialize(EnemyController controller)
    {
        enemy = controller;
        enemy.Agent.stoppingDistance = stoppingDistance;
    }

    public EnemyState GetNextState()
    {
        if (enemy.Animator != null && enemy.Animator.IsHit) return EnemyState.Idle;
        if (enemy.Animator != null && enemy.Animator.IsAttacking) return EnemyState.Attack;
        if (!enemy.HasTargetMemory) return EnemyState.Idle;

        float distance = enemy.DistanceToTarget;
        float attackRange = enemy.AttackRange + attackRangeBuffer;

        if (distance <= attackRange) return EnemyState.Attack;
        return EnemyState.Chase;
    }

    public void EnterState(EnemyState state)
    {
        if (state == EnemyState.Idle || state == EnemyState.Attack) enemy.StopMoving();
    }

    public void Tick(EnemyState state)
    {
        switch (state)
        {
            case EnemyState.Chase:
                if (enemy.Target == null) break;
                enemy.MoveTo(enemy.CanSeeTarget ? enemy.Target.position : enemy.LastKnownTargetPosition);
                enemy.FaceTarget();
                break;

            case EnemyState.Attack:
                enemy.StopMoving();
                enemy.FaceTarget();

                if (enemy.CanAttack && enemy.Animator != null && !enemy.Animator.IsAttacking && !enemy.Animator.IsHit)
                {
                    if (enemy.Animator.TryAttack()) enemy.TryAttack();
                }
                break;
        }
    }

    public void ExitState(EnemyState state) { }
}
