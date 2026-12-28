using System;
using UnityEngine;

/// <summary>
/// Road boundaries and surface detection for Five Finger Wheel Grip
/// (issue #16, ORP-01).
///
/// The playable road area is defined by <see cref="roadHalfWidth"/> in
/// the same units as <see cref="Track.lateralOffset"/> (-1 to 1, where
/// 0 is the centre of the road). While the car's lateral offset stays
/// inside that boundary the surface is <see cref="RoadSurface.Road"/>;
/// once it crosses the boundary on either side the surface becomes
/// <see cref="RoadSurface.OffRoad"/>.
///
/// Other systems read <see cref="CurrentSurface"/> / <see cref="IsOffRoad"/>
/// and subscribe to <see cref="OnSurfaceChanged"/> — for example the
/// off-road speed management in issue #17 (ORP-02) can apply its speed
/// penalty when the surface changes to OffRoad and remove it on Road.
/// This class only detects the surface; it does not change speed,
/// steering, or the track itself.
/// </summary>
public class RoadSurfaceDetector : MonoBehaviour
{
    /// <summary>The two surfaces the car can be on.</summary>
    public enum RoadSurface
    {
        Road,
        OffRoad
    }

    [Header("References")]
    [Tooltip("The Track that owns lateralOffset. Leave empty to find it automatically.")]
    [SerializeField] private Track track;

    [Header("Road boundary")]
    [Tooltip("Half-width of the playable road in lateralOffset units. " +
             "0 is the road centre, 1 is the furthest the car can move sideways. " +
             "Beyond this value on either side counts as off-road.")]
    [Range(0f, 1f)]
    [SerializeField] private float roadHalfWidth = 0.8f;

    [Header("Debug")]
    [Tooltip("Log every surface change to the Console. Useful while testing; turn off for release.")]
    [SerializeField] private bool logSurfaceChanges = true;

    private bool warnedAboutMissingTrack;

    /// <summary>The surface the car is on right now.</summary>
    public RoadSurface CurrentSurface { get; private set; } = RoadSurface.Road;

    /// <summary>True when the car is outside the road boundary.</summary>
    public bool IsOffRoad => CurrentSurface == RoadSurface.OffRoad;

    /// <summary>True when the car is inside the road boundary.</summary>
    public bool IsOnRoad => CurrentSurface == RoadSurface.Road;

    /// <summary>The configured road half-width, in lateralOffset units.</summary>
    public float RoadHalfWidth => roadHalfWidth;

    /// <summary>
    /// The car's current sideways position, read from the Track.
    /// 0 when no Track is assigned/found.
    /// </summary>
    public float LateralOffset => track != null ? track.lateralOffset : 0f;

    /// <summary>
    /// How far past the road boundary the car is, in lateralOffset units.
    /// 0 while on the road; grows the further off-road the car goes.
    /// Issue #17 can use this to scale the off-road speed penalty.
    /// </summary>
    public float DistanceBeyondBoundary =>
        Mathf.Max(0f, Mathf.Abs(LateralOffset) - roadHalfWidth);

    /// <summary>
    /// Fired only when the surface actually changes (not every frame).
    /// Arguments are (previousSurface, newSurface).
    /// </summary>
    public event Action<RoadSurface, RoadSurface> OnSurfaceChanged;

    private void Awake()
    {
        if (track == null)
        {
            track = GetComponent<Track>();
        }

        if (track == null)
        {
            track = FindFirstObjectByType<Track>();
        }

        // Set the starting surface from wherever the car begins,
        // without firing the event for this initial state.
        CurrentSurface = SurfaceForOffset(LateralOffset);
    }

    private void Update()
    {
        if (track == null)
        {
            if (!warnedAboutMissingTrack)
            {
                warnedAboutMissingTrack = true;
                Debug.LogWarning(
                    "RoadSurfaceDetector: no Track assigned or found in the scene, " +
                    "so the surface cannot be detected. Assign the Track in the Inspector.",
                    this);
            }

            return;
        }

        Evaluate(track.lateralOffset);
    }

    private void OnValidate()
    {
        roadHalfWidth = Mathf.Clamp01(roadHalfWidth);
    }

    /// <summary>
    /// Which surface a given sideways position belongs to.
    /// Inside the boundary (including exactly on it) is road;
    /// beyond it on either side is off-road.
    /// </summary>
    public RoadSurface SurfaceForOffset(float lateralOffset)
    {
        return Mathf.Abs(lateralOffset) > roadHalfWidth
            ? RoadSurface.OffRoad
            : RoadSurface.Road;
    }

    /// <summary>
    /// Checks a sideways position against the road boundary and updates
    /// <see cref="CurrentSurface"/>, firing <see cref="OnSurfaceChanged"/>
    /// only when the surface actually changes. Called every frame from
    /// the Track's lateralOffset; also public so steering/test code can
    /// feed a position directly.
    /// </summary>
    /// <returns>True if the surface changed, false if it stayed the same.</returns>
    public bool Evaluate(float lateralOffset)
    {
        RoadSurface newSurface = SurfaceForOffset(lateralOffset);
        if (newSurface == CurrentSurface)
        {
            return false;
        }

        RoadSurface previousSurface = CurrentSurface;
        CurrentSurface = newSurface;

        if (logSurfaceChanges)
        {
            Debug.Log(
                $"Surface changed: {previousSurface} -> {newSurface} " +
                $"(lateralOffset {lateralOffset:0.00}, roadHalfWidth {roadHalfWidth:0.00})",
                this);
        }

        OnSurfaceChanged?.Invoke(previousSurface, newSurface);
        return true;
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the Inspector
    /// and choose "Test: Move Off Road". Moves the car past the boundary
    /// so the surface change is visible in the Console.
    /// </summary>
    [ContextMenu("Test: Move Off Road")]
    private void TestMoveOffRoad()
    {
        if (track != null)
        {
            track.lateralOffset = Mathf.Min(1f, roadHalfWidth + 0.15f);
        }

        Evaluate(LateralOffset);
        Debug.Log($"Surface: {CurrentSurface} (IsOffRoad: {IsOffRoad})", this);
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the Inspector
    /// and choose "Test: Move On Road". Returns the car to the road centre.
    /// </summary>
    [ContextMenu("Test: Move On Road")]
    private void TestMoveOnRoad()
    {
        if (track != null)
        {
            track.lateralOffset = 0f;
        }

        Evaluate(LateralOffset);
        Debug.Log($"Surface: {CurrentSurface} (IsOffRoad: {IsOffRoad})", this);
    }
}