using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController))]
public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionRange = 2.5f;
    [SerializeField] private float interactionAngle = 60f;
    [SerializeField] private LayerMask interactableLayers;
    [SerializeField] private Transform interactionOrigin;
    [SerializeField] private InteractionUI interactionUI;
    [SerializeField] private Transform interactUIPoint;

    private PlayerController player;
    private IInteractable currentInteractable;
    private readonly Collider[] results = new Collider[20];

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        if (interactionOrigin == null) interactionOrigin = transform;
    }

    private void Update()
    {
        FindInteractable();

        if (currentInteractable != null) interactionUI?.Show(currentInteractable);
        else interactionUI?.Hide();
    }

    private void FindInteractable()
    {
        currentInteractable = null;
        if (!player.enabled || !player.CanInteract) return;

        int count = Physics.OverlapSphereNonAlloc(interactionOrigin.position,interactionRange,results,interactableLayers,QueryTriggerInteraction.Collide);
        float nearestDistance = Mathf.Infinity;

        for (int i = 0; i < count; i++)
        {
            Collider col = results[i];
            IInteractable interactable = col.GetComponentInParent<IInteractable>();
            if (interactable == null || !interactable.CanInteract) continue;

            interactable.SetInteractPoint(interactUIPoint);

            Vector3 direction = col.ClosestPoint(interactionOrigin.position) - interactionOrigin.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f) direction = col.transform.position - interactionOrigin.position;
            direction.y = 0f;

            float angle = Vector3.Angle(transform.forward,direction);
            if (angle > interactionAngle * 0.5f) continue;

            float distance = direction.sqrMagnitude;
            if (distance >= nearestDistance) continue;

            nearestDistance = distance;
            currentInteractable = interactable;
        }
    }

    public void TryInteract()
    {
        if (!player.CanInteract) return;
        if (currentInteractable == null || !currentInteractable.CanInteract) return;

        currentInteractable.Interact(player);
    }

    private void OnDisable()
    {
        currentInteractable = null;
        interactionUI?.Hide();
    }
}