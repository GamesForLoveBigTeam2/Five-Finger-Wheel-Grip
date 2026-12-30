using UnityEngine;

/// <summary>
/// STS-03: Converts STS-02 input into visual steering wheel rotation
/// and speed-dependent vehicle yaw without controlling acceleration.
/// </summary>
public class SteeringMechanicsSystem : MonoBehaviour
{
    [Header("System References")]
    [SerializeField] private SteeringInputSystem inputSystem;
    [SerializeField] private Transform steeringWheel;
    [SerializeField] private Transform vehicleRoot;

    [Header("Steering Wheel Settings")]
    [SerializeField, Range(0f, 540f)] private float maxWheelAngle = 180f;
    [SerializeField] private Vector3 wheelLocalAxis = Vector3.forward;
    [SerializeField] private bool invertVisualRotation = true;

    [Header("Vehicle Steering Settings")]
    [SerializeField, Min(0f)] private float maxTurnRate = 90f;
    [SerializeField, Min(0.01f)] private float speedForFullTurn = 8f;

    [Header("Runtime State")]
    [SerializeField, Range(-1f, 1f)] private float steeringInput;
    [SerializeField] private float currentWheelAngle;

    [Header("Standalone Prototype Testing")]
    [SerializeField] private bool standaloneTestMode = false;
    [SerializeField, Min(0f)] private float testSpeed = 5f;

    private Quaternion neutralWheelRotation;

    public float SteeringInput => ReadSteeringInput();
    public float CurrentWheelAngle => currentWheelAngle;

    private void Awake()
    {
        if (inputSystem == null)
            Debug.LogError("Assign the SteeringInputSystem.", this);

        if (steeringWheel != null)
            neutralWheelRotation = steeringWheel.localRotation;
        else
            Debug.LogWarning("Assign the steering wheel visual.", this);

        if (standaloneTestMode && vehicleRoot == null)
            Debug.LogError("Assign a vehicle root for standalone testing.", this);
    }

    private void LateUpdate()
    {
        // Read STS-02 after its Update has processed the mouse.
        steeringInput = ReadSteeringInput();

        currentWheelAngle = steeringInput *
            Mathf.Clamp(maxWheelAngle, 0f, 540f);

        UpdateWheelVisual();

        // Only use this movement on an isolated prototype vehicle.
        if (standaloneTestMode && vehicleRoot != null)
        {
            ApplySteering(testSpeed, Time.deltaTime);

            vehicleRoot.Translate(
                Vector3.forward * testSpeed * Time.deltaTime,
                Space.Self
            );
        }
    }

    private float ReadSteeringInput()
    {
        if (!isActiveAndEnabled || inputSystem == null ||
            !inputSystem.IsSteering)
            return 0f;

        return Mathf.Clamp(inputSystem.SteeringInput, -1f, 1f);
    }

    private void UpdateWheelVisual()
    {
        if (steeringWheel == null)
            return;

        Vector3 axis = wheelLocalAxis.sqrMagnitude > 0.0001f
            ? wheelLocalAxis.normalized : Vector3.forward;

        float visualAngle = invertVisualRotation
            ? -currentWheelAngle : currentWheelAngle;

        // Rotate relative to the wheel's original local orientation.
        steeringWheel.localRotation = neutralWheelRotation *
            Quaternion.AngleAxis(visualAngle, axis);
    }

    // Calculates the change in vehicle heading in degrees.
    public float CalculateYawDelta(float forwardSpeed, float deltaTime)
    {
        if (float.IsNaN(forwardSpeed) || float.IsInfinity(forwardSpeed) ||
            float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
            return 0f;

        // Prevent turning in place and limit high-speed turning.
        float speedFactor = Mathf.Clamp01(
            Mathf.Abs(forwardSpeed) /
            Mathf.Max(0.01f, speedForFullTurn)
        );

        return ReadSteeringInput() * Mathf.Max(0f, maxTurnRate) *
            speedFactor * Mathf.Sign(forwardSpeed) *
            Mathf.Max(0f, deltaTime);
    }

    // Applies steering to a transform-based vehicle.
    public void ApplySteering(float forwardSpeed, float deltaTime)
    {
        if (vehicleRoot == null)
            return;

        float yawDelta = CalculateYawDelta(forwardSpeed, deltaTime);

        vehicleRoot.Rotate(0f, yawDelta, 0f, Space.World);
    }

    private void OnDisable()
    {
        steeringInput = 0f;
        currentWheelAngle = 0f;

        if (steeringWheel != null)
            steeringWheel.localRotation = neutralWheelRotation;
    }
}
