using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// STS-02: Handles click-and-hold mouse steering input after STS-01
/// activates the steering wheel. Outputs normalized input for STS-03.
/// </summary>
public class SteeringInputSystem : MonoBehaviour
{
    [Header("Steering Settings")]
    [Tooltip("Normalized steering change per pixel of horizontal mouse movement.")]
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.01f;

    [Header("Runtime State (For Testing)")]
    [SerializeField] private bool isSteering;
    [SerializeField] private float horizontalMouseDelta;
    [SerializeField, Range(-1f, 1f)] private float steeringInput;

    private int activationFrame;

    public bool IsSteering => isSteering;
    public float HorizontalMouseDelta => horizontalMouseDelta;
    public float SteeringInput => steeringInput;

    private void OnEnable()
    {
        EndSteering();
    }

    // Called by STS-01 when the player presses the wheel UI.
    public bool TryBeginSteering()
    {
        Mouse mouse = Mouse.current;

        if (!isActiveAndEnabled || isSteering || mouse == null ||
            !Application.isFocused || !mouse.leftButton.isPressed)
            return false;

        steeringInput = 0f;
        horizontalMouseDelta = 0f;
        activationFrame = Time.frameCount;
        isSteering = true;

        return true;
    }

    private void Update()
    {
        // A mouse press anywhere else cannot start steering.
        if (!isSteering)
            return;

        Mouse mouse = Mouse.current;

        // Cancel even if the UI does not receive a pointer-up event.
        if (mouse == null || !Application.isFocused ||
            !mouse.leftButton.isPressed)
        {
            EndSteering();
            return;
        }

        // Ignore delta from the frame the wheel was first pressed.
        if (Time.frameCount == activationFrame)
            return;

        horizontalMouseDelta = mouse.delta.ReadValue().x;

        steeringInput = Mathf.Clamp(
            steeringInput + horizontalMouseDelta * mouseSensitivity,
            -1f,
            1f
        );
         }

    // Called by STS-01 or when the mouse is released/unavailable.
    public void EndSteering()
    {
        isSteering = false;
        horizontalMouseDelta = 0f;
        steeringInput = 0f;
    }

    private void OnDisable()
    {
        EndSteering();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
           if (!hasFocus)
            EndSteering();
    }
}
