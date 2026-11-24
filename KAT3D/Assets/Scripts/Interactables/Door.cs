
using System.Collections;
using UnityEngine;

public class Door : MonoBehaviour, IInteractable
{
    [Header("Door Settings")]
    [SerializeField] private Animator animator;
    [SerializeField] private float closeDelay = 3f;
    [SerializeField] private float animationDuration = 1f;
    [SerializeField] private bool isLocked;
    
    [Header("Interaction UI")]
    [SerializeField] private Transform interactionPoint;
    public string InteractionText => "Open";
    public Transform InteractionPoint => interactionPoint;

    private bool isOpen;
    private bool isAnimating;
    private Coroutine closeRoutine;

    public bool CanInteract => !isLocked && !isAnimating && !isOpen;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    public void Interact(PlayerController player)
    {
        if (!CanInteract) return;
        
        Open();
    }

    public void Open()
    {
        if (isOpen || isAnimating || isLocked) return;

        if (closeRoutine != null) StopCoroutine(closeRoutine);
        closeRoutine = StartCoroutine(OpenRoutine());
    }

    private IEnumerator OpenRoutine()
    {
        isOpen = true;
        isAnimating = true;
        animator.SetTrigger("Open");

        yield return new WaitForSeconds(animationDuration);
        isAnimating = false;

        closeRoutine = StartCoroutine(AutoCloseRoutine());
    }

    private IEnumerator AutoCloseRoutine()
    {
        yield return new WaitForSeconds(closeDelay);
        closeRoutine = null;
        Close();
    }

    public void Close()
    {
        if (!isOpen || isAnimating) return;

        if (closeRoutine != null) StopCoroutine(closeRoutine);
        closeRoutine = StartCoroutine(CloseRoutine());
    }

    private IEnumerator CloseRoutine()
    {
        isOpen = false;
        isAnimating = true;
        animator.SetTrigger("Close");

        yield return new WaitForSeconds(animationDuration);
        isAnimating = false;
        closeRoutine = null;
    }

    public void SetLocked(bool locked) { isLocked = locked; }

    public void SetInteractPoint(Transform newInteractPoint)
    {
        interactionPoint = newInteractPoint;
    }
}
