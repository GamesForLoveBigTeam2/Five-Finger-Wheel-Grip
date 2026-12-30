using System;
using UnityEngine;

/// <summary>
/// Race record data and storage for Five Finger Wheel Grip
/// (issue #34, RKE-01).
///
/// Establishes how race records are stored and implements saving and
/// loading the player's best time. The record survives closing the
/// game because it is kept in PlayerPrefs, which also works in the
/// WebGL build.
///
/// This script only stores and retrieves. Comparing a new time
/// against the record and deciding whether it is a new best is
/// issue #32, which will use <see cref="BestTime"/> and
/// <see cref="SaveBestTime"/> from here.
/// </summary>
public class RaceRecordStorage : MonoBehaviour
{
    /// <summary>PlayerPrefs key for the best race time, in seconds.</summary>
    public const string BestTimeKey = "FiveFingerWheelGrip.BestTimeSeconds";

    [Header("Debug")]
    [Tooltip("Log record save/load/clear to the Console. Useful while testing; turn off for release.")]
    [SerializeField] private bool logRecordEvents = true;

    /// <summary>True when a saved record exists.</summary>
    public bool HasRecord { get; private set; }

    /// <summary>
    /// The saved best time in seconds, loaded when the game starts.
    /// Meaningful only when <see cref="HasRecord"/> is true.
    /// </summary>
    public float BestTime { get; private set; }

    /// <summary>
    /// Fired after the stored record changes (saved or cleared).
    /// Arguments: whether a record exists, and the best time in seconds.
    /// </summary>
    public event Action<bool, float> OnRecordChanged;

    private void Awake()
    {
        LoadRecord();
    }

    /// <summary>
    /// Loads the saved record from storage. Called automatically when
    /// the game starts; call it again only if storage may have changed
    /// outside this component.
    /// </summary>
    /// <returns>True if a valid record was loaded.</returns>
    public bool LoadRecord()
    {
        if (!PlayerPrefs.HasKey(BestTimeKey))
        {
            HasRecord = false;
            BestTime = 0f;

            if (logRecordEvents)
            {
                Debug.Log("No saved race record yet", this);
            }

            return false;
        }

        float saved = PlayerPrefs.GetFloat(BestTimeKey, 0f);
        if (!IsValidTime(saved))
        {
            // Corrupt or impossible value: treat as no record rather
            // than showing the player a broken best time.
            HasRecord = false;
            BestTime = 0f;

            if (logRecordEvents)
            {
                Debug.LogWarning(
                    $"Saved race record was invalid ({saved}); ignoring it", this);
            }

            return false;
        }

        HasRecord = true;
        BestTime = saved;

        if (logRecordEvents)
        {
            Debug.Log($"Loaded race record: {FormatTime(BestTime)} ({BestTime:0.000}s)", this);
        }

        return true;
    }

    /// <summary>
    /// Saves a time as the player's best record, replacing any
    /// previous one, and writes it to storage immediately so it
    /// survives closing the game.
    /// </summary>
    /// <param name="timeSeconds">Best time in seconds. Must be positive.</param>
    /// <returns>True if the record was saved, false if the time was invalid.</returns>
    public bool SaveBestTime(float timeSeconds)
    {
        if (!IsValidTime(timeSeconds))
        {
            if (logRecordEvents)
            {
                Debug.LogWarning(
                    $"Refused to save invalid race record: {timeSeconds}", this);
            }

            return false;
        }

        HasRecord = true;
        BestTime = timeSeconds;

        PlayerPrefs.SetFloat(BestTimeKey, BestTime);
        PlayerPrefs.Save();

        if (logRecordEvents)
        {
            Debug.Log($"Saved race record: {FormatTime(BestTime)} ({BestTime:0.000}s)", this);
        }

        OnRecordChanged?.Invoke(HasRecord, BestTime);
        return true;
    }

    /// <summary>
    /// Deletes the saved record, e.g. for a "reset records" option.
    /// The next race will set a fresh record.
    /// </summary>
    public void ClearRecord()
    {
        HasRecord = false;
        BestTime = 0f;

        PlayerPrefs.DeleteKey(BestTimeKey);
        PlayerPrefs.Save();

        if (logRecordEvents)
        {
            Debug.Log("Race record cleared", this);
        }

        OnRecordChanged?.Invoke(HasRecord, BestTime);
    }

    /// <summary>
    /// Formats a time in seconds as minutes:seconds.milliseconds,
    /// e.g. 83.456 becomes "1:23.456". Same format as the race timer.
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

    /// <summary>A record time must be a real, positive number of seconds.</summary>
    private static bool IsValidTime(float seconds)
    {
        return !float.IsNaN(seconds)
            && !float.IsInfinity(seconds)
            && seconds > 0f;
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Save Record 1:23.456".
    /// </summary>
    [ContextMenu("Test: Save Record 1:23.456")]
    private void TestSaveRecord()
    {
        SaveBestTime(83.456f);
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Load Record".
    /// </summary>
    [ContextMenu("Test: Load Record")]
    private void TestLoadRecord()
    {
        LoadRecord();
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Clear Record".
    /// </summary>
    [ContextMenu("Test: Clear Record")]
    private void TestClearRecord()
    {
        ClearRecord();
    }
}