using System;
using UnityEngine;

/// <summary>
/// Off-road speed management for Five Finger Wheel Grip
/// (issue #17, ORP-02).
///
/// While the car is off-road (reported by <see cref="RoadSurfaceDetector"/>,
/// issue #16) the speed penalty multiplier applies, so the car slows down.
/// Back on the road the multiplier returns to 1 and normal speed is
/// restored. The change is smooth, not instant, so leaving the road feels
/// like dragging through grass instead of hitting a wall.
///
/// The vehicle movement system asks this class for the penalised speed:
///
///     float speed = offRoadSpeedManager.ApplyOffRoadPenalty(requestedSpeed);
///
/// This follows the same pattern as
/// GearShiftSpeedManagementSystem.CalculateSpeed: speed systems calculate,
/// the movement system moves the car. This class deliberately does not
/// write to Track.speed — in Track.cs that value is the circuit-generation
/// pace, and changing it rebuilds the circuit and resets CompletedLaps.
/// </summary>
public class OffRoadSpeedManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The RoadSurfaceDetector from issue #16. Leave empty to find it automatically.")]
    [SerializeField] private RoadSurfaceDetector surfaceDetector;

    [Header("Off-road penalty")]
    [Tooltip("Speed multiplier while off-road. 0.5 = half speed, 1 = no penalty.")]
    [Range(0f, 1f)]
    [SerializeField] private float offRoadSpeedMultiplier = 0.5f;

    [Tooltip("How fast the multiplier eases between road and off-road, per second. " +
             "Higher = snappier, lower = smoother.")]
    [Min(0.01f)]
    [SerializeField] private float transitionRate = 2f;

    [Header("Debug")]
    [Tooltip("Log every time the penalty starts or ends. Useful while testing; turn off for release.")]
    [SerializeField] private bool logPenaltyChanges = true;

    private bool warnedAboutMissingDetector;
    private bool penaltyWasActive;

    /// <summary>The configured off-road multiplier (0 to 1).</summary>
    public float OffRoadSpeedMultiplier => offRoadSpeedMultiplier;

    /// <summary>
    /// The multiplier right now. 1 on the road, easing down to
    /// <see cref="OffRoadSpeedMultiplier"/> off-road and back up again.
    /// </summary>
    public float CurrentMultiplier { get; private set; } = 1f;

    /// <summary>True while the car is off-road and the penalty applies.</summary>
    public bool IsPenaltyActive =>
        surfaceDetector != null && surfaceDetector.IsOffRoad;

    /// <summary>
    /// Fired when the penalty starts or ends (not every frame).
    /// Argument is true when the penalty becomes active, false when
    /// normal speed is restored.
    /// </summary>
    public event Action<bool> OnPenaltyChanged;

    private void Awake()
    {
        if (surfaceDetector == null)
        {
            surfaceDetector = GetComponent<RoadSurfaceDetector>();
        }

        if (surfaceDetector == null)
        {
            surfaceDetector = FindFirstObjectByType<RoadSurfaceDetector>();
        }

        // Start at the correct multiplier for wherever the car begins,
        // so there is no easing-in from the wrong speed on frame one.
        CurrentMultiplier = TargetMultiplier;
        penaltyWasActive = IsPenaltyActive;
    }

    private void Update()
    {
        if (surfaceDetector == null)
        {
            if (!warnedAboutMissingDetector)
            {
                warnedAboutMissingDetector = true;
                Debug.LogWarning(
                    "OffRoadSpeedManager: no RoadSurfaceDetector assigned or found " +
                    "in the scene, so the off-road penalty cannot apply. " +
                    "Assign the detector in the Inspector.",
                    this);
            }

            return;
        }

        CurrentMultiplier = Mathf.MoveTowards(
            CurrentMultiplier,
            TargetMultiplier,
            transitionRate * Time.deltaTime);

        bool penaltyActive = IsPenaltyActive;
        if (penaltyActive == penaltyWasActive)
        {
            return;
        }

        penaltyWasActive = penaltyActive;

        if (logPenaltyChanges)
        {
            Debug.Log(
                penaltyActive
                    ? $"Off-road penalty ON: speed x{offRoadSpeedMultiplier:0.00}"
                    : "Off-road penalty OFF: normal speed restored",
                this);
        }

        OnPenaltyChanged?.Invoke(penaltyActive);
    }

    private void OnValidate()
    {
        offRoadSpeedMultiplier = Mathf.Clamp01(offRoadSpeedMultiplier);
        transitionRate = Mathf.Max(0.01f, transitionRate);
    }

    /// <summary>
    /// The multiplier the car should be at for its current surface:
    /// the penalty off-road, 1 (no penalty) on the road.
    /// </summary>
    private float TargetMultiplier =>
        IsPenaltyActive ? offRoadSpeedMultiplier : 1f;

    /// <summary>
    /// Applies the current off-road penalty to a requested speed.
    /// Call this from the vehicle movement system once per movement
    /// update, after the gear speed limit:
    ///
    ///     float speed = gearSpeed.CalculateSpeed(actual, requested, dt);
    ///     speed = offRoadSpeed.ApplyOffRoadPenalty(speed);
    /// </summary>
    /// <param name="requestedSpeed">Speed before the off-road penalty, in units per second.</param>
    /// <returns>The speed after the penalty. Never negative.</returns>
    public float ApplyOffRoadPenalty(float requestedSpeed)
    {
        return NonNegative(requestedSpeed) * CurrentMultiplier;
    }

    /// <summary>
    /// What a speed would become fully off-road, ignoring the smooth
    /// transition. Useful for HUD previews and tests.
    /// </summary>
    /// <param name="requestedSpeed">Speed before the off-road penalty, in units per second.</param>
    /// <returns>The fully-penalised speed. Never negative.</returns>
    public float SpeedWhenOffRoad(float requestedSpeed)
    {
        return NonNegative(requestedSpeed) * offRoadSpeedMultiplier;
    }

    /// <summary>Rejects invalid inputs and prevents negative speed.</summary>
    private static float NonNegative(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return 0f;
        }

        return Mathf.Max(0f, value);
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the Inspector
    /// and choose "Test: Log Current Penalty". Shows the multiplier and
    /// what an example speed of 40 becomes right now.
    /// </summary>
    [ContextMenu("Test: Log Current Penalty")]
    private void TestLogCurrentPenalty()
    {
        Debug.Log(
            $"Penalty active: {IsPenaltyActive}, multiplier: {CurrentMultiplier:0.00}, " +
            $"example speed 40 -> {ApplyOffRoadPenalty(40f):0.0}",
            this);
    }
}