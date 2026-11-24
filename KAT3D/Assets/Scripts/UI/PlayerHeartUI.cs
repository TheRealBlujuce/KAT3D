using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHeartUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Image heartPrefab;
    [SerializeField] private Transform heartContainer;

    [Header("Heart Sprites")]
    [SerializeField] private Sprite fullHeart;
    [SerializeField] private Sprite halfHeart;
    [SerializeField] private Sprite emptyHeart;

    [Header("Settings")]
    [SerializeField] private int maxHearts = 20;

    private readonly List<Image> hearts = new();

    private void Start()
    {
        if (heartContainer == null) heartContainer = transform;
        FindPlayer();
    }

    private void Update()
    {
        if (playerHealth == null) FindPlayer();
    }

    private void FindPlayer()
    {
        PlayerHealth player = FindFirstObjectByType<PlayerHealth>();
        if (player == null) return;

        playerHealth = player;
        RefreshHearts();
    }

    private void CreateHearts()
    {
        foreach (Image heart in hearts) if (heart != null) Destroy(heart.gameObject);
        hearts.Clear();

        if (playerHealth == null) return;

        int count = Mathf.Clamp(Mathf.CeilToInt(playerHealth.MaxHealth / 2f),0,maxHearts);

        for (int i = 0; i < count; i++)
        {
            Image heart = Instantiate(heartPrefab,heartContainer);
            heart.gameObject.SetActive(true);
            hearts.Add(heart);
        }
    }

    public void UpdateHearts()
    {
        if (playerHealth == null) return;

        int health = playerHealth.Health;

        for (int i = 0; i < hearts.Count; i++)
        {
            int heartHealth = Mathf.Clamp(health - i * 2,0,2);

            hearts[i].sprite = heartHealth == 2 ? fullHeart :
                               heartHealth == 1 ? halfHeart : emptyHeart;
        }
    }

    public void RefreshHearts()
    {
        CreateHearts();
        UpdateHearts();
    }

    public void SetPlayer(PlayerHealth player)
    {
        playerHealth = player;
        RefreshHearts();
    }
}