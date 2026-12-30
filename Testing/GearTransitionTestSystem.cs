using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// TE-01 (Issue #4) and TE-02 (Issue #7):
// Play Mode integration tests for gear selection and actual Rigidbody movement.
// Use only in an isolated QA scene. Do not attach to a production vehicle scene.
public class GearTransitionTestSystem : MonoBehaviour
{
    public enum TestSuite
    {
        Both,
        AccelerationOnly,
        DecelerationOnly
    }

    [Header("Test Selection")]
    [SerializeField] private TestSuite suite = TestSuite.Both;
    [SerializeField] private bool runOnStart;

   [Header("Scene References")]
    [SerializeField] private GearShiftDecelerationSystem gearSystem;
    [SerializeField] private GearSelectionSystem gearSelection;
    [SerializeField] private GearShiftSpeedManagementSystem speedManager;
    [SerializeField] private GearBasedVehicleMovementSystem vehicleMovement;
    [SerializeField] private Slider gearSlider;

    [Header("Expected Configuration (Independent Test Values)")]
    [SerializeField] private float[] expectedGearSpeeds =
        { 10f, 20f, 30f, 40f, 50f };
    [SerializeField, Min(0.01f)] private float expectedAcceleration = 10f;
    [SerializeField, Min(0.01f)] private float expectedDeceleration = 5f;

    [Header("Test Tolerances")]
    [SerializeField, Min(0.001f)] private float speedTolerance = 0.05f;
    [SerializeField, Min(0.001f)] private float stepTolerance = 0.03f;
    [SerializeField, Min(0.01f)] private float timeTolerance = 0.1f;
    [SerializeField, Min(0.01f)] private float timeoutMargin = 1f;

    private Rigidbody vehicleBody;
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private bool originalSliderInteractable;
    private bool isRunning;

    private int accelerationPassed;
    private int accelerationFailed;
    private int decelerationPassed;
    private int decelerationFailed;

    private void Start()
    {
        if (runOnStart)
            RunTests();
    }

