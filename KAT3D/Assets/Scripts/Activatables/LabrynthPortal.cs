using UnityEngine;
using UnityEngine.SceneManagement;

public class LabyrinthPortal : MonoBehaviour, IActivatable
{
    [SerializeField] private string labyrinthScene = "Labyrinth";
    [SerializeField] private string overworldScene = "Aldor";
    [SerializeField] private bool exitLabyrinth;
    public bool CanActivate { get; }
    private bool activated;

    public void Activate()
    {
        if (activated) return;
        activated = true;

        PlayerDataManager data = PlayerDataManager.Instance;

        if (data == null)
        {
            Debug.LogError("PlayerDataManager not found!");
            activated = false;
            return;
        }

        PlayerHealth player = FindFirstObjectByType<PlayerHealth>();
        data.SavePlayer(player);

        if (exitLabyrinth)
        {
            data.ExitLabyrinth();
            SceneManager.LoadScene(overworldScene);
        }
        else
        {
            data.CompleteFloor();

            if (data.CurrentFloor > 100)
                return;

            SceneManager.LoadScene(labyrinthScene);
        }
    }
}