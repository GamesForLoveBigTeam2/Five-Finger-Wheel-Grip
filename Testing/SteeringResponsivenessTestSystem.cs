using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// TE-03 (issues #11 and #12): Observes STS-01, STS-02 and STS-03
/// during manual Play Mode tests. Does not drive or modify gameplay.
/// </summary>
[DefaultExecutionOrder(1000)]
public class SteeringResponsivenessTestSystem : MonoBehaviour
{
    [Header("System References")]
    [SerializeField] private SteeringWheelUISystem wheelUI;
    [SerializeField] private SteeringInputSystem inputSystem;
    [SerializeField] private SteeringMechanicsSystem mechanicsSystem;
    [SerializeField] private Transform wheelVisual;

   [Header("Expected Settings - Match STS-02 and STS-03")]
    [SerializeField, Min(0f)] private float expectedSensitivity = 0.01f;
    [SerializeField, Range(0f, 540f)] private float expectedMaxWheelAngle = 180f;
    [SerializeField] private Vector3 expectedWheelAxis = Vector3.forward;
    [SerializeField] private bool invertVisualRotation = true;
    [SerializeField, Min(0f)] private float expectedMaxTurnRate = 90f;
    [SerializeField, Min(0.01f)] private float expectedSpeedForFullTurn = 8f;

    [Header("Optional Isolated Vehicle Prototype Check")]
    [SerializeField] private bool verifyPrototypeVehicleYaw = false;
    [SerializeField] private Transform vehicleRoot;
    [SerializeField, Min(0f)] private float prototypeSpeed = 5f;

    [Header("Test Tolerances")]
    [SerializeField, Min(0.0001f)] private float inputTolerance = 0.001f;
   [SerializeField, Min(0.01f)] private float angleTolerance = 0.1f;
    [SerializeField, Min(1f)] private float slowFrameThresholdMs = 33.3f;

    [Header("Runtime Test Results")]
    [SerializeField] private int sampledFrames;
    [SerializeField] private int failedChecks;
    [SerializeField] private int activeFrames;
    [SerializeField] private int leftFrames;
    [SerializeField] private int rightFrames;
    [SerializeField] private int leftLimitFrames;
    [SerializeField] private int rightLimitFrames;
    [SerializeField] private int stationaryHoldFrames;
    [SerializeField] private int releaseCount;
    [SerializeField] private int outsideDragFrames;
    [SerializeField] private int vehicleTurnFrames;
    [SerializeField] private int slowSteeringFrames;
    [SerializeField] private float peakSteeringFrameMs;
    [SerializeField] private float peakVisualErrorDegrees;

    private readonly HashSet<string> reportedFailures = new HashSet<string>();
    private Quaternion neutralWheelRotation;
    private Quaternion previousVehicleRotation;
    private bool initialized;
    private bool previousActive;
    private float previousInput;
    private int interactionMismatchFrames;

    private void Start()
    {
        if (wheelUI == null || inputSystem == null || mechanicsSystem == null ||
            wheelVisual == null || (verifyPrototypeVehicleYaw && vehicleRoot == null))
        {
            Debug.LogError("[TE-03] Assign every required test reference.", this);
            enabled = false;
            return;
        }

         // Capture the original neutral orientation before the first test.
        neutralWheelRotation = wheelVisual.localRotation;

        if (vehicleRoot != null)
            previousVehicleRotation = vehicleRoot.rotation;

        initialized = true;
        Debug.Log("[TE-03] Test monitoring started. Click and drag the wheel.", this);
    }

    private void LateUpdate()
    {
        if (!initialized)
            return;

        if (wheelUI == null || inputSystem == null || mechanicsSystem == null ||
            wheelVisual == null || (verifyPrototypeVehicleYaw && vehicleRoot == null))
        {
            Check(false, "A required test reference was lost.");
            enabled = false;
            return;
        }

        sampledFrames++;

        bool active = inputSystem.IsSteering;
        float input = inputSystem.SteeringInput;
        float delta = inputSystem.HorizontalMouseDelta;
        Mouse mouse = Mouse.current;
        float rawDelta = mouse != null ? mouse.delta.ReadValue().x : 0f;

        Check(input >= -1f - inputTolerance && input <= 1f + inputTolerance,
            "Steering input exceeded its normalized limits.");

        // Allow one frame for UI cancellation when Update order differs.
        interactionMismatchFrames = wheelUI.IsInteracting != active
            ? interactionMismatchFrames + 1 : 0;

        Check(interactionMismatchFrames <= 1,
            "Wheel UI and steering input interaction states disagree.");
         if (active)
        {
            activeFrames++;

            Check(mouse != null && mouse.leftButton.isPressed,
                "Steering stayed active without the left mouse button.");

            if (input < -0.05f) leftFrames++;
            if (input > 0.05f) rightFrames++;
            if (input <= -1f + inputTolerance) leftLimitFrames++;
            if (input >= 1f - inputTolerance) rightLimitFrames++;

            if (previousActive)
            {
                // Independently verify one frame of accumulated mouse input.
                Check(Mathf.Abs(rawDelta - delta) <= 0.01f,
                    "Reported mouse delta differs from the Input System delta.");

                float expectedInput = Mathf.Clamp(
                    previousInput + rawDelta * expectedSensitivity, -1f, 1f);
                previousInput + rawDelta * expectedSensitivity, -1f, 1f);

                Check(Mathf.Abs(input - expectedInput) <= inputTolerance,
                    "Input is inconsistent with mouse movement and sensitivity.");

                if (Mathf.Abs(rawDelta) <= 0.01f &&
                    Mathf.Abs(previousInput) > 0.05f)
                    stationaryHoldFrames++;
            }
            else
            {
                // STS-02 intentionally ignores motion on the activation frame.
                Check(Mathf.Abs(input) <= inputTolerance &&
                    Mathf.Abs(delta) <= 0.01f,
                    "Steering did not start from neutral.");
            }

            float frameMs = Time.unscaledDeltaTime * 1000f;
            peakSteeringFrameMs = Mathf.Max(peakSteeringFrameMs, frameMs);
            if (frameMs > slowFrameThresholdMs) slowSteeringFrames++;
        }
        else
        {
   Check(Mathf.Abs(input) <= inputTolerance && Mathf.Abs(delta) <= 0.01f,
                "Steering did not return to neutral after release.");

            if (previousActive && Mathf.Abs(previousInput) > 0.05f)
                releaseCount++;

            if (mouse != null && mouse.leftButton.isPressed &&
                Mathf.Abs(rawDelta) > 0.01f && Application.isFocused)
                outsideDragFrames++;
        }

