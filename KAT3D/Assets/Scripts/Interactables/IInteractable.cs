using UnityEngine;

public interface IInteractable
{
    bool CanInteract { get; }
    string InteractionText { get; }
    Transform InteractionPoint { get; }
    void Interact(PlayerController player);

    void SetInteractPoint(Transform newInteractPoint);
}