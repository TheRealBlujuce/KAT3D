
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerController))]
public class PlayerAnimationController : MonoBehaviour
{
    [Header("Animation Settings")]
    public float smoothAnimTime = 10f;

    [SerializeField] private float maxTiltAngle = 15f;
    [SerializeField] private float tiltSpeed = 10f;
    [SerializeField] private float maxMovingTurnAngle = 15f;
    [SerializeField] private float maxStandingTurnAngle = 15f;
    [SerializeField] private float turnSpeed = 10f;
    [SerializeField] private float cameraTurnInfluence = 15f;
    [SerializeField] private float blockingTurnMultiplier = 0.4f;
    [SerializeField] private float blockingTiltMultiplier = 0.5f;
    [SerializeField] private float tiltSmoothTime = 0.15f;
    [SerializeField] private float turnSmoothTime = 0.2f;
    private float tiltVelocity;
    private float turnVelocity;

    [SerializeField] private Transform playerModel;

    private Animator animController;
    private PlayerController player;

    private float animX;
    private float animY;

    [Header("Attack Animation")]
    [SerializeField] private float attackTransitionTime = 0.05f;
    [SerializeField] private float attackRecoveryTime = 0.35f;

    private bool attackInProgress;
    private float attackEndTime;
    private bool attackAnimToggle;

    [Header("Shield Animation Settings")]
    [SerializeField] private Vector3 minShieldSize = new Vector3(0.2f, 0.2f, 0.2f);

    [SerializeField] private Vector3 maxShieldSize = new Vector3(0.5f, 0.5f, 0.5f);

    [SerializeField] private float shieldScaleSpeed = 10f;

    private Vector3 targetShieldSize;

    [Header("Combat Hitboxes")]
    [SerializeField] private SwordHitbox swordHitbox;


    [Header("Weapon References")]
    public Transform wepHolder;
    public Transform scabbared;
    public Transform shieldHolder;

    public GameObject sword;
    public GameObject shield;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        animController = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        animController.SetFloat("speedMult", 1f);
        animController.SetFloat("attackSpeedMult", 1f);

        SetSwordInScabbard();

