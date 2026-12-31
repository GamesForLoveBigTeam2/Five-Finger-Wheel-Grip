using System;
using UnityEngine;

/// <summary>
/// Race timer and event management for Five Finger Wheel Grip
/// (issue #29, RCT-02).
///
/// Tracks elapsed race time, starts when the race begins, stops when
/// the player finishes, and resets for a new race. Other systems react
/// through events instead of polling: the timer UI (#28) reads
/// <see cref="ElapsedTime"/>, and the record keeper (#32) can subscribe
/// to <see cref="OnRaceFinished"/> to compare the final time.
///
/// Finish detection has two routes:
/// - <see cref="FinishRace"/> called by whatever detects the finish
///   line crossing (trigger, checkpoint, game manager), or
/// - optionally, the Track's LapCompleted event when
///   <see cref="finishOnLapCompleted"/> is enabled in the Inspector.
/// </summary>
public class RaceTimer : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Optional Track whose LapCompleted event can finish the race. " +
             "Leave empty to find it automatically.")]
    [SerializeField] private Track track;

    [Header("Finish detection")]
    [Tooltip("Finish the race automatically when the Track reports a completed lap.")]
    [SerializeField] private bool finishOnLapCompleted = true;

    [Header("Debug")]
    [Tooltip("Log race start/finish/reset to the Console. Useful while testing; turn off for release.")]
    [SerializeField] private bool logRaceEvents = true;

    /// <summary>True while the timer is counting.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>True after the race has finished, until reset or restarted.</summary>
    public bool HasFinished { get; private set; }

    /// <summary>Elapsed race time in seconds. Frozen after finishing.</summary>
    public float ElapsedTime { get; private set; }

    /// <summary>The final time of the last finished race, in seconds.</summary>
    public float FinalTime { get; private set; }

    /// <summary>Fired when a race starts and the timer begins counting.</summary>
    public event Action OnRaceStarted;

    /// <summary>
    /// Fired once when the race finishes. Argument is the final time
    /// in seconds, ready for the record comparison in issue #32.
    /// </summary>
    public event Action<float> OnRaceFinished;

    /// <summary>Fired when the timer is reset for a new race.</summary>
    public event Action OnTimerReset;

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
    }

    private void OnEnable()
    {
        if (track != null)
        {
            track.LapCompleted += HandleLapCompleted;
        }
    }

    private void OnDisable()
    {
        if (track != null)
        {
            track.LapCompleted -= HandleLapCompleted;
        }
    }

    private void Update()
    {
        if (IsRunning)
        {
            ElapsedTime += Time.deltaTime;
        }
    }

    /// <summary>
    /// Starts a new race: resets the clock to zero and begins counting.
    /// Call this when the countdown ends / the race begins. Calling it
    /// while a race is already running restarts that race.
    /// </summary>
    public void StartRace()
    {
        ElapsedTime = 0f;
        FinalTime = 0f;
        HasFinished = false;
        IsRunning = true;

        if (logRaceEvents)
        {
            Debug.Log("Race started: timer running", this);
        }

        OnRaceStarted?.Invoke();
    }

    /// <summary>
    /// Finishes the race: stops the timer and records the final time.
    /// Call this when the player crosses the finish line. Ignored if
    /// the timer is not running, so repeated finish triggers are safe.
    /// </summary>
    /// <returns>True if this call finished the race, false if ignored.</returns>
    public bool FinishRace()
    {
        if (!IsRunning)
        {
            return false;
        }

        IsRunning = false;
        HasFinished = true;
        FinalTime = ElapsedTime;

        if (logRaceEvents)
        {
            Debug.Log(
                $"Race finished: final time {FormatTime(FinalTime)} ({FinalTime:0.000}s)",
                this);
        }

        OnRaceFinished?.Invoke(FinalTime);
        return true;
    }

    /// <summary>
    /// Resets the timer to zero and clears the finished state, ready
    /// for a new race. Does not start counting — call
    /// <see cref="StartRace"/> for that.
    /// </summary>
    public void ResetTimer()
    {
        IsRunning = false;
        HasFinished = false;
        ElapsedTime = 0f;
        FinalTime = 0f;

        if (logRaceEvents)
        {
            Debug.Log("Race timer reset", this);
        }

        OnTimerReset?.Invoke();
    }

    /// <summary>
    /// Formats a time in seconds as minutes:seconds.milliseconds,
    /// e.g. 83.456 becomes "1:23.456". The timer UI (#28) can use
    /// this directly.
    /// </summary>
    /// <param name="seconds">Time in seconds. Negative values show as zero.</param>
    public static string FormatTime(float seconds)
    {
        if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f)
        {
            seconds = 0f;
        }

        int minutes = Mathf.FloorToInt(seconds / 60f);
        float remaining = seconds - minutes * 60f;
        return $"{minutes}:{remaining:00.000}";
    }

    /// <summary>
    /// Track lap-completed handler: finishes the race when that
    /// behaviour is enabled in the Inspector.
    /// </summary>
    /// <param name="completedLaps">Laps completed so far, from Track.</param>
    private void HandleLapCompleted(int completedLaps)
    {
        if (finishOnLapCompleted)
        {
            FinishRace();
        }
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Start Race".
    /// </summary>
    [ContextMenu("Test: Start Race")]
    private void TestStartRace()
    {
        StartRace();
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Finish Race".
    /// </summary>
    [ContextMenu("Test: Finish Race")]
    private void TestFinishRace()
    {
        FinishRace();
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Reset Timer".
    /// </summary>
    [ContextMenu("Test: Reset Timer")]
    private void TestResetTimer()
    {
        ResetTimer();
    }
}