using UnityEngine;

// GSA-03: Connects the current gear and speed management system
// to the actual movement of a 3D arcade-style vehicle.
[RequireComponent(typeof(Rigidbody))]
public class GearBasedVehicleMovementSystem : MonoBehaviour
{
    [Header("System Reference")]
    [SerializeField] private GearShiftSpeedManagementSystem speedManager;

    [Header("Driving Settings")]
    [Tooltip("0 = slow to a stop, 1 = request the full speed of the selected gear.")]
    [SerializeField, Range(0f, 1f)] private float throttle = 1f;

    private Rigidbody vehicleBody;

    // The HUD can read the actual forward speed and target speed in m/s
    // when one Unity unit represents one meter.
    public float CurrentSpeed
    {
        get
        {
            if (vehicleBody == null)
                return 0f;

            return Mathf.Max(0f, Vector3.Dot(
                vehicleBody.linearVelocity, GetForwardDirection()));
        }
    }

    public float TargetSpeed => speedManager != null
        ? speedManager.TargetSpeed : 0f;

    private void Awake()
    {
        vehicleBody = GetComponent<Rigidbody>();

        // Allow the speed manager to be on the car or a separate object.
        if (speedManager == null)
            speedManager = GetComponent<GearShiftSpeedManagementSystem>();

       if (speedManager == null)
        {
            Debug.LogError("Assign the GearShiftSpeedManagementSystem.", this);
            enabled = false;
            return;
        }

        if (vehicleBody.isKinematic)
        {
            Debug.LogError("Vehicle Rigidbody must not be kinematic.", this);
            enabled = false;
            return;
        }

        SetThrottle(throttle);
    }

    private void FixedUpdate()
    {
        if (vehicleBody.isKinematic || speedManager == null)
            return;

        Vector3 forward = GetForwardDirection();

        // Do not apply drive force when the car points straight up/down.
        if (forward.sqrMagnitude < 0.0001f)
            return;

        // Read the real forward velocity, including changes from collisions.
        float signedForwardSpeed = Vector3.Dot(
            vehicleBody.linearVelocity, forward);

        float actualForwardSpeed = Mathf.Max(0f, signedForwardSpeed);

        // The existing speed manager supplies the selected gear's speed.
        float gearSpeedLimit = speedManager.GetGearSpeedLimit();
        float requestedSpeed = gearSpeedLimit * throttle;

        // Reuse the existing acceleration and deceleration rates.
       float nextSpeed = speedManager.CalculateSpeed(
            actualForwardSpeed, requestedSpeed, Time.fixedDeltaTime);

        // Change only forward velocity. Preserve sideways motion and gravity.
        // A negative change slows the vehicle when the target speed drops.
        float speedChange = nextSpeed - signedForwardSpeed;

        vehicleBody.AddForce(
            forward * speedChange, ForceMode.VelocityChange);
    }

    // Optional connection for a future accelerator or race controller.
    public void SetThrottle(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            value = 0f;

        throttle = Mathf.Clamp01(value);
    }

    // Driving direction follows the car's current horizontal heading.
    // This keeps forward acceleration separate from gravity.
    private Vector3 GetForwardDirection()
    {
        Vector3 forward = vehicleBody.rotation * Vector3.forward;
        return Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
    }
}
