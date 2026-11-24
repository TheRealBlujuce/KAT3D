
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerAnimationController))]
public class PlayerController : MonoBehaviour
{
    [Header("Player Settings")]
    public float moveSpeed = 2f;
    public float sprintSpeed = 4f;
    public float jumpSpeed = 14f;
    public float moveSpeedMultiplier = 4f;
    public float sprintSpeedMultiplier = 8f;
    public float maxMoveSpeed = 8f;
    public float maxSprintSpeed = 8f;
    public float gravity = -4f;
    public float turnSpeed = 2.5f;
    public float attackCooldown = 0.4f;
    private float currentSpeedMultiplier;
    private float verticalVelocity;
    [SerializeField] private float currentMoveSpeed;
    [SerializeField] private bool isMoving;
    [SerializeField] private bool isJumping;

    [Header("Player Control Settings")]
    private PlayerInput playerInput;
    private Vector2 moveVector;
    private Vector2 lookVector;
    private CharacterController actor;
    private bool jumpPressed;
    private bool isSprinting;
    private bool CanSprint => moveVector.y > 0.1f; //&& Mathf.Abs(moveVector.x) < 0.5f;
    [SerializeField] private bool isBlocking;
    [SerializeField] private bool canMove = true;
    [SerializeField] private bool canAttack = true;

    [Header("Camera")]
    private CameraController camController;
    public CameraController CamController => camController;
    [SerializeField] private Transform cameraTransform;

    [Header("Knockback")]
    [SerializeField] private float knockbackForce = 5f;
    [SerializeField] private float knockbackDuration = 0.2f;
    [SerializeField] private float knockbackDecay = 15f;
    private Vector3 knockbackVelocity;
    private float knockbackEndTime;
    private bool isKnockedBack;
    public bool IsKnockedBack => isKnockedBack;

    // Other References
    private PlayerAnimationController playerAnimator;
    private PlayerInteraction playerInteraction;

    // Public state for animation controller
    public Vector2 MoveInput => moveVector;
    public bool IsMoving => isMoving;
    public bool IsSprinting => isSprinting && CanSprint && !isBlocking && canMove;
    public bool IsBlocking => isBlocking;
    public bool IsJumping => isJumping;
    public bool CanAttack => canAttack;
    public bool IsAttacking => !canAttack;
    public bool CanBlockDamage => isBlocking && !IsAttacking;
    public bool CanMove => canMove;
    public bool CanInteract => canMove && !playerHealth.IsDead && !IsAttacking;

    private PlayerHealth playerHealth;

    private void Awake()
    {
        actor = GetComponent<CharacterController>();
        playerHealth = GetComponent<PlayerHealth>();
        playerAnimator = GetComponent<PlayerAnimationController>();
        camController = GetComponentInChildren<CameraController>();
        playerInput = new PlayerInput();
        playerInteraction = GetComponent<PlayerInteraction>();

        playerInput.Player.Move.performed += OnMove;
        playerInput.Player.Move.canceled += OnStop;
        playerInput.Player.Look.performed += OnLook;
        playerInput.Player.Look.canceled += OnLook;

        playerInput.Player.Jump.performed += ctx =>
        {
            if (actor.isGrounded) jumpPressed = true;
        };

        playerInput.Player.Sprint.performed += ctx =>
        {
            if (!isBlocking) isSprinting = true;
        };

        playerInput.Player.Sprint.canceled += ctx => isSprinting = false;

        playerInput.Player.Attack.performed += ctx =>
        {
            if (actor.isGrounded && canAttack) OnAttack();
        };

        playerInput.Player.Block.performed += OnBlock;
        playerInput.Player.Block.canceled += OnBlockStop;

        playerInput.Player.Interact.performed += OnInteract;

    }

    private void Start()
    {
        isMoving = false;
        canMove = true;
        canAttack = true;
        currentSpeedMultiplier = moveSpeedMultiplier;
        playerHealth.onDeath.AddListener(HandleDeath);
    }

    private void OnEnable() { playerInput?.Enable(); }
    private void OnDisable() { playerInput?.Disable(); }

    private void OnMove(InputAction.CallbackContext context)
    {
        moveVector = context.ReadValue<Vector2>();
        isMoving = true;
    }

    private void OnStop(InputAction.CallbackContext context)
    {
        moveVector = Vector2.zero;
        isMoving = false;
    }

    private void OnLook(InputAction.CallbackContext context) { lookVector = context.ReadValue<Vector2>(); }

    private void OnAttack()
    {
        if (!canAttack) return;

        if (playerAnimator.TryAttack())
        {
            canAttack = false;
            isSprinting = false;
            camController.SetDefaultDistance();
        }
    }

    // Called by PlayerAnimationController
    public void FinishAttack() { canAttack = true; }

    private void OnBlock(InputAction.CallbackContext context)
    {
        isBlocking = true;
        camController.FindTarget();
        playerAnimator.StartBlocking();
    }

    private void OnBlockStop(InputAction.CallbackContext context)
    {
        isBlocking = false;
        camController.ClearTarget();
        playerAnimator.StopBlocking();
    }

    private void OnInteract(InputAction.CallbackContext context)
    {
        // Debug.Log("Interacting!");
        playerInteraction?.TryInteract();
    }

    private void Update()
    {
        if(playerHealth.IsDead) { return; }
        
        MoveCharacter();
        HandleGravityAndJump();
        HandleLookRotation();
        HandleCameraDistance();
        HandleKnockback();
    }

