using UnityEngine;

public class PlayerCombatAnimationEvents : MonoBehaviour
{
    [SerializeField] private PlayerAnimationController animationController;

    private void Awake()
    {
        if (animationController == null) animationController = GetComponentInParent<PlayerAnimationController>();
    }

    public void EnableSwordHitbox() => animationController?.EnableSwordHitbox();
    public void DisableSwordHitbox() => animationController?.DisableSwordHitbox();
}