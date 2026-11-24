using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class LabyrinthGenerator : MonoBehaviour
{
    [Header("Room Prefabs")]
    [SerializeField] private LabyrinthRoom entrancePrefab;
    [SerializeField] private LabyrinthRoom exitPrefab;
    [SerializeField] private LabyrinthRoom[] combatRooms;

    [Header("Player")]
    [SerializeField] private GameObject playerPrefab;
    private GameObject spawnedPlayer;

    [Header("Generation")]
    [SerializeField] private int minRooms = 4;
    [SerializeField] private int maxRooms = 5;
    [SerializeField] private int maxAttempts = 100;
    [SerializeField] private float overlapPadding = 0.05f;

    private readonly List<LabyrinthRoom> spawnedRooms = new();

    private void Start() { Generate(); }

    public void Generate()
    {
        ClearRooms();

        if (entrancePrefab == null || exitPrefab == null)
        {
            Debug.LogError("Entrance or Exit prefab is missing!");
            return;
        }

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            ClearRooms();

            LabyrinthRoom entrance = SpawnRoom(entrancePrefab);
            int count = Random.Range(minRooms,maxRooms + 1);

            if (entrance.Exit != null && GeneratePath(entrance,count))
            {
                StartCoroutine(InitializeLabyrinth(entrance));
                Debug.Log($"Labyrinth generated with {count} combat rooms!");
                return;
            }
        }

        ClearRooms();
        Debug.LogError("Failed to generate Labyrinth!");
    }

    private bool GeneratePath(LabyrinthRoom previous,int remaining)
    {
        if (remaining == 0) return TryPlaceExit(previous);

        List<LabyrinthRoom> candidates = new(combatRooms);

        while (candidates.Count > 0)
        {
            int index = Random.Range(0,candidates.Count);
            LabyrinthRoom prefab = candidates[index];
            candidates.RemoveAt(index);

            if (prefab == null || prefab.Entrance == null || prefab.Exit == null) continue;
            if (prefab.EntranceDirection != Opposite(previous.ExitDirection))
            {
                Debug.Log($"{prefab.name} rejected: Needs {Opposite(previous.ExitDirection)}, has {prefab.EntranceDirection}");
                continue;
            }

            LabyrinthRoom room = SpawnRoom(prefab);
            AlignRoom(room,previous.Exit);

            Debug.Log($"Trying {room.name} after {previous.name}");

            if (GeneratePath(room,remaining - 1)) return true;

            RemoveRoom(room);
        }

        return false;
    }

    private bool TryPlaceExit(LabyrinthRoom previous)
    {
        if (exitPrefab.EntranceDirection != Opposite(previous.ExitDirection)) return false;

        LabyrinthRoom room = SpawnRoom(exitPrefab);
        AlignRoom(room,previous.Exit);
        return true;
    }

    private LabyrinthRoom SpawnRoom(LabyrinthRoom prefab)
    {
        LabyrinthRoom room = Instantiate(prefab,transform.position,prefab.transform.rotation,transform);
        room.SetEnemiesActive(false);
        spawnedRooms.Add(room);
        return room;
    }

    private IEnumerator InitializeLabyrinth(LabyrinthRoom entrance)
    {
        yield return null;

        if (playerPrefab == null || entrance.PlayerSpawnPoint == null)
        {
            Debug.LogError("Player prefab or spawn point is missing!");
            yield break;
        }

        Transform spawn = entrance.PlayerSpawnPoint;
        spawnedPlayer = Instantiate(playerPrefab,spawn.position,spawn.rotation);

        PlayerHealth health = spawnedPlayer.GetComponent<PlayerHealth>();

        if (PlayerDataManager.Instance != null)
            PlayerDataManager.Instance.RestorePlayer(health);

        foreach (LabyrinthRoom room in spawnedRooms)
            room.SetEnemiesActive(true);
    }

    private void AlignRoom(LabyrinthRoom room,Transform previousExit)
    {
        Vector3 offset = previousExit.position - room.Entrance.position;
        offset.y = 0f;

        room.transform.position += offset;

        Vector3 position = room.transform.position;
        position.y = transform.position.y;
        room.transform.position = position;
    }

    private bool IsOverlapping(LabyrinthRoom room)
    {
        if (room.RoomBounds == null)
        {
            Debug.LogWarning($"{room.name} has no RoomBounds assigned!");
            return false;
        }

        Bounds bounds = room.RoomBounds.bounds;
        bounds.Expand(-overlapPadding);

        foreach (LabyrinthRoom other in spawnedRooms)
        {
            if (other == room || other.RoomBounds == null) continue;

            Bounds otherBounds = other.RoomBounds.bounds;
            otherBounds.Expand(-overlapPadding);

            if (bounds.Intersects(otherBounds)) return true;
        }

        return false;
    }

    private RoomDirection Opposite(RoomDirection direction)
    {
        return direction switch
        {
            RoomDirection.Up => RoomDirection.Bottom,
            RoomDirection.Bottom => RoomDirection.Up,
            RoomDirection.Left => RoomDirection.Right,
            RoomDirection.Right => RoomDirection.Left,
            _ => RoomDirection.None
        };
    }

    private void RemoveRoom(LabyrinthRoom room)
    {
        spawnedRooms.Remove(room);
        Destroy(room.gameObject);
    }

    private void ClearRooms()
    {
        foreach (LabyrinthRoom room in spawnedRooms)
            if (room != null) Destroy(room.gameObject);

        spawnedRooms.Clear();
    }
}
