
using UnityEngine;
using UnityEngine.Events;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField, Range(1, 40)] private int maxHealth = 40;
    [SerializeField] private ShieldHitbox shield;

    public UnityEvent onDamaged;
    public UnityEvent onBlocked;
    public UnityEvent onDeath;
    public UnityEvent onHealthChanged;
    private PlayerController playerController;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private PlayerHeartUI heartUI;
    [SerializeField] private GameOverMenu gameOverMenu;

    [SerializeField] private int currentHealth;
    private bool isDead;

    public int Health => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    private void Awake()
    {
        currentHealth = maxHealth;
        playerController = GetComponent<PlayerController>();

        if (shield == null) shield = GetComponentInChildren<ShieldHitbox>(true);
    }

    private void Start()
    {
        if (cameraController == null)
            cameraController = playerController?.CamController;

        if (heartUI == null)
            heartUI = FindFirstObjectByType<PlayerHeartUI>(FindObjectsInactive.Include);

        if (gameOverMenu == null)
            gameOverMenu = FindFirstObjectByType<GameOverMenu>(FindObjectsInactive.Include);

        if (heartUI != null)
        {
            onHealthChanged.AddListener(heartUI.UpdateHearts);
            heartUI.SetPlayer(this);
        }

        else Debug.LogWarning("PlayerHeartUI not found!",this);

        if (gameOverMenu != null)
            onDeath.AddListener(gameOverMenu.ShowGameOver);
        else Debug.LogWarning("GameOverMenu not found!",this);
    }

    private void OnDestroy()
    {
        if (heartUI != null) onHealthChanged.RemoveListener(heartUI.UpdateHearts);
        if (gameOverMenu != null) onDeath.RemoveListener(gameOverMenu.ShowGameOver);
    }

    public void TakeDamage(float damage, Vector3 attackerPosition)
    {
        if (isDead || damage <= 0f) return;

        bool blocked = playerController != null && playerController.CanBlockDamage && shield != null && shield.CanBlock(attackerPosition);

        if (blocked)
        {
            // damage *= 0.5f;
            onBlocked?.Invoke();
            playerController?.ApplyKnockback(attackerPosition);
            cameraController.ShakeCamera(0.1f,0.25f);
            ControllerRumble.Instance?.Rumble(0.25f,0.6f,0.12f);
            return;
        }

        int finalDamage = Mathf.CeilToInt(damage);
        if (finalDamage <= 0) return;

        currentHealth = Mathf.Max(0, currentHealth - finalDamage);

        playerController?.ApplyKnockback(attackerPosition);

        onDamaged?.Invoke();
        onHealthChanged?.Invoke();
        cameraController.ShakeCamera(0.15f,0.25f);

        if (currentHealth <= 0)
        {
            isDead = true;
            onDeath?.Invoke();
        }
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0) return;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        onHealthChanged?.Invoke();
    }

    public void SetMaxHealth(int amount)
    {
        maxHealth = Mathf.Clamp(amount, 1, 40);
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        onHealthChanged?.Invoke();
    }

    public void SetHealth(int amount)
    {
        currentHealth = Mathf.Clamp(amount,0,maxHealth);
        isDead = currentHealth <= 0;
        onHealthChanged?.Invoke();
    }

}
