using UnityEngine;
using UnityEngine.AI;

[System.Flags]
public enum RoomDirection
{
    None = 0,
    Up = 1,
    Bottom = 2,
    Left = 4,
    Right = 8
}


public class LabyrinthRoom : MonoBehaviour
{
    [Header("Connections")]
    [SerializeField] private Transform entrance;
    [SerializeField] private Transform exit;
    [SerializeField] private BoxCollider roomBounds;
    [SerializeField] private RoomDirection entranceDirection;
    [SerializeField] private RoomDirection exitDirection;

    [Header("Enemies")]
    [SerializeField] private GameObject enemiesParent;

    [Header("Player Spawn")]
    [SerializeField] private Transform playerSpawnPoint;

    public BoxCollider RoomBounds => roomBounds;
    public RoomDirection EntranceDirection => entranceDirection;
    public RoomDirection ExitDirection => exitDirection;
    public Transform PlayerSpawnPoint => playerSpawnPoint;
    
    public void SetEnemiesActive(bool active)
    {
        if (enemiesParent != null)
            enemiesParent.SetActive(active);
    }

    public Transform Entrance => entrance;
    public Transform Exit => exit;
}
