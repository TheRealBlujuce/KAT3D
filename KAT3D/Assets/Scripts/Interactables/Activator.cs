using UnityEngine;

public class Activator : MonoBehaviour, IInteractable
{
    [Header("Interaction")]
    [SerializeField] private string interactionText = "Activate";
    [SerializeField] private Transform interactionPoint;
    [SerializeField] private bool activateOnce = true;

    [Header("Targets")]
    [SerializeField] private MonoBehaviour[] targets;

    private bool activated;

    public bool CanInteract => !activateOnce || !activated;
    public string InteractionText => interactionText;
    public Transform InteractionPoint => interactionPoint != null ? interactionPoint : transform;

    public void Interact(PlayerController player)
    {
        if (!CanInteract) return;

        foreach (MonoBehaviour target in targets)
        {
            if (target is IActivatable activatable)
                activatable.Activate();
        }

        activated = true;
    }

    public void SetInteractPoint(Transform newInteractPoint)
    {
        interactionPoint = newInteractPoint;
    }
}