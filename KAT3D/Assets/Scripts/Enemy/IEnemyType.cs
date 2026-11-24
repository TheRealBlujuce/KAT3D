public enum EnemyState
{
    Idle,
    Chase,
    Attack,
    Guard,
    Reposition
}

public interface IEnemyType
{
    void Initialize(EnemyController enemy);

    // Choose the appropriate behavior each AI update.
    EnemyState GetNextState();

    // Execute behavior for the current state.
    void Tick(EnemyState state);

    // Called when the enemy enters a new state.
    void EnterState(EnemyState state);

    // Called when the enemy leaves a state.
    void ExitState(EnemyState state);
}
