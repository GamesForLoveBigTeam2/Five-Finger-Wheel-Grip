
using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState
    {
        Ready,
        Playing,
        Paused,
        Finished
    }

    [Header("Game Settings")]
    [SerializeField] private Track track;
    [SerializeField] private int lapsToWin = 1;

    [Header("UI References")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject finishPanel;

    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text finalTimeText;

    public GameState CurrentState { get; private set; }

    public float ElapsedTime { get; private set; }

    private void Awake()
    {
        // Singleton setup
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;

        Time.timeScale = 1f;

        CurrentState = GameState.Ready;
        ElapsedTime = 0f;

        if (track != null)
        {
            track.paused = true;
        }

        UpdatePanels();
        UpdateTimerDisplay();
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
        if (CurrentState != GameState.Playing)
            return;

        ElapsedTime += Time.deltaTime;

        UpdateTimerDisplay();
    }

    // Start a new race
    public void StartRace()
    {
        if (CurrentState == GameState.Finished)
        {
            RestartRace();
            return;
        }

        Time.timeScale = 1f;

        CurrentState = GameState.Playing;

        if (track != null)
        {
            track.paused = false;
        }

        UpdatePanels();
    }

    // Pause the race
    public void PauseRace()
    {
        if (CurrentState != GameState.Playing)
            return;

        CurrentState = GameState.Paused;

        if (track != null)
        {
            track.paused = true;
        }

        Time.timeScale = 0f;

        UpdatePanels();
    }

    // Resume the race
    public void ResumeRace()
    {
        if (CurrentState != GameState.Paused)
            return;

        Time.timeScale = 1f;

        CurrentState = GameState.Playing;

        if (track != null)
        {
            track.paused = false;
        }

        UpdatePanels();
    }

    // Restart the race
    public void RestartRace()
    {
        Time.timeScale = 1f;

        ElapsedTime = 0f;

        if (track != null)
        {
            // track.ResetTrack();
        }

        CurrentState = GameState.Playing;

        if (track != null)
        {
            track.paused = false;
        }

        UpdateTimerDisplay();
        UpdatePanels();
    }

    // Called when Track completes a lap
    private void HandleLapCompleted(int completedLaps)
    {
        if (CurrentState != GameState.Playing)
            return;

        if (completedLaps >= lapsToWin)
        {
            FinishRace();
        }
    }

    // Finish the race
    private void FinishRace()
    {
        CurrentState = GameState.Finished;

        if (track != null)
        {
            track.paused = true;
        }

        Time.timeScale = 0f;

        if (finalTimeText != null)
        {
            finalTimeText.text = FormatTime(ElapsedTime);
        }

        UpdatePanels();
    }

    // Update the timer UI
    private void UpdateTimerDisplay()
    {
        if (timerText != null)
        {
            timerText.text = FormatTime(ElapsedTime);
        }
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        float seconds = time % 60f;

        return $"{minutes:00}:{seconds:00.000}";
    }

    // Control menu visibility
    private void UpdatePanels()
    {
        if (startPanel != null)
            startPanel.SetActive(CurrentState == GameState.Ready);

        if (pausePanel != null)
            pausePanel.SetActive(CurrentState == GameState.Paused);

        if (finishPanel != null)
            finishPanel.SetActive(CurrentState == GameState.Finished);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        Time.timeScale = 1f;
    }
}
