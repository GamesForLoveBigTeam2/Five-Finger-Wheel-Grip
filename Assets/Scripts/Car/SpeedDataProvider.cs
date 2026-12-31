using System;
using UnityEngine;

/// <summary>
/// Speed data and display logic for Five Finger Wheel Grip
/// (issue #26, SPD-02).
///
/// Retrieves the current car speed, converts it to MPH for display,
/// updates in real time, and shows zero when the car is stationary.
/// The speedometer UI (#25) reads <see cref="SpeedMph"/> /
/// <see cref="SpeedText"/> or subscribes to <see cref="OnSpeedChanged"/>
/// instead of reaching into the movement system itself.
///
/// Speed source, in order:
/// - a GearShiftSpeedManagementSystem assigned in the Inspector or
///   found in the scene (its CurrentSpeed, in metres per second), or
/// - <see cref="SetSpeedMps"/> called by the car movement system.
/// </summary>
public class SpeedDataProvider : MonoBehaviour
{
    /// <summary>Metres per second to miles per hour.</summary>
    public const float MpsToMph = 2.236936f;

    [Header("References")]
    [Tooltip("Optional gear speed system to read CurrentSpeed from. " +
             "Leave empty to find it automatically, or feed speed with SetSpeedMps.")]
    [SerializeField] private GearShiftSpeedManagementSystem gearSpeedSystem;

    [Header("Display")]
    [Tooltip("Speeds below this (MPH) display as zero, so a stopped car " +
             "never shows a flickering 0.1.")]
    [Min(0f)]
    [SerializeField] private float stationaryThresholdMph = 0.5f;

    [Tooltip("How fast the displayed speed catches up to the real speed, per second. " +
             "Higher = snappier needle, lower = smoother.")]
    [Min(0.01f)]
    [SerializeField] private float smoothingRate = 8f;

    [Header("Debug")]
    [Tooltip("Log the displayed speed when it changes by 1 MPH or more. " +
             "Useful while testing; turn off for release.")]
    [SerializeField] private bool logSpeedChanges = true;

    private float manualSpeedMps;
    private bool hasManualSpeed;
    private int lastLoggedMph = -1;

    /// <summary>Current car speed in metres per second, before conversion.</summary>
    public float SpeedMps { get; private set; }

    /// <summary>
    /// Current speed in MPH, smoothed for display and snapped to zero
    /// while stationary. This is what the speedometer shows.
    /// </summary>
    public float SpeedMph { get; private set; }

    /// <summary>True when the car is stopped (display speed is zero).</summary>
    public bool IsStationary => SpeedMph <= 0f;

    /// <summary>Display text for the speedometer, e.g. "42 MPH".</summary>
    public string SpeedText => $"{Mathf.RoundToInt(SpeedMph)} MPH";

    /// <summary>
    /// Fired when the rounded display speed changes.
    /// Argument is the new speed in MPH.
    /// </summary>
    public event Action<int> OnSpeedChanged;

    private void Awake()
    {
        if (gearSpeedSystem == null)
        {
            gearSpeedSystem = GetComponent<GearShiftSpeedManagementSystem>();
        }

        if (gearSpeedSystem == null)
        {
            gearSpeedSystem = FindFirstObjectByType<GearShiftSpeedManagementSystem>();
        }
    }

    private void Update()
    {
        SpeedMps = ReadSpeedMps();

        float targetMph = ConvertMpsToMph(SpeedMps);
        if (targetMph < stationaryThresholdMph)
        {
            targetMph = 0f;
        }

        SpeedMph = Mathf.MoveTowards(
            SpeedMph, targetMph, smoothingRate * 10f * Time.deltaTime);

        // Snap the last fraction to a clean zero when stopping.
        if (targetMph == 0f && SpeedMph < stationaryThresholdMph)
        {
            SpeedMph = 0f;
        }

        int roundedMph = Mathf.RoundToInt(SpeedMph);
        if (roundedMph == lastLoggedMph)
        {
            return;
        }

        lastLoggedMph = roundedMph;

        if (logSpeedChanges)
        {
            Debug.Log($"Speed: {SpeedText} ({SpeedMps:0.0} m/s)", this);
        }

        OnSpeedChanged?.Invoke(roundedMph);
    }

    private void OnValidate()
    {
        stationaryThresholdMph = Mathf.Max(0f, stationaryThresholdMph);
        smoothingRate = Mathf.Max(0.01f, smoothingRate);
    }

    /// <summary>
    /// Feeds the current car speed from the movement system.
    /// Use this when there is no gear speed system to read from;
    /// once called, it takes over as the speed source.
    /// </summary>
    /// <param name="speedMps">Current speed in metres per second.</param>
    public void SetSpeedMps(float speedMps)
    {
        manualSpeedMps = NonNegative(speedMps);
        hasManualSpeed = true;
    }

    /// <summary>
    /// Converts metres per second to miles per hour.
    /// </summary>
    /// <param name="speedMps">Speed in metres per second.</param>
    /// <returns>Speed in MPH, never negative.</returns>
    public static float ConvertMpsToMph(float speedMps)
    {
        return NonNegative(speedMps) * MpsToMph;
    }

    /// <summary>
    /// Reads the raw speed from the manual feed if one was given,
    /// otherwise from the gear speed system, otherwise zero.
    /// </summary>
    private float ReadSpeedMps()
    {
        if (hasManualSpeed)
        {
            return manualSpeedMps;
        }

        return gearSpeedSystem != null
            ? NonNegative(gearSpeedSystem.CurrentSpeed)
            : 0f;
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
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Set Speed 10 m/s" (about 22 MPH).
    /// </summary>
    [ContextMenu("Test: Set Speed 10 m/s")]
    private void TestSetSpeed10()
    {
        SetSpeedMps(10f);
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Set Speed 20 m/s" (about 45 MPH).
    /// </summary>
    [ContextMenu("Test: Set Speed 20 m/s")]
    private void TestSetSpeed20()
    {
        SetSpeedMps(20f);
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Stop Car". Display must reach 0 MPH.
    /// </summary>
    [ContextMenu("Test: Stop Car")]
    private void TestStopCar()
    {
        SetSpeedMps(0f);
    }
}