        Check(Mathf.Abs(mechanicsSystem.SteeringInput - input) <= inputTolerance,
            "STS-03 did not receive the same steering input as STS-02.");

        // Check both the angle calculation and the actual wheel transform.
        float expectedAngle = input * expectedMaxWheelAngle;

        Check(Mathf.Abs(mechanicsSystem.CurrentWheelAngle - expectedAngle)
            <= angleTolerance, "Wheel angle does not match steering input.");

        Vector3 axis = expectedWheelAxis.sqrMagnitude > 0.0001f
            ? expectedWheelAxis.normalized : Vector3.forward;
        float visualAngle = invertVisualRotation ? -expectedAngle : expectedAngle;

        Quaternion expectedWheelRotation = neutralWheelRotation *
            Quaternion.AngleAxis(visualAngle, axis);

        float visualError = Quaternion.Angle(
            expectedWheelRotation, wheelVisual.localRotation);

        peakVisualErrorDegrees = Mathf.Max(peakVisualErrorDegrees, visualError);
        Check(visualError <= angleTolerance,
            "Actual steering wheel rotation does not match the expected angle.");

        // Independently check stationary, slow, full, high and reverse speeds.
        VerifyYaw(input, 0f);
        VerifyYaw(input, expectedSpeedForFullTurn * 0.5f);
        VerifyYaw(input, expectedSpeedForFullTurn);
        VerifyYaw(input, expectedSpeedForFullTurn * 2f);
        VerifyYaw(input, -expectedSpeedForFullTurn);

        // Enable only when STS-03 standalone test mode is the sole mover.
        if (verifyPrototypeVehicleYaw)
        {
            float expectedYaw = ExpectedYaw(input, prototypeSpeed, Time.deltaTime);
            Quaternion expectedRotation =
                Quaternion.AngleAxis(expectedYaw, Vector3.up) * previousVehicleRotation;

          Check(Quaternion.Angle(expectedRotation, vehicleRoot.rotation)
                <= angleTolerance, "Prototype vehicle rotation did not match steering.");

            if (Mathf.Abs(expectedYaw) > angleTolerance)
                vehicleTurnFrames++;

            previousVehicleRotation = vehicleRoot.rotation;
        }

        previousInput = input;
        previousActive = active;
    }

    private float ExpectedYaw(float input, float speed, float deltaTime)
    {
        float speedFactor = Mathf.Clamp01(
            Mathf.Abs(speed) / Mathf.Max(0.01f, expectedSpeedForFullTurn));
        return input * expectedMaxTurnRate * speedFactor *
            Mathf.Sign(speed) * deltaTime;
    }

    private void VerifyYaw(float input, float speed)
    {
       // Use a one-second interval to check the requested turn rate.
        float actual = mechanicsSystem.CalculateYawDelta(speed, 1f);
        Check(Mathf.Abs(actual - ExpectedYaw(input, speed, 1f)) <= angleTolerance,
            "Vehicle turn-rate calculation is inconsistent at a tested speed.");
    }

    private void Check(bool passed, string message)
    {
        if (passed) return;

        failedChecks++;

        // Log each failure type once to avoid flooding the Console.
        if (reportedFailures.Add(message))
            Debug.LogError("[TE-03 FAIL] " + message, this);
    }

    [ContextMenu("Print TE-03 Test Summary")]
    public void PrintTestSummary()
    {
        if (!initialized)
        {
            Debug.LogWarning("[TE-03] Enter Play Mode to collect test results.", this);
            return;
        }

       bool covered = leftFrames > 0 && rightFrames > 0 &&
            leftLimitFrames > 0 && rightLimitFrames > 0 &&
            stationaryHoldFrames > 0 && releaseCount > 0 && outsideDragFrames > 0 &&
            (!verifyPrototypeVehicleYaw || vehicleTurnFrames > 0);

        string status = failedChecks > 0 ? "FAIL" : !covered ? "INCOMPLETE" :
            "NUMERICAL CHECKS PASSED - manual smoothness review required";

        Debug.Log($"[TE-03] {status}\n" +
            $"Sampled: {sampledFrames}, active: {activeFrames}, failures: {failedChecks}\n" +
            $"Left/right: {leftFrames}/{rightFrames}, limits: {leftLimitFrames}/{rightLimitFrames}\n" +
            $"Stationary hold: {stationaryHoldFrames}, releases: {releaseCount}, outside drag: {outsideDragFrames}\n" +
            $"Prototype yaw checked: {verifyPrototypeVehicleYaw}, turn frames: {vehicleTurnFrames}\n" +
            $"Peak wheel visual error: {peakVisualErrorDegrees:F3} deg\n" +
            $"Peak active frame time: {peakSteeringFrameMs:F1} ms, slow frames: {slowSteeringFrames}", this);
    }

    private void OnDisable()
    {
        if (initialized)
        {
            PrintTestSummary();
            initialized = false;
        }
    }
}
