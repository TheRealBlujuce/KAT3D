
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform cameraTransform;

    [Header("Settings")]
    [SerializeField] private float distance = 4f;
    [SerializeField] private float height = 2f;
    [SerializeField] private float shoulderOffset = 0.5f;

    private float currentDistance;
    private float currentHeight;

    [Header("Smoothing")]
    [SerializeField] private float positionSharpness = 12f;
    [SerializeField] private float rotationSharpness = 10f;

    [Header("Z-Targeting")]
    [SerializeField] private float targetingRange = 12f;
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private float targetingDistance = 5f;
    [SerializeField] private float targetingHeight = 2.5f;

    [Header("Target Switching")]
    [SerializeField] private float switchCooldown = 0.3f;
    [SerializeField] private float switchThreshold = 0.6f;

    private float lastSwitchTime;
    private bool switchInputReleased = true;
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
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void LateUpdate()
    {
        if (currentTarget != null && (!currentTarget.gameObject.activeInHierarchy || Vector3.Distance(player.position, currentTarget.position) > targetingRange)) 
        {
            ClearTarget();
        }

        if (currentTarget != null) 
        {
            HandleTargetSwitching();
            HandleTargetingCamera();
        }
        else 
        {
            HandleCameraFollow();
        }
    }

    private void HandleCameraFollow()
    {

        Vector3 targetPosition = player.position - player.forward * currentDistance + Vector3.up * currentHeight + player.right * shoulderOffset;

        cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, targetPosition, ref positionVelocity, 1f / positionSharpness);

        Quaternion targetRotation = Quaternion.LookRotation(player.forward, Vector3.up);

        cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, targetRotation, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
    }

    private void HandleTargetingCamera()
    {
        if (currentTarget == null) return;

        Vector3 targetPosition = player.position - player.forward * currentDistance + Vector3.up * currentHeight + player.right * shoulderOffset;

        cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, targetPosition, ref positionVelocity, 1f / positionSharpness);

        Quaternion targetRotation = Quaternion.LookRotation(player.forward, Vector3.up);

        cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, targetRotation, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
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

        if (!switchInputReleased || Mathf.Abs(lookX) < switchThreshold || Time.time < lastSwitchTime + switchCooldown) return;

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
            if (target.transform == currentTarget) continue;

            Vector3 targetDirection = target.transform.position - player.position;
            targetDirection.y = 0f;

            if (targetDirection.sqrMagnitude < 0.001f) continue;

            float angle = Vector3.SignedAngle(currentDirection, targetDirection, Vector3.up);

            if (Mathf.Sign(angle) != direction || Mathf.Abs(angle) < 1f) continue;

            if (Mathf.Abs(angle) < bestAngle)
            {
                bestAngle = Mathf.Abs(angle);
                bestTarget = target.transform;
            }
        }

        if (bestTarget != null) currentTarget = bestTarget;
    }

    public void ToggleTarget()
    {
        if (currentTarget != null)
        {
            currentTarget = null;
            return;
        }

        FindTarget();
    }

    public void FindTarget()
    {
        Collider[] targets = Physics.OverlapSphere(player.position, targetingRange, targetLayer);

        Transform nearestTarget = null;
        float nearestDistance = Mathf.Infinity;

        foreach (Collider target in targets)
        {
            float distanceToTarget = Vector3.Distance(player.position,target.transform.position);

            if (distanceToTarget < nearestDistance)
            {
                nearestDistance = distanceToTarget;
                nearestTarget = target.transform;
            }
        }

        currentTarget = nearestTarget;
        switchInputReleased = false;
    }

    public void ClearTarget()
    {
        currentTarget = null;
        switchInputReleased = true;
        lastSwitchTime = 0f;
    }

    public void SetDistance(float newDist)
    {
        currentDistance = newDist;
    }

    public void SetHeight(float newHeight)
    {
        currentHeight = newHeight;
    }

    public void SetDefaultHeight()
    {
        currentHeight = height;
    }

    public void SetDefaultDistance()
    {
        currentDistance = distance;
    }
}
