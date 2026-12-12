using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChange : MonoBehaviour
{
    public static event System.Action<string> OnSceneChanged;

    private static readonly Stack<string> sceneHistory = new Stack<string>();
    private static bool isInitialized;

    private void Awake()
    {
        if (isInitialized) return;

        isInitialized = true;
        DontDestroyOnLoad(gameObject);

        // seed history with the starting scene
        var start = SceneManager.GetActiveScene().name;
        if (sceneHistory.Count == 0) sceneHistory.Push(start);
    }

    // ---- Core loader that records history ----
    private static void Load(string sceneName, bool resetHistory = false)
    {
        // optional: treat certain scenes as roots and reset history
        if (resetHistory)
        {
            sceneHistory.Clear();
            sceneHistory.Push(sceneName);
            SceneManager.LoadScene(sceneName);
            return;
        }

        string current = SceneManager.GetActiveScene().name;

        // Don’t push duplicates (e.g., reloading same scene)
        if (sceneHistory.Count == 0 || sceneHistory.Peek() != current)
            sceneHistory.Push(current);

        OnSceneChanged?.Invoke(sceneName);
        SceneManager.LoadScene(sceneName);
    }

    // ---- Public API ----
    public static void LoadTitle()         => Load("TitleScene", resetHistory: true);
    public static void LoadCloset()        => Load("ClosetScene");
    public static void LoadDrivingGame()   => Load("DrivingGameScene");
    public static void LoadLeaderboard()   => Load("NewLeaderboard");
    public static void LoadOptions()       => Load("OptionsScene");
    public static void LoadPlayMenu()      => Load("PlayScene");
    public static void LoadSelector()      => Load("_SelectorScene");
    public static void LoadBath()          => Load("BathScene");
    public static void LoadFeed()          => Load("FeedScene");
    public static void LoadFetch()         => Load("FetchScene");
    public static void LoadHideAndSeek()   => Load("HideNSeekScene");
    public static void LoadTOW()           => Load("TugOWarScene");
    public static void LoadWalk()          => Load("WalkScene");
    public static void LoadFeedInstructions() => Load("FeedingInstructions");
    public static void LoadCredits()       => Load("CreditsScene");
    public static void LoadShop()       => Load("ShopScene");

    public void GoBack()
    {
        if (sceneHistory.Count <= 0)
        {
            Debug.LogWarning("History empty.");
            return;
        }

        // Remove the current scene (top of stack is the scene we came *from*)
        string previous = sceneHistory.Pop();

        // If stack became empty, fall back to previous variable we just popped
        if (sceneHistory.Count == 0)
        {
            SceneManager.LoadScene(previous);
            return;
        }

        string target = sceneHistory.Peek();
        Time.timeScale = 1f;
        OnSceneChanged?.Invoke(target);
        SceneManager.LoadScene(target);
    }

    // Keeps your older call working
    public static void LeaveAdoptionScene()
    {
        if (Data.GetPlayerData().hasAdoptPet)
            LoadOptions();
        else
            LoadDrivingGame();
    }
}
