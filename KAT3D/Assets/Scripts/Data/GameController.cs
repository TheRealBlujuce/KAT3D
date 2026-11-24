
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameController : MonoBehaviour
{
    public static GameController Instance { get; private set; }

    public enum GameState { Playing, Paused, GameOver, Loading }
    public GameState CurrentState { get; private set; } = GameState.Playing;

    [Header("Scene Settings")]
    [SerializeField] private string mainMenuScene = "MainMenu";
    public event System.Action<PlayerHealth> OnPlayerSpawned;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SetGameState(GameState state) { CurrentState = state; }

    public void GameOver()
    {
        if (CurrentState == GameState.GameOver) return;
        CurrentState = GameState.GameOver;
    }

    public void RetryCheckpoint() { ReloadScene(); }

    public void ReloadScene()
    {
        CurrentState = GameState.Loading;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        CurrentState = GameState.Playing;
    }

    public void LoadScene(string sceneName)
    {
        CurrentState = GameState.Loading;
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
        CurrentState = GameState.Playing;
    }

    public void LoadScene(int sceneIndex)
    {
        CurrentState = GameState.Loading;
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneIndex);
        CurrentState = GameState.Playing;
    }

    public void RegisterPlayer(PlayerHealth playerHealth)
    {
        OnPlayerSpawned?.Invoke(playerHealth);
    }

    public void LoadMainMenu() { LoadScene(mainMenuScene); }

    public void QuitGame() { Application.Quit(); }
}
