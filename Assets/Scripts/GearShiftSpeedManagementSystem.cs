using UnityEngine;

// GSD-02: Gear-based speed limits and smooth deceleration.
public class GearShiftSpeedManagementSystem : MonoBehaviour
{
    [Header("System Reference")]
    [SerializeField] private GearShiftDecelerationSystem gearSystem;

    [Header("Gear Speed Limits (m/s)")]
    [SerializeField] private float[] gearSpeedLimits =
    {
        10f, 20f, 30f, 40f, 50f
    };

    [Header("Speed Adjustment Rates (m/s squared)")]
    [SerializeField, Min(0.01f)] private float accelerationRate = 10f;
    [SerializeField, Min(0.01f)] private float decelerationRate = 5f;

    [Header("Runtime Speed (m/s)")]
    [SerializeField] private float currentSpeed;
    [SerializeField] private float targetSpeed;

    [Header("Standalone Prototype Testing")]
    [SerializeField] private bool standaloneTestMode = false;
    [SerializeField, Min(0f)] private float testRequestedSpeed = 50f;

    // The HUD can read these values.
    public float CurrentSpeed => currentSpeed;
    public float TargetSpeed => targetSpeed;

    private void Awake()
    {
        if (gearSystem == null)
            Debug.LogError("Assign the GearShiftDecelerationSystem.", this);

        if (gearSpeedLimits == null || gearSpeedLimits.Length == 0)
            Debug.LogError("Configure at least one gear speed limit.", this);

        currentSpeed = NonNegative(currentSpeed);
    }

    // Optional test movement for a separate prototype object.
    // Keep disabled when the actual vehicle movement script is used.
    private void Update()
    {
        if (!standaloneTestMode)
            return;

        float speed = CalculateSpeed(
            currentSpeed, testRequestedSpeed, Time.deltaTime);

        transform.Translate(Vector3.forward * speed * Time.deltaTime,
            Space.Self);
    }

    // Returns the speed limit of the gear selected in GSD-01.
    public float GetGearSpeedLimit()
    {
        if (gearSystem == null || gearSpeedLimits == null ||
            gearSpeedLimits.Length == 0)
            return 0f;

        // First gear maps to array index zero.
        int index = Mathf.Clamp(
            gearSystem.CurrentGear - 1, 0, gearSpeedLimits.Length - 1);

        return NonNegative(gearSpeedLimits[index]);
    }

    // Call from the vehicle movement system once per movement update.
    // actualSpeed and requestedSpeed must be in Unity units per second.
    // requestedSpeed is the target before the gear limit is applied.
    public float CalculateSpeed(
        float actualSpeed, float requestedSpeed, float deltaTime)
    {
        actualSpeed = NonNegative(actualSpeed);
        requestedSpeed = NonNegative(requestedSpeed);
        deltaTime = NonNegative(deltaTime);

        // The requested speed cannot exceed the selected gear's limit.
        targetSpeed = Mathf.Min(requestedSpeed, GetGearSpeedLimit());

        // Reduce speed smoothly when the target is below actual speed.
        float changeRate = actualSpeed > targetSpeed
            ? decelerationRate
            : accelerationRate;

        changeRate = Mathf.Max(0.01f, NonNegative(changeRate));

        currentSpeed = Mathf.MoveTowards(
            actualSpeed, targetSpeed, changeRate * deltaTime);

        // Prevent invalid or negative forward speed.
        currentSpeed = NonNegative(currentSpeed);

        return currentSpeed;
    }

    // Reject invalid inputs and prevent unintended reverse movement.
    private static float NonNegative(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            return 0f;

        return Mathf.Max(0f, value);
    }
}