    private void MoveCharacter()
    {
        Vector2 target;
        float targetSpeed;

        if (canMove)
        {
            if (isMoving)
            {
                if (isSprinting && CanSprint)
                {
                    target = Vector2.Lerp(moveVector.normalized,moveVector.normalized * maxSprintSpeed,sprintSpeed * Time.deltaTime);
                    currentSpeedMultiplier = sprintSpeedMultiplier;
                    targetSpeed = maxSprintSpeed;
                    currentMoveSpeed = Mathf.Clamp(currentMoveSpeed,0,maxSprintSpeed);
                }
                else
                {
                    float speedLimit = isBlocking ? maxMoveSpeed - 2f : maxMoveSpeed;
                    target = Vector2.Lerp(moveVector.normalized,moveVector.normalized * speedLimit,moveSpeed * Time.deltaTime);
                    targetSpeed = speedLimit;
                    currentSpeedMultiplier = moveSpeedMultiplier;
                    currentMoveSpeed = Mathf.Clamp(currentMoveSpeed,0,maxMoveSpeed);
                }
            }
            else
            {
                target = Vector2.Lerp(moveVector.normalized,Vector2.zero,moveSpeed * Time.deltaTime);
                targetSpeed = 0f;
            }

            currentMoveSpeed = Mathf.Lerp(currentMoveSpeed,targetSpeed,currentSpeedMultiplier * Time.deltaTime);
            if (currentMoveSpeed <= 0.1f) currentMoveSpeed = 0f;
            moveVector = Vector2.Lerp(moveVector,target,moveSpeed * Time.deltaTime);
            moveVector = Vector2.ClampMagnitude(moveVector,maxMoveSpeed);
        }
        else
        {
            isSprinting = false;
            moveVector = Vector2.zero;
        }

        HandlePlayerMove();
    }

    private void HandlePlayerMove()
    {
        Vector3 direction = transform.forward * moveVector.y + transform.right * moveVector.x;
        Vector3 velocity = isKnockedBack ? knockbackVelocity : direction * currentMoveSpeed;
        velocity.y = verticalVelocity;
        actor.Move(velocity * Time.deltaTime);
    }

    private void HandleGravityAndJump()
    {
        if (actor.isGrounded)
        {
            if (verticalVelocity < 0)
            {
                verticalVelocity = -2f;
                isJumping = false;
            }

            if (jumpPressed) StartCoroutine(DoJump());
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    private IEnumerator DoJump()
    {
        jumpPressed = false;
        isJumping = true;
        verticalVelocity = jumpSpeed;
        playerAnimator.StartJump();
        yield return new WaitForSeconds(0.4f);
        playerAnimator.StopJump();
    }

    private void HandleLookRotation()
    {
        if (camController.IsTargeting)
        {
            Vector3 direction = camController.CurrentTarget.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation,targetRotation,1f - Mathf.Exp(-12f * Time.deltaTime));
            }

            return;
        }

        float yaw = lookVector.x * turnSpeed;
        Quaternion targetRot = Quaternion.Euler(0f,transform.eulerAngles.y + yaw,0f);
        transform.rotation = Quaternion.Slerp(transform.rotation,targetRot,1f - Mathf.Exp(-12f * Time.deltaTime));
    }

    private void HandleCameraDistance()
    {
        if (camController.IsTargeting)
        {
            camController.SetDistance(camController.TargetingDistance);
            camController.SetHeight(camController.TargetingHeight);
            camController.SetShoulderOffset(camController.TargetingShoulder);
        }
        else
        {
            if (isBlocking)
            {
                camController.SetDistance(camController.TargetingDistance);
                camController.SetHeight(camController.TargetingHeight);
                camController.SetShoulderOffset(camController.TargetingShoulder);
            }
            else if (isMoving && isSprinting && CanSprint)
            {
                camController.SetDistance(camController.SprintDistance);
                camController.SetShoulderOffset(camController.TargetingShoulder);
            }
            else
            {
                camController.SetDefaultDistance();
                camController.SetDefaultHeight();
                camController.SetDefaultShoulderOffset();
            }
        }
    }

    private void HandleKnockback()
    {
        if (!isKnockedBack) return;

        if (Time.time >= knockbackEndTime)
        {
            isKnockedBack = false;
            knockbackVelocity = Vector3.zero;
            return;
        }

        knockbackVelocity = Vector3.MoveTowards(knockbackVelocity,Vector3.zero,knockbackDecay * Time.deltaTime);
    }

    public void ApplyKnockback(Vector3 attackerPosition)
    {
        Vector3 direction = transform.position - attackerPosition;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) direction = -transform.forward;

        knockbackVelocity = direction.normalized * knockbackForce;
        knockbackEndTime = Time.time + knockbackDuration;
        isKnockedBack = true;
        isSprinting = false;
        currentMoveSpeed = 0f;
    }

    public PlayerInput GetPlayerInput() { return playerInput; }
    public Vector2 GetLookInput() { return lookVector; }

    private void HandleDeath()
    {
        playerInput.Disable();
        moveVector = Vector2.zero;
        lookVector = Vector2.zero;
        isMoving = false;
        isSprinting = false;
        isBlocking = false;
        canMove = false;
        canAttack = false;
        camController.ClearTarget();
        StopAllCoroutines();
    }
}