    // Can also be called from the component's context menu during Play Mode.
    [ContextMenu("Run Gear Transition Tests")]
    public void RunTests()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || isRunning)
            return;

        if (!ValidateSetup())
            return;

        accelerationPassed = accelerationFailed = 0;
        decelerationPassed = decelerationFailed = 0;

        initialPosition = vehicleBody.position;
        initialRotation = vehicleBody.rotation;
        originalSliderInteractable = gearSlider.interactable;

        isRunning = true;

        // Prevent manual mouse input from interfering with automated test cases.
        // Programmatic Slider value changes still invoke the selection callback.
        gearSlider.interactable = false;

       StartCoroutine(RunTestSuite());
    }

    private bool ValidateSetup()
    {
        if (gearSystem == null || gearSelection == null || speedManager == null ||
            vehicleMovement == null || gearSlider == null)
            return SetupError("Assign all five scene references.");

        if (!gearSystem.isActiveAndEnabled ||
            !gearSelection.isActiveAndEnabled ||
            !speedManager.isActiveAndEnabled ||
            !vehicleMovement.isActiveAndEnabled ||
            !gearSlider.isActiveAndEnabled)
            return SetupError("All referenced systems must be enabled.");

        vehicleBody = vehicleMovement.GetComponent<Rigidbody>();

        if (vehicleBody == null || vehicleBody.isKinematic)
            return SetupError("Use a non-kinematic 3D Rigidbody.");

        if (vehicleBody.useGravity || vehicleBody.linearDamping > 0.0001f)
            return SetupError("For the isolated QA scene, disable gravity and set Linear Damping to 0.");

        if (expectedGearSpeeds == null || expectedGearSpeeds.Length < 2 ||
            expectedGearSpeeds.Length != gearSystem.MaxGear)
            return SetupError("Expected speeds must contain one entry for each configured gear.");

        for (int i = 0; i < expectedGearSpeeds.Length; i++)
        {
            if (!IsPositiveFinite(expectedGearSpeeds[i]) ||
                (i > 0 && expectedGearSpeeds[i] <= expectedGearSpeeds[i - 1]))
                return SetupError("Expected gear speeds must be positive and strictly increasing.");
        }

       if (!IsPositiveFinite(expectedAcceleration) ||
            !IsPositiveFinite(expectedDeceleration) ||
            !IsPositiveFinite(speedTolerance) ||
            !IsPositiveFinite(stepTolerance) ||
            !IsPositiveFinite(timeTolerance) ||
            !IsPositiveFinite(timeoutMargin) ||
            Time.fixedDeltaTime <= 0f || Time.timeScale <= 0f)
            return SetupError("Use positive finite test rates/tolerances and unpaused physics.");

        if (!gearSlider.wholeNumbers ||
            Mathf.Abs(gearSlider.minValue - 1f) > 0.001f ||
            Mathf.Abs(gearSlider.maxValue - gearSystem.MaxGear) > 0.001f)
            return SetupError("Slider must use whole numbers from 1 to MaxGear.");

        Vector3 forward = Vector3.ProjectOnPlane(
            vehicleBody.rotation * Vector3.forward, Vector3.up);

        if (forward.sqrMagnitude < 0.0001f)
            return SetupError("Vehicle forward direction cannot be vertical.");

        return true;
    }

    private bool SetupError(string message)
    {
 Debug.LogError("[GEAR TEST SETUP ERROR] " + message, this);
        return false;
    }

    private IEnumerator RunTestSuite()
    {
        Debug.Log("[GEAR TEST] Starting " + suite, this);

        // Allow all production components to finish their startup.
        vehicleMovement.SetThrottle(0f);
        vehicleBody.linearVelocity = Vector3.zero;
        yield return new WaitForFixedUpdate();

        int maxGear = expectedGearSpeeds.Length;

        if (suite != TestSuite.DecelerationOnly)
        {
            // Gear one from rest, followed by all adjacent upshifts.
            yield return TestTransition(true, 1, 1, 0f);

            for (int gear = 2; gear <= maxGear; gear++)
                yield return TestTransition(
                    true, gear - 1, gear, expectedGearSpeeds[gear - 2]);

            TestGearBoundary(true);
        }

       if (suite != TestSuite.AccelerationOnly)
        {
            // Each downshift begins at the previous gear's expected speed.
            for (int gear = maxGear; gear > 1; gear--)
                yield return TestTransition(
                    false, gear, gear - 1, expectedGearSpeeds[gear - 1]);

            // Also check a direct shift across multiple gears.
            if (maxGear > 2)
                yield return TestTransition(
                    false, maxGear, 1, expectedGearSpeeds[maxGear - 1]);

            TestGearBoundary(false);
        }

        string result =
            "[GEAR TEST SUMMARY] TE-01: " + accelerationPassed +
            " passed, " + accelerationFailed + " failed | TE-02: " +
            decelerationPassed + " passed, " + decelerationFailed + " failed.";

        if (accelerationFailed + decelerationFailed == 0)
            Debug.Log(result, this);
        else
            Debug.LogError(result, this);

        Cleanup();
    }

   private IEnumerator TestTransition(
        bool acceleration, int fromGear, int toGear, float startSpeed)
    {
        string testName = startSpeed == 0f
            ? "Start in gear 1"
            : "Gear " + fromGear + " -> " + toGear;

        // Independent, repeatable baseline for each test case.
        // After this setup, only the production movement code changes velocity.
        vehicleBody.position = initialPosition;
        vehicleBody.rotation = initialRotation;
        vehicleBody.angularVelocity = Vector3.zero;

        Vector3 forward = Vector3.ProjectOnPlane(
            initialRotation * Vector3.forward, Vector3.up).normalized;

        gearSlider.value = fromGear;
        vehicleBody.linearVelocity = forward * startSpeed;
        vehicleMovement.SetThrottle(1f);

        if (!GearMatches(fromGear))
        {
            Report(acceleration, testName, false,
                "Starting gear or configured speed did not match.");
            yield break;
        }

      // Exercise the actual Slider -> GearSelectionSystem -> shared gear path.
        gearSlider.value = toGear;

        if (!GearMatches(toGear))
        {
            Report(acceleration, testName, false,
                "Requested gear did not reach the shared gear/speed systems.");
            yield break;
        }

        float target = expectedGearSpeeds[toGear - 1];
        float rate = acceleration ? expectedAcceleration : expectedDeceleration;
        float expectedTime = Mathf.Abs(target - startSpeed) / rate;
        float dt = Time.fixedDeltaTime;
        float timeout = expectedTime + timeoutMargin + 3f * dt;

        float elapsed = 0f;
        float previousSpeed = vehicleMovement.CurrentSpeed;
        float largestStepError = 0f;
        float firstReachedTime = -1f;
        int stableSamples = 0;
        bool validSamples = true;
        bool targetMatches = true;

      Vector3 startPosition = vehicleBody.position;
        WaitForFixedUpdate wait = new WaitForFixedUpdate();

        while (elapsed < timeout && stableSamples < 3)
        {
            yield return wait;

            elapsed += dt;

            // Read observed Rigidbody speed rather than the speed manager's
            // calculated/commanded speed.
            float actualSpeed = vehicleMovement.CurrentSpeed;
            float expectedNext = Mathf.MoveTowards(previousSpeed, target, rate * dt);

            if (float.IsNaN(actualSpeed) || float.IsInfinity(actualSpeed))
            {
                validSamples = false;
                break;
            }

            float error = Mathf.Abs(actualSpeed - expectedNext);
            largestStepError = Mathf.Max(largestStepError, error);

            // Catch sudden jumps, incorrect rates, overshoot and movement in
            // the wrong direction.
            if (error > stepTolerance ||
                (acceleration && actualSpeed < previousSpeed - speedTolerance) ||
                (!acceleration && actualSpeed > previousSpeed + speedTolerance) ||
                actualSpeed < Mathf.Min(startSpeed, target) - speedTolerance ||
                actualSpeed > Mathf.Max(startSpeed, target) + speedTolerance)
                validSamples = false;

            if (Mathf.Abs(vehicleMovement.TargetSpeed - target) > speedTolerance)
                targetMatches = false;

            if (Mathf.Abs(actualSpeed - target) <= speedTolerance)
            {
                if (firstReachedTime < 0f)
                    firstReachedTime = elapsed;

                stableSamples++;
            }
            else
            {
                stableSamples = 0;
            }

            previousSpeed = actualSpeed;
            }

        float distance = Vector3.Dot(vehicleBody.position - startPosition, forward);

        // Account for fixed-step sampling and the target speed tolerance.
        float allowedTimeError = Mathf.Max(
            timeTolerance, 2f * dt + speedTolerance / rate);

        bool timingMatches = firstReachedTime >= 0f &&
            Mathf.Abs(firstReachedTime - expectedTime) <= allowedTimeError;

        bool pass = validSamples && targetMatches && timingMatches &&
            stableSamples >= 3 && GearMatches(toGear) && distance > 0.01f;

        string measuredTime = firstReachedTime >= 0f
            ? firstReachedTime.ToString("F2") + "s"
            : "not reached";

        Report(acceleration, testName, pass,
            $"Start: {startSpeed:F2} m/s | Expected: {target:F2} m/s | " +
            $"Observed: {previousSpeed:F2} m/s | " +
            $"Expected time: {expectedTime:F2}s | Observed: {measuredTime} | " +
            $"Max step error: {largestStepError:F3} m/s | Distance: {distance:F2} m | " +
            $"Correct target: {targetMatches} | Smooth steps: {validSamples} | " +
            $"Correct timing: {timingMatches}");
    }

    private bool GearMatches(int gear)
    {
 return gearSystem.CurrentGear == gear &&
            gearSelection.CurrentGear == gear &&
            Mathf.Abs(gearSlider.value - gear) < 0.001f &&
            Mathf.Abs(speedManager.GetGearSpeedLimit() -
                expectedGearSpeeds[gear - 1]) <= speedTolerance;
    }

    private void TestGearBoundary(bool upper)
    {
        int boundary = upper ? expectedGearSpeeds.Length : 1;
        int invalidGear = upper ? boundary + 1 : 0;

        gearSlider.value = boundary;

        bool rejected = !gearSelection.TrySelectGear(invalidGear);

        if (upper)
            gearSelection.ShiftUp();
        else
            gearSelection.ShiftDown();

        bool pass = rejected && GearMatches(boundary);

        Report(upper, upper ? "Maximum gear limit" : "Minimum gear limit",
            pass, "Attempted gear " + invalidGear +
                   " | Current gear: " + gearSystem.CurrentGear);
    }

    private void Report(bool acceleration, string name, bool pass, string details)
    {
        if (acceleration)
        {
            if (pass) accelerationPassed++;
            else accelerationFailed++;
        }
        else
        {
            if (pass) decelerationPassed++;
            else decelerationFailed++;
        }

        string issue = acceleration ? "TE-01" : "TE-02";
        string message = (pass ? "[PASS] " : "[FAIL] ") + issue +
            " | " + name + " | " + details;

        if (pass)
            Debug.Log(message, this);
        else
            Debug.LogError(message, this);
    }

    private static bool IsPositiveFinite(float value)
    {
        return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private void Cleanup()
    {
        isRunning = false;

        if (vehicleMovement != null)
            vehicleMovement.SetThrottle(0f);

        if (vehicleBody != null && !vehicleBody.isKinematic)
        {
            vehicleBody.linearVelocity = Vector3.zero;
            vehicleBody.angularVelocity = Vector3.zero;
        }

        if (gearSlider != null)
            gearSlider.interactable = originalSliderInteractable;
    }

    private void OnDisable()
    {
        if (!isRunning)
            return;

        StopAllCoroutines();
        Cleanup();

      Debug.LogWarning("[GEAR TEST] Tests interrupted; results are incomplete.", this);
    }
}
