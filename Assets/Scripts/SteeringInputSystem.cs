using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// STS-02: Handles click-and-hold mouse steering input.
/// Outputs a normalized steering value for the vehicle steering system.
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

    public bool IsSteering => isSteering;
    public float HorizontalMouseDelta => horizontalMouseDelta;
    public float SteeringInput => steeringInput;

    public bool TryBeginSteering()
    {
        Mouse mouse = Mouse.current;

        if (!isActiveAndEnabled || isSteering ||
            mouse == null || !Application.isFocused ||
            !mouse.leftButton.isPressed)
        {
            return false;
        }

        isSteering = true;
        horizontalMouseDelta = 0f;
        steeringInput = 0f;

        return true;
    }

    public void EndSteering()
    {
        ResetSteering();
    }

    private void OnEnable()
    {
        ResetSteering();
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;

        // Exit steering mode when mouse is released or unavailable.
        if (!isSteering || mouse == null || !Application.isFocused || !mouse.leftButton.isPressed)
        {
            ResetSteering();
            return;
        }

        // Detect horizontal mouse movement.
        horizontalMouseDelta = mouse.delta.ReadValue().x;

        // Apply mouse sensitivity and limit steering input.
        steeringInput = Mathf.Clamp(
            steeringInput + horizontalMouseDelta * mouseSensitivity,
            -1f,
            1f
        );
    }

    private void ResetSteering()
    {
        isSteering = false;
        horizontalMouseDelta = 0f;
        steeringInput = 0f;
    }

    private void OnDisable()
    {
        ResetSteering();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            ResetSteering();
        }
    }
}
