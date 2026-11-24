
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class GameOverMenu : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private CanvasGroup background;
    [SerializeField] private CanvasGroup gameOverText;
    [SerializeField] private CanvasGroup buttons;
    [SerializeField] private Button tryAgainButton;
    [SerializeField] private Button menuButton;

    [Header("Fade Settings")]
    [SerializeField] private float backgroundFadeDuration = 1f;
    [SerializeField] private float textFadeDuration = 0.75f;
    [SerializeField] private float buttonsFadeDuration = 0.5f;
    [SerializeField] private float fadeDelay = 0.3f;

    [Header("Navigation")]
    [SerializeField] private float navigationCooldown = 0.2f;
    private float nextNavigationTime;
    private int selectedButton;
    private bool canNavigate;
    private bool isGameOver;

    private PlayerInput playerInput;
    private Button[] menuButtons;

    private void Awake()
    {
        playerInput = new PlayerInput();
        menuButtons = new Button[] { tryAgainButton,menuButton };

        playerInput.GameOver.Navigate.performed += OnNavigate;
        playerInput.GameOver.Select.performed += OnSubmit;

        tryAgainButton.onClick.AddListener(OnTryAgain);
        menuButton.onClick.AddListener(OnMenu);

        background.alpha = 0f;
        gameOverText.alpha = 0f;
        buttons.alpha = 0f;
        buttons.interactable = false;
        buttons.blocksRaycasts = false;
    }

    private void OnEnable()
    {
        if (isGameOver) playerInput.GameOver.Enable();
    }

    private void OnDisable() { playerInput.GameOver.Disable(); }

    public void ShowGameOver()
    {
        if (isGameOver) return;
        isGameOver = true;
        GameController.Instance.GameOver();
        StartCoroutine(ShowGameOverSequence());
    }

    private IEnumerator ShowGameOverSequence()
    {
        canNavigate = false;
        yield return FadeCanvas(background,backgroundFadeDuration);
        yield return new WaitForSecondsRealtime(fadeDelay);
        yield return FadeCanvas(gameOverText,textFadeDuration);
        yield return new WaitForSecondsRealtime(fadeDelay);
        yield return FadeCanvas(buttons,buttonsFadeDuration);

        buttons.interactable = true;
        buttons.blocksRaycasts = true;
        selectedButton = 0;
        SelectButton();
        canNavigate = true;
        playerInput.GameOver.Enable();
    }

    private IEnumerator FadeCanvas(CanvasGroup group,float duration)
    {
        float elapsed = 0f;
        group.alpha = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(elapsed / Mathf.Max(duration,0.0001f));
            yield return null;
        }

        group.alpha = 1f;
    }

    private void OnNavigate(InputAction.CallbackContext context)
    {
        if (!canNavigate || Time.unscaledTime < nextNavigationTime) return;

        float y = context.ReadValue<Vector2>().y;
        if (Mathf.Abs(y) < 0.5f) return;

        selectedButton = y > 0f ? 0 : 1;
        SelectButton();
        nextNavigationTime = Time.unscaledTime + navigationCooldown;
    }

    private void SelectButton()
    {
        menuButtons[selectedButton].Select();
    }

    private void OnSubmit(InputAction.CallbackContext context)
    {
        if (!canNavigate) return;
        menuButtons[selectedButton].onClick.Invoke();
    }

    private void OnTryAgain()
    {
        canNavigate = false;
        playerInput.GameOver.Disable();
        GameController.Instance.RetryCheckpoint();
    }

    private void OnMenu()
    {
        canNavigate = false;
        playerInput.GameOver.Disable();
        GameController.Instance.LoadMainMenu();
    }

    private void OnDestroy()
    {
        tryAgainButton.onClick.RemoveListener(OnTryAgain);
        menuButton.onClick.RemoveListener(OnMenu);
        playerInput.Dispose();
    }
}
