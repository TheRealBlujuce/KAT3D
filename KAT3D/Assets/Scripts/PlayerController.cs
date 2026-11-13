using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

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
    public float cameraSprintDistance = 8f;
    public float cameraCombatDistance = 6f;
    private float currentSpeedMultiplier;

    private float verticalVelocity;
    [SerializeField] private float currentMoveSpeed = 0f;
    [SerializeField] private bool isMoving;
    [SerializeField] private bool isJumping;

    // Controls
    [Header("Player Control Settings")]
    private PlayerInput playerInput;
    private Vector2 moveVector;
    private Vector2 lookVector;
    private CharacterController actor;
    private bool jumpPressed;
    private bool isSprinting;
    [SerializeField] private bool isBlocking;
    private bool attackPressed;
    [SerializeField] private bool canMove;
    [SerializeField] private bool canAttack;

    private CameraController camController;
    [SerializeField] private Transform cameraTransform;

    // Animation
    [Header("Animation")]
    public float smoothAnimTime = 10f; // tweak this
    [SerializeField] private float maxTiltAngle = 15f;
    [SerializeField] private float tiltSpeed = 10f;
    [SerializeField] private float maxTurnAngle = 15f;
    [SerializeField] private Transform playerModel;
    private Animator animController;
    private float animX;
    private float animY;
    private Coroutine attackCoroutine;
    [SerializeField] private float attackBufferTime = 0.3f;
    private float lastAttackInputTime = -Mathf.Infinity;
    private bool attackInProgress = false;

    [Header("Shield Animation Settings")]
    [SerializeField] private Vector3 minShieldSize = new Vector3(0.2f, 0.2f, 0.2f);
    [SerializeField] private Vector3 maxShieldSize = new Vector3(0.5f, 0.5f, 0.5f);
    [SerializeField] private float shieldScaleSpeed = 10f;

    private Vector3 targetShieldSize;

    [Header("Weapon References")]
    public Transform wepHolder;
    public Transform scabbared;
    public Transform shieldHolder;
    //public Transform hipShieldHolder;
    public GameObject sword;
    public GameObject shield;
    

    private void Awake()
    {
        playerInput = new PlayerInput();

        playerInput.Player.Move.performed += OnMove;
        playerInput.Player.Move.canceled += OnStop;

        playerInput.Player.Look.performed += OnLook;
        playerInput.Player.Look.canceled += OnLook;

        playerInput.Player.Jump.performed += ctx => { if(actor.isGrounded) { jumpPressed = true; } };
        playerInput.Player.Sprint.performed += ctx => { if(!isBlocking) { isSprinting = true; } };
        playerInput.Player.Sprint.canceled += ctx => isSprinting = false;

        playerInput.Player.Attack.performed += ctx => { if(actor.isGrounded) { attackPressed = true; OnAttack(); } };
        playerInput.Player.Block.performed += OnBlock;
        playerInput.Player.Block.canceled += OnBlockStop;

    }

    private void Start()
    {
        animController = GetComponentInChildren<Animator>();
        actor = GetComponent<CharacterController>();
        camController = GetComponentInChildren<CameraController>();
        isMoving = false;
        canMove = true;
        canAttack = true;
        
        animController.SetFloat("speedMult", 1f);
        animController.SetFloat("attackSpeedMult", 1f);
        SetSwordInScabbard();
        shieldHolder.transform.localScale = minShieldSize;
        DecreaseShieldSize();
    }

    private void OnEnable() => playerInput.Enable();
    private void OnDisable() => playerInput.Disable();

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

    private void OnLook(InputAction.CallbackContext context)
    {
        lookVector = context.ReadValue<Vector2>();
    }

    private void OnAttack()
    {
        lastAttackInputTime = Time.time;

        if (attackInProgress) return;

        attackCoroutine = StartCoroutine(DoAttack());
    }

    private void OnBlock(InputAction.CallbackContext context)
    {
        isBlocking = true;
        isSprinting = false;
        camController.FindTarget();
        animController.SetBool("isSprinting", false);
        animController.SetFloat("attackSpeedMult", 0.75f);
        IncreaseShieldSize();
    }

    private void OnBlockStop(InputAction.CallbackContext context)
    {
        isBlocking = false;
        camController.ClearTarget();
        animController.SetFloat("attackSpeedMult", 1f);
        DecreaseShieldSize();
    }

    private void Update()
    {
        MoveCharacter();
        HandleGravityAndJump();
        HandleLookRotation();
        AnimatePlayer();
        HandleShieldSize();
    }

    private void MoveCharacter()
    {
        Vector2 target;
        float targetSpeed;

        if (canMove){
            if (isMoving){
                switch(isSprinting)
                {
                    case true:
                            target = Vector2.Lerp(moveVector.normalized, moveVector.normalized * maxSprintSpeed, sprintSpeed * Time.deltaTime);
                            currentSpeedMultiplier = sprintSpeedMultiplier;
                            targetSpeed = maxSprintSpeed;
                            camController.SetDistance(cameraSprintDistance);
                            currentMoveSpeed = Mathf.Clamp(currentMoveSpeed, 0, maxSprintSpeed);
                            animController.SetFloat("speedMult", 1.5f);
                            animController.SetBool("isSprinting", true);
                    break;
                    case false:
                        if (!isBlocking)
                        {
                            target = Vector2.Lerp(moveVector.normalized, moveVector.normalized * maxMoveSpeed, moveSpeed * Time.deltaTime);
                            targetSpeed = maxMoveSpeed;
                            animController.SetFloat("speedMult", 1f);
                        }
                        else
                        {
                            target = Vector2.Lerp(moveVector.normalized, moveVector.normalized * (maxMoveSpeed-2), moveSpeed * Time.deltaTime);
                            targetSpeed = (maxMoveSpeed-2);
                            animController.SetFloat("speedMult", 0.75f);
                        }

                        currentSpeedMultiplier = moveSpeedMultiplier;
                        camController.SetDefaultDistance();
                        currentMoveSpeed = Mathf.Clamp(currentMoveSpeed, 0, maxMoveSpeed);
                        
                        animController.SetBool("isSprinting", false);
                    break;
                }
            }
            else
            {
                camController.SetDefaultDistance();
                target = Vector2.Lerp(moveVector.normalized, Vector2.zero, moveSpeed * Time.deltaTime);      
                targetSpeed = 0f;
            }

            currentMoveSpeed = Mathf.Lerp(currentMoveSpeed, targetSpeed, currentSpeedMultiplier * Time.deltaTime );
            
            
            if (currentMoveSpeed <= 0.1f) { currentMoveSpeed = 0f; }

            moveVector = Vector2.Lerp(moveVector, target, moveSpeed * Time.deltaTime);
            moveVector = Vector2.ClampMagnitude(moveVector, maxMoveSpeed);

            HandlePlayerMove();
        }
        else
        {
            isSprinting = false;
            animController.SetBool("isSprinting", false);
            moveVector = Vector2.zero;
        }
    }

    private void HandlePlayerMove()
    {
        Vector3 direction =
            transform.forward * moveVector.y +
            transform.right * moveVector.x;


        Vector3 velocity = direction * currentMoveSpeed;

        velocity.y = verticalVelocity;

        actor.Move(velocity * Time.deltaTime);
    }

    private void HandleGravityAndJump()
    {
        if (actor.isGrounded)
        {
            // Keep grounded
            if (verticalVelocity < 0)
            {    
                verticalVelocity = -2f;
                isJumping = false;
            }

            if (jumpPressed)
            {
                StartCoroutine(DoJump());
            }

        }

        // Apply gravity every frame
        verticalVelocity += gravity * Time.deltaTime;
    }

    private IEnumerator DoJump()
    {
        // Debug.Log("Jumping!"); 
        animController.SetTrigger("doJump");
        jumpPressed = false;
        
        isJumping = true;
        verticalVelocity = jumpSpeed;
        
        animController.SetBool("isJumping", true);

        yield return new WaitForSeconds(0.4f);

        animController.SetBool("isJumping", false);
        animController.ResetTrigger("doJump");
    }

    private IEnumerator DoAttack()
    {
        attackInProgress = true;

        while (true)
        {
            canAttack = false;
            attackPressed = false;
            isSprinting = false;
            SetSwordInHand();
            camController.SetDefaultDistance();

            float attackValue = animController.GetFloat("attackAnim");
            attackValue = attackValue == 0f ? 1f : 0f;

            animController.SetFloat("attackAnim", attackValue);
            animController.ResetTrigger("doAttack");
            animController.SetTrigger("doAttack");
            animController.SetBool("isAttacking", true);

            lastAttackInputTime = -Mathf.Infinity;

            float attackStartTime = Time.time;
            float attackMoveSpeed = 14f;
            float attackMoveDuration = 0.2f;
            float elapsedTime = 0f;

            Vector3 attackDirection = transform.forward;

            if (isBlocking)
            {
                while (elapsedTime < attackMoveDuration)
                {
                    float deltaTime = Time.deltaTime;
                    float progress = Mathf.Clamp01(elapsedTime / attackMoveDuration);
                    float speedMultiplier = 1f - Mathf.SmoothStep(0f, 1f, progress);
                    Vector3 movement = attackDirection * attackMoveSpeed * speedMultiplier * deltaTime;

                    actor.Move(movement);

                    elapsedTime += deltaTime;

                    yield return null;
                }
            }

            // Wait until the Animator actually enters Attack.
            yield return new WaitUntil(() => animController.GetCurrentAnimatorStateInfo(0).IsName("Attack") && !animController.IsInTransition(0));

            // Wait until the attack animation reaches its end.
            yield return new WaitUntil(() => animController.GetCurrentAnimatorStateInfo(0).normalizedTime >= 0.5f);

            // Respect the minimum attack cooldown.
            yield return new WaitForSeconds(attackCooldown);

            animController.SetBool("isAttacking", false);

            // Wait until the Animator finishes transitioning out of Attack.
            yield return new WaitUntil(() => !animController.GetCurrentAnimatorStateInfo(0).IsName("Attack") && !animController.IsInTransition(0));

            // Start another attack if the player pressed Attack recently.
            if (Time.time - lastAttackInputTime <= attackBufferTime) continue;

            break;
        }

        canAttack = true;
        attackInProgress = false;
        attackCoroutine = null;

        if (!isBlocking) SetSwordInScabbard();
    }

    private void HandleLookRotation()
    {
        if (camController.IsTargeting)
        {
            Vector3 direction =
                camController.CurrentTarget.position - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation =
                    Quaternion.LookRotation(direction);

                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    1f - Mathf.Exp(-12f * Time.deltaTime)
                );
            }

            return;
        }

        float yaw = lookVector.x * turnSpeed;

        Quaternion targetRot = Quaternion.Euler(
            0f,
            transform.eulerAngles.y + yaw,
            0f
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRot,
            1f - Mathf.Exp(-12f * Time.deltaTime)
        );
    }

    private void AnimatePlayer()
    {
        float targetX = Mathf.Clamp(moveVector.x, -1f, 1f);
        float targetY = Mathf.Clamp(moveVector.y, -1f, 1f);

        animX = Mathf.Lerp(animX, targetX, smoothAnimTime * Time.deltaTime);
        animY = Mathf.Lerp(animY, targetY, smoothAnimTime * Time.deltaTime);

        animController.SetFloat("x", animX);
        animController.SetFloat("y", animY);

        HandleTilt(targetX);

        // if (jumpPressed) {  }

        animController.SetBool("isBlocking", isBlocking);

        if(!isBlocking)
        {
            if (isMoving && isSprinting)
            {
                camController.SetDistance(cameraSprintDistance);
            }
            else
            if(isMoving && !isSprinting)
            {
                camController.SetDefaultDistance();
            }
        }
        else
        {
            camController.SetDistance(cameraCombatDistance);
        }
    }

    private void HandleTilt(float xInput)
    {
        float targetTilt = 0f;
        float targetTurn = 0f;

        if (Mathf.Abs(xInput) > 0.01f)
        {
            targetTilt = -xInput * maxTiltAngle;
            targetTurn = xInput * maxTurnAngle;
        }

        Vector3 angles = playerModel.localEulerAngles;

        float currentZ = Mathf.DeltaAngle(0f, angles.z);
        float currentY = Mathf.DeltaAngle(0f, angles.y);

        float newZ = Mathf.LerpAngle(currentZ, targetTilt, tiltSpeed * Time.deltaTime);
        float newY = Mathf.LerpAngle(currentY, targetTurn, tiltSpeed * Time.deltaTime);

        playerModel.localRotation = Quaternion.Euler(0f, newY, newZ);
    }

    public PlayerInput GetPlayerInput()
    {
        return playerInput;
    }

    public Vector2 GetLookInput()
    {
        return lookVector;
    }
    
    private void SetSwordInHand()
    {
        sword.transform.parent = wepHolder;
        sword.transform.localPosition = Vector3.zero;
        sword.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
    }

    private void SetSwordInScabbard()
    {
        sword.transform.parent = scabbared;
        sword.transform.localPosition = Vector3.zero;
        sword.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
    }

    private void IncreaseShieldSize()
    {
        targetShieldSize = maxShieldSize;
    }

    private void DecreaseShieldSize()
    {
        targetShieldSize = minShieldSize;
    }

    private void HandleShieldSize()
    {
        if (shieldHolder == null) return;

        shieldHolder.transform.localScale = Vector3.Lerp(shieldHolder.transform.localScale, targetShieldSize, 1f - Mathf.Exp(-shieldScaleSpeed * Time.deltaTime));
    }

}
