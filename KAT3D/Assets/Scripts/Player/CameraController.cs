
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform cameraTransform;

    [Header("Settings")]
    [SerializeField] private float distance = 4f;
    [SerializeField] private float height = 2f;
    [SerializeField] private float shoulderOffset = 0.5f;
    [SerializeField] private float cameraSprintDistance = 8f;
    public float SprintDistance => cameraSprintDistance;

    private float currentDistance;
    private float currentHeight;
    private float currentShoulderOffset;

    [Header("Smoothing")]
    [SerializeField] private float positionSharpness = 12f;
    [SerializeField] private float rotationSharpness = 10f;

    [Header("Z-Targeting")]
    [SerializeField] private float targetingRange = 12f;
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private float targetingDistance = 5f;
    [SerializeField] private float targetingHeight = 2.5f;
    [SerializeField] private float targetingShoulder = 2.5f;

    public float TargetingHeight => targetingHeight;
    public float TargetingDistance => targetingDistance;
    public float TargetingShoulder => targetingShoulder;

    [Header("Target Switching")]
    [SerializeField] private float switchCooldown = 0.3f;
    [SerializeField] private float switchThreshold = 0.6f;

    private float lastSwitchTime;
    private bool switchInputReleased = true;

    [Header("Camera Shake")]
    [SerializeField] private float defaultShakeIntensity = 0.15f;
    [SerializeField] private float defaultShakeDuration = 0.2f;
    [SerializeField] private float defaultShakeFrequency = 25f;
    [SerializeField] private float rotationShakeMultiplier = 2f;

    [Header("Camera Collision")]
    [SerializeField] private LayerMask collisionLayers;
    [SerializeField] private float collisionRadius = 0.25f;
    [SerializeField] private float collisionPadding = 0.1f;
    [SerializeField] private float collisionReturnSpeed = 8f;
    [SerializeField] private float collisionPivotHeight = 1.5f;

    private float collisionDistance;
    private bool wasColliding;

    private float shakeIntensity;
    private float shakeDuration;
    private float shakeTime;
    private float shakeFrequency;
    private float shakeSeed;
    private Vector3 shakeOffset;
    private Quaternion shakeRotation = Quaternion.identity;

    private PlayerController playerController;

    // Other variables and References
    private Transform currentTarget;

    public bool IsTargeting => currentTarget != null;
    public Transform CurrentTarget => currentTarget;

    private Vector3 positionVelocity;

    private void Start()
    {
        playerController = player.GetComponent<PlayerController>();
        currentDistance = distance;
        currentHeight = height;
        currentShoulderOffset = shoulderOffset;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void LateUpdate()
    {
        cameraTransform.position -= shakeOffset;
        cameraTransform.rotation *= Quaternion.Inverse(shakeRotation);
        shakeOffset = Vector3.zero;
        shakeRotation = Quaternion.identity;

        if (currentTarget != null)
        {
            EnemyController enemy = currentTarget.GetComponentInParent<EnemyController>();

            if (enemy == null || enemy.IsDead)
            {
                FindTarget(currentTarget);
            }
            else if (!currentTarget.gameObject.activeInHierarchy || Vector3.Distance(player.position, currentTarget.position) > targetingRange)
            {
                ClearTarget();
            }
        }

        if (currentTarget != null)
        {
            HandleTargetSwitching();
            HandleTargetingCamera();
        }
        else HandleCameraFollow();

        UpdateCameraShake();
    }

    private void HandleCameraFollow()
    {
        Vector3 targetPosition = player.position - player.forward * currentDistance + Vector3.up * currentHeight + player.right * currentShoulderOffset;

        targetPosition = HandleCameraCollision(targetPosition);

        if (wasColliding)
        {
            cameraTransform.position = targetPosition;
            positionVelocity = Vector3.zero;
        }
        else
        {
            cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position,targetPosition,ref positionVelocity,1f / positionSharpness);
        }

        Quaternion targetRotation = Quaternion.LookRotation(player.forward,Vector3.up);
        cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation,targetRotation,1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
    }

    private void HandleTargetingCamera()
    {
        if (currentTarget == null) return;
        HandleCameraFollow();
    }

    private void HandleTargetSwitching()
    {
        if (currentTarget == null || playerController == null) return;

        float lookX = playerController.GetLookInput().x;

        if (Mathf.Abs(lookX) < 0.2f)
        {
            switchInputReleased = true;
            return;
        }

        if (!switchInputReleased || Mathf.Abs(lookX) < switchThreshold ||
            Time.time < lastSwitchTime + switchCooldown) return;

        SwitchTarget(Mathf.Sign(lookX));
        lastSwitchTime = Time.time;
        switchInputReleased = false;
    }

    private void SwitchTarget(float direction)
    {
        Collider[] targets = Physics.OverlapSphere(player.position, targetingRange, targetLayer);

        Transform bestTarget = null;
        float bestAngle = Mathf.Infinity;

        Vector3 currentDirection = currentTarget.position - player.position;
        currentDirection.y = 0f;

        foreach (Collider target in targets)
        {
            EnemyController enemy = target.GetComponentInParent<EnemyController>();

            if (enemy == null || enemy.IsDead || enemy.transform == currentTarget) continue;

            Vector3 targetDirection = enemy.transform.position - player.position;
            targetDirection.y = 0f;

            if (targetDirection.sqrMagnitude < 0.001f) continue;

            float angle = Vector3.SignedAngle(currentDirection, targetDirection, Vector3.up);

            if (Mathf.Sign(angle) != direction || Mathf.Abs(angle) < 1f) continue;

            if (Mathf.Abs(angle) < bestAngle)
            {
                bestAngle = Mathf.Abs(angle);
                bestTarget = enemy.transform;
            }
        }

        if (bestTarget != null) SetTarget(bestTarget);
    }

    private void SetTarget(Transform newTarget)
    {
        if (currentTarget == newTarget) return;

        if (currentTarget != null)
        {
            EnemyController previousEnemy = currentTarget.GetComponentInParent<EnemyController>();
            if (previousEnemy != null) previousEnemy.SetTargeted(false);
        }

        currentTarget = newTarget;

        if (currentTarget != null)
        {
            EnemyController newEnemy = currentTarget.GetComponentInParent<EnemyController>();

            if (newEnemy != null && !newEnemy.IsDead)
                newEnemy.SetTargeted(true);
        }
    }

    public void ToggleTarget()
    {
        if (currentTarget != null) ClearTarget();
        else FindTarget();
    }

    public void FindTarget(Transform excludedTarget = null)
    {
        Collider[] targets = Physics.OverlapSphere(player.position, targetingRange, targetLayer);

        Transform nearestTarget = null;
        float nearestDistance = Mathf.Infinity;

        foreach (Collider target in targets)
        {
            EnemyController enemy = target.GetComponentInParent<EnemyController>();

            if (enemy == null || enemy.IsDead || enemy.transform == excludedTarget) continue;

            float distanceToTarget = Vector3.Distance(player.position, enemy.transform.position);

            if (distanceToTarget < nearestDistance)
            {
                nearestDistance = distanceToTarget;
                nearestTarget = enemy.transform;
            }
        }

        SetTarget(nearestTarget);
        switchInputReleased = false;
    }

    public void ClearTarget()
    {
        SetTarget(null);
        switchInputReleased = true;
        lastSwitchTime = 0f;
    }

    public void ShakeCamera() { ShakeCamera(defaultShakeIntensity,defaultShakeDuration,defaultShakeFrequency); }

    public void ShakeCamera(float intensity,float duration) { ShakeCamera(intensity,duration,defaultShakeFrequency); }

    public void ShakeCamera(float intensity,float duration,float frequency)
    {
        if (intensity <= 0f || duration <= 0f) return;

        shakeIntensity = Mathf.Max(shakeIntensity,intensity);
        shakeDuration = duration;
        shakeTime = duration;
        shakeFrequency = Mathf.Max(0.01f,frequency);
        shakeSeed = Random.Range(0f,1000f);
    }

    private void UpdateCameraShake()
    {
        // Remove the previous frame's shake before applying a new offset.
        // cameraTransform.position -= shakeOffset;
        // cameraTransform.rotation *= Quaternion.Inverse(shakeRotation);
        // shakeOffset = Vector3.zero;
        // shakeRotation = Quaternion.identity;

        if (shakeTime <= 0f) return;

        shakeTime = Mathf.Max(0f,shakeTime - Time.unscaledDeltaTime);
        float strength = shakeIntensity * (shakeTime / shakeDuration);
        float time = Time.unscaledTime * shakeFrequency;

        float x = Mathf.PerlinNoise(shakeSeed,time) * 2f - 1f;
        float y = Mathf.PerlinNoise(shakeSeed + 100f,time) * 2f - 1f;
        float rotation = (Mathf.PerlinNoise(shakeSeed + 200f,time) * 2f - 1f) * strength * rotationShakeMultiplier;

        shakeOffset = cameraTransform.right * x * strength + cameraTransform.up * y * strength;
        shakeRotation = Quaternion.Euler(0f,0f,rotation);

        cameraTransform.position += shakeOffset;
        cameraTransform.rotation *= shakeRotation;

        if (shakeTime <= 0f) shakeIntensity = 0f;
    }

    private Vector3 HandleCameraCollision(Vector3 desiredPosition)
    {
        Vector3 pivot = player.position + Vector3.up * collisionPivotHeight;
        Vector3 direction = desiredPosition - pivot;
        float desiredDistance = direction.magnitude;

        if (desiredDistance < 0.001f) return desiredPosition;

        direction /= desiredDistance;

        float targetDistance = desiredDistance;
        bool isColliding = Physics.SphereCast(pivot,collisionRadius,direction,out RaycastHit hit,desiredDistance,collisionLayers,QueryTriggerInteraction.Ignore);

        if (isColliding) targetDistance = Mathf.Max(0f,hit.distance - collisionPadding);

        if (isColliding)
        {
            collisionDistance = targetDistance;
            wasColliding = true;
        }
        else
        {
            if (wasColliding) collisionDistance = Mathf.MoveTowards(collisionDistance,desiredDistance,collisionReturnSpeed * Time.deltaTime);
            else collisionDistance = desiredDistance;

            if (Mathf.Abs(collisionDistance - desiredDistance) < 0.01f) wasColliding = false;
        }

        return pivot + direction * collisionDistance;
    }

    public void StopCameraShake()
    {
        shakeTime = 0f;
        shakeIntensity = 0f;
    }

    public void SetDistance(float newDist)
    {
        currentDistance = newDist;
    }

    public void SetHeight(float newHeight)
    {
        currentHeight = newHeight;
    }

    public void SetShoulderOffset(float newHeight)
    {
        currentShoulderOffset = newHeight;
    }

    public void SetDefaultHeight()
    {
        currentHeight = height;
    }

    public void SetDefaultDistance()
    {
        currentDistance = distance;
    }

    public void SetDefaultShoulderOffset()
    {
        currentShoulderOffset = shoulderOffset;
    }

}
