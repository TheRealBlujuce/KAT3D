
using UnityEngine;
using UnityEngine.InputSystem;

public class ControllerRumble : MonoBehaviour
{
    public static ControllerRumble Instance { get; private set; }

    [Header("Default Rumble")]
    [SerializeField] private float defaultLowFrequency = 0.3f;
    [SerializeField] private float defaultHighFrequency = 0.5f;
    [SerializeField] private float defaultDuration = 0.15f;

    private Gamepad activeGamepad;
    private float rumbleEndTime;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Update()
    {
        if (activeGamepad == null) return;
        if (Time.unscaledTime < rumbleEndTime) return;
        StopRumble();
    }

    public void Rumble() { Rumble(defaultLowFrequency,defaultHighFrequency,defaultDuration); }

    public void Rumble(float lowFrequency,float highFrequency,float duration)
    {
        Gamepad gamepad = Gamepad.current;
        if (gamepad == null || duration <= 0f) return;

        if (activeGamepad != null && activeGamepad != gamepad) activeGamepad.SetMotorSpeeds(0f,0f);

        activeGamepad = gamepad;
        rumbleEndTime = Time.unscaledTime + duration;
        activeGamepad.SetMotorSpeeds(Mathf.Clamp01(lowFrequency),Mathf.Clamp01(highFrequency));
    }

    public void StopRumble()
    {
        if (activeGamepad != null) activeGamepad.SetMotorSpeeds(0f,0f);
        activeGamepad = null;
        rumbleEndTime = 0f;
    }

    private void OnDisable() { StopRumble(); }
    private void OnDestroy() { if (Instance == this) Instance = null; }
}