        if (shieldHolder != null)
        {
            shieldHolder.localScale = minShieldSize;
            targetShieldSize = minShieldSize;
        }
    }

    private void Update()
    {
        AnimatePlayer();
        UpdateAttack();
        HandleShieldSize();
    }

    private void LateUpdate()
    {
        if (attackInProgress) return;
        if (player.IsBlocking) return;

        AnimatorStateInfo state = animController.GetCurrentAnimatorStateInfo(0);

        if (!state.IsName("Attack") && !animController.IsInTransition(0))
        {
            SetSwordInScabbard();
        }
    }

    private void AnimatePlayer()
    {
        Vector2 moveInput = player.MoveInput;

        float targetX = Mathf.Clamp(moveInput.x, -1f, 1f);
        float targetY = Mathf.Clamp(moveInput.y, -1f, 1f);

        animX = Mathf.Lerp(animX, targetX, smoothAnimTime * Time.deltaTime);

        animY = Mathf.Lerp(animY, targetY, smoothAnimTime * Time.deltaTime);

        animController.SetFloat("x", animX);
        animController.SetFloat("y", animY);

        animController.SetBool("isBlocking", player.IsBlocking);
        animController.SetBool("isSprinting", player.IsSprinting);

        UpdateMovementAnimationSpeed();
        HandleTilt(targetX, player.GetLookInput().x);
    }

    private void UpdateMovementAnimationSpeed()
    {
        if (player.IsMoving && player.IsSprinting)
        {
            animController.SetFloat("speedMult", 1.5f);
        }
        else if (player.IsBlocking)
        {
            animController.SetFloat("speedMult", 0.75f);
        }
        else
        {
            animController.SetFloat("speedMult", 1f);
        }
    }

    private void HandleTilt(float xInput, float lookX)
    {
        if (playerModel == null) return;

        bool blocking = player.IsBlocking;
        float targetTilt = -xInput * maxTiltAngle;
        float targetTurn = 0f;

        if (player.IsMoving)
        {
            float movementAngle = Mathf.Atan2(player.MoveInput.x,player.MoveInput.y) * Mathf.Rad2Deg;
            float movementTurn = Mathf.Clamp(movementAngle,-maxMovingTurnAngle,maxMovingTurnAngle);
            float cameraTurn = lookX * cameraTurnInfluence;

            targetTurn = Mathf.Clamp(movementTurn + cameraTurn,-maxMovingTurnAngle - cameraTurnInfluence,maxMovingTurnAngle + cameraTurnInfluence);
        }
        else if (Mathf.Abs(lookX) > 0.05f)
        {
            targetTurn = lookX * maxStandingTurnAngle;
        }

        if (blocking)
        {
            targetTurn *= blockingTurnMultiplier;
            targetTilt *= blockingTiltMultiplier;
        }

        Vector3 angles = playerModel.localEulerAngles;

        float currentZ = Mathf.DeltaAngle(0f,angles.z);
        float currentY = Mathf.DeltaAngle(0f,angles.y);

        float newZ = Mathf.SmoothDampAngle(currentZ,targetTilt,ref tiltVelocity,tiltSmoothTime);
        float newY = Mathf.SmoothDampAngle(currentY,targetTurn,ref turnVelocity,turnSmoothTime);

        playerModel.localRotation = Quaternion.Euler(0f,newY,newZ);
    }

    // ATTACK ANIMATIONS
    public bool TryAttack()
    {
        // No buffering or automatic attacks.
        if (attackInProgress) return false;

        DoAttack();
        return true;
    }

    private void DoAttack()
    {
        attackInProgress = true;

        // Determine when another attack is allowed.
        attackEndTime = Time.time + attackRecoveryTime;

        SetSwordInHand();

        // Alternate attack animations.
        attackAnimToggle = !attackAnimToggle;

        animController.SetFloat("attackAnim", attackAnimToggle ? 1f : 0f);

        animController.SetBool("isAttacking", true);

        swordHitbox?.DisableHitbox();

        // Immediately play the attack animation.
        animController.CrossFadeInFixedTime("Attack", attackTransitionTime, 0, 0f);
    }

    private void UpdateAttack()
    {
        if (!attackInProgress) return;

        if (Time.time < attackEndTime) return;

        attackInProgress = false;

        animController.SetBool("isAttacking", false);

        // Allow another attack immediately.
        player.FinishAttack();
    }


    // JUMP ANIMATIONS

    public void StartJump()
    {
        animController.SetTrigger("doJump");
        animController.SetBool("isJumping", true);
    }

    public void StopJump()
    {
        animController.SetBool("isJumping", false);
        animController.ResetTrigger("doJump");
    }

    // BLOCK ANIMATIONS

    public void StartBlocking()
    {
        animController.SetBool("isBlocking", true);
        animController.SetBool("isSprinting", false);
        animController.SetFloat("attackSpeedMult", 1f);

        SetSwordInHand();
        IncreaseShieldSize();
    }

    public void StopBlocking()
    {
        animController.SetBool("isBlocking", false);
        animController.SetFloat("attackSpeedMult", 1f);

        DecreaseShieldSize();
    }

    public void StartBlockImpact()
    {
        animController.SetTrigger("doBlock");

        Invoke("StopBlockImpact", 0.15f);
    }

    public void StopBlockImpact()
    {
        animController.ResetTrigger("doBlock");
    }

    // WEAPON ANIMATIONS

    public void SetSwordInHand()
    {
        if (sword == null || wepHolder == null) return;

        sword.transform.SetParent(wepHolder);
        sword.transform.localPosition = Vector3.zero;
        sword.transform.localRotation = Quaternion.identity;
    }

    public void SetSwordInScabbard()
    {
        if (sword == null || scabbared == null) return;

        sword.transform.SetParent(scabbared);
        sword.transform.localPosition = Vector3.zero;
        sword.transform.localRotation = Quaternion.identity;
    }

    // SHIELD ANIMATIONS

    public void IncreaseShieldSize()
    {
        targetShieldSize = maxShieldSize;
    }

    public void DecreaseShieldSize()
    {
        targetShieldSize = minShieldSize;
    }

    private void HandleShieldSize()
    {
        if (shieldHolder == null) return;

        shieldHolder.localScale = Vector3.Lerp(shieldHolder.localScale,targetShieldSize, 1f - Mathf.Exp(-shieldScaleSpeed * Time.deltaTime) );
    }

    // DEATH ANIMATION
    public void StartDeath()
    {
        animController.SetBool("isDead", true);
    }

    public Animator GetAnimator()
    {
        return animController;
    }

    public void EnableSwordHitbox()
    {
        swordHitbox?.EnableHitbox();
    }

    public void DisableSwordHitbox()
    {
        swordHitbox?.DisableHitbox();
    }

}
