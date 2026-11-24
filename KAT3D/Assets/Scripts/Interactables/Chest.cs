
using System.Collections;
using UnityEngine;

public class Chest : MonoBehaviour, IInteractable
{
    [Header("Chest Settings")]
    [SerializeField] private Animator animator;
    [SerializeField] private float openDuration = 1f;
    [SerializeField] private bool isLocked;

    [Header("Interaction UI")]
    [SerializeField] private Transform interactionPoint;
    public string InteractionText => "Open";
    public Transform InteractionPoint => interactionPoint;

    private bool isOpen;
    private bool isOpening;

    public bool CanInteract => !isLocked && !isOpen && !isOpening;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    public void Interact(PlayerController player)
    {
        if (!CanInteract) return;
        StartCoroutine(OpenRoutine());
    }

    private IEnumerator OpenRoutine()
    {
        isOpening = true;
        animator.SetTrigger("Open");

        yield return new WaitForSeconds(openDuration);

        isOpen = true;
        isOpening = false;
        OnOpened();
    }

    private void OnOpened()
    {
        Debug.Log($"{name} opened!");
        // Later: Give loot, keys, equipment, etc.
    }

    public void SetLocked(bool locked) { isLocked = locked; }

    public void SetInteractPoint(Transform newInteractPoint)
    {
        interactionPoint = newInteractPoint;
    }
}
