
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class InteractionUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image buttonImage;
    [SerializeField] private TMP_Text actionText;
    [SerializeField] private Camera mainCamera;

    [Header("Button Sprites")]
    [SerializeField] private Sprite keyboardSprite;
    [SerializeField] private Sprite gamepadSprite;

    [Header("Settings")]
    [SerializeField] private float fadeSpeed = 8f;
    [SerializeField] private Vector3 positionOffset = Vector3.up * 0.5f;

    private IInteractable currentInteractable;
    private bool isVisible;
    private bool usingGamepad;

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (mainCamera == null) mainCamera = Camera.main;

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void Update()
    {
        DetectInputDevice();
    }

    private void LateUpdate()
    {
        if (currentInteractable is MonoBehaviour obj && obj == null) Hide();

        float targetAlpha = isVisible ? 1f : 0f;
        canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha,targetAlpha,fadeSpeed * Time.deltaTime);

        if (!isVisible || currentInteractable == null || mainCamera == null) return;

        Transform point = currentInteractable.InteractionPoint;
        if (point == null) return;

        transform.position = point.position + positionOffset;
        transform.rotation = mainCamera.transform.rotation;
    }

    public void Show(IInteractable interactable)
    {
        if (interactable == null || !interactable.CanInteract) { Hide(); return; }

        currentInteractable = interactable;
        isVisible = true;

        actionText.text = interactable.InteractionText;
        UpdateButtonSprite();
    }

    public void Hide()
    {
        isVisible = false;
        currentInteractable = null;
    }

    private void DetectInputDevice()
    {
        if (Gamepad.current != null)
        {
            Gamepad gamepad = Gamepad.current;

            bool gamepadUsed = gamepad.leftStick.ReadValue().sqrMagnitude > 0.04f ||
                            gamepad.rightStick.ReadValue().sqrMagnitude > 0.04f ||
                            gamepad.buttonSouth.wasPressedThisFrame ||
                            gamepad.buttonWest.wasPressedThisFrame ||
                            gamepad.buttonEast.wasPressedThisFrame ||
                            gamepad.buttonNorth.wasPressedThisFrame ||
                            gamepad.leftShoulder.wasPressedThisFrame ||
                            gamepad.rightShoulder.wasPressedThisFrame;

            if (gamepadUsed) usingGamepad = true;
        }

        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            usingGamepad = false;

        UpdateButtonSprite();
    }

    private void UpdateButtonSprite()
    {
        if (buttonImage == null) return;

        Sprite sprite = usingGamepad ? gamepadSprite : keyboardSprite;
        if (sprite != null && buttonImage.sprite != sprite) buttonImage.sprite = sprite;
    }
}
