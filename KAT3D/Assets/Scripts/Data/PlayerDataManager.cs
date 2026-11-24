using UnityEngine;

public class PlayerDataManager : MonoBehaviour
{
    public static PlayerDataManager Instance { get; private set; }

    [Header("Player Data")]
    [SerializeField] private int currentHealth = 40;
    [SerializeField] private Vector3 overworldPosition;
    [SerializeField] private Quaternion overworldRotation = Quaternion.identity;

    [Header("Labyrinth")]
    [SerializeField] private int currentFloor = 1;
    [SerializeField] private int highestCompletedFloor = 0;
    [SerializeField] private bool inLabyrinth;

    public int CurrentHealth => currentHealth;
    public Vector3 OverworldPosition => overworldPosition;
    public Quaternion OverworldRotation => overworldRotation;
    public int CurrentFloor => currentFloor;
    public int HighestCompletedFloor => highestCompletedFloor;
    public bool InLabyrinth => inLabyrinth;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SavePlayer(PlayerHealth health)
    {
        if (health != null) currentHealth = health.Health;
    }

    public void RestorePlayer(PlayerHealth health)
    {
        if (health != null) health.SetHealth(currentHealth);
    }

    public void EnterLabyrinth()
    {
        currentFloor = Mathf.Clamp(highestCompletedFloor + 1,1,100);
        inLabyrinth = true;
    }

    public void CompleteFloor()
    {
        highestCompletedFloor = Mathf.Max(highestCompletedFloor,currentFloor);
        currentFloor = Mathf.Min(currentFloor + 1,100);
    }

    public void ExitLabyrinth()
    {
        inLabyrinth = false;
    }

    public void SaveOverworldPosition(Transform player)
    {
        if (player == null) return;

        overworldPosition = player.position;
        overworldRotation = player.rotation;
    }

    public void SetOverworldReturnPoint(Transform point)
    {
        SaveOverworldPosition(point);
    }
}