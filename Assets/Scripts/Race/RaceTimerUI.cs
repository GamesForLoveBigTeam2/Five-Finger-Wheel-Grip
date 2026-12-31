using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Timer UI and display for Five Finger Wheel Grip
/// (issue #28, RCT-01).
///
/// Shows the race timer on screen during gameplay, formatted as
/// minutes:seconds.milliseconds (e.g. 1:23.456).
///
/// The UI builds its own Canvas and text at runtime, so no scene
/// setup is needed: add this component to any object and press Play.
/// Styling (font, size, position, colour) is configurable in the
/// Inspector, and an existing Text can be assigned instead if the
/// team builds a shared HUD canvas later.
///
/// Feed it from the race timer (#29) with <see cref="SetElapsedTime"/>,
/// or let it count on its own with <see cref="StartCounting"/> /
/// <see cref="StopCounting"/>.
/// </summary>
public class RaceTimerUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Optional existing UI Text to display the time in. " +
             "Leave empty and the UI creates its own Canvas and text.")]
    [SerializeField] private Text timerText;

    [Header("Style (auto-created UI only)")]
    [Tooltip("Font size of the timer text.")]
    [Min(8)]
    [SerializeField] private int fontSize = 48;

    [Tooltip("Colour of the timer text.")]
    [SerializeField] private Color textColor = Color.white;

    [Tooltip("Add a dark outline so the time stays readable over the road and sky.")]
    [SerializeField] private bool useOutline = true;

    [Tooltip("Distance from the top of the screen, in pixels.")]
    [Min(0f)]
    [SerializeField] private float topMargin = 24f;

    [Header("Behaviour")]
    [Tooltip("Show 0:00.000 as soon as the game starts.")]
    [SerializeField] private bool showOnStart = true;

    private float elapsedTime;
    private bool counting;
    private string lastShownText;

    /// <summary>The time currently shown, in seconds.</summary>
    public float DisplayedTime => elapsedTime;

    /// <summary>True while the UI is counting time on its own.</summary>
    public bool IsCounting => counting;

    private void Awake()
    {
        if (timerText == null)
        {
            timerText = CreateTimerText();
        }
    }

    private void Start()
    {
        if (showOnStart)
        {
            ShowTime(0f);
        }
        else
        {
            SetVisible(false);
        }
    }

    private void Update()
    {
        if (counting)
        {
            elapsedTime += Time.deltaTime;
            RefreshText();
        }
    }

    private void OnValidate()
    {
        fontSize = Mathf.Max(8, fontSize);
        topMargin = Mathf.Max(0f, topMargin);
    }

    /// <summary>
    /// Shows the given elapsed time. The race timer (#29) calls this
    /// every frame, or whenever its time changes.
    /// </summary>
    /// <param name="seconds">Elapsed race time in seconds.</param>
    public void SetElapsedTime(float seconds)
    {
        elapsedTime = NonNegative(seconds);
        RefreshText();
    }

    /// <summary>
    /// Starts counting from zero on its own, for use before the race
    /// timer is wired in. Stops any external feeding until
    /// <see cref="StopCounting"/> is called.
    /// </summary>
    public void StartCounting()
    {
        elapsedTime = 0f;
        counting = true;
        SetVisible(true);
        RefreshText();
    }

    /// <summary>Stops counting and freezes the displayed time.</summary>
    public void StopCounting()
    {
        counting = false;
        RefreshText();
    }

    /// <summary>Resets the display to 0:00.000 and stops counting.</summary>
    public void ResetDisplay()
    {
        counting = false;
        ShowTime(0f);
    }

    /// <summary>Shows or hides the timer on screen.</summary>
    /// <param name="visible">True to show, false to hide.</param>
    public void SetVisible(bool visible)
    {
        if (timerText != null)
        {
            timerText.gameObject.SetActive(visible);
        }
    }

    /// <summary>
    /// Formats a time in seconds as minutes:seconds.milliseconds,
    /// e.g. 83.456 becomes "1:23.456".
    /// </summary>
    /// <param name="seconds">Time in seconds. Negative values show as zero.</param>
    public static string FormatTime(float seconds)
    {
        seconds = NonNegative(seconds);
        int minutes = Mathf.FloorToInt(seconds / 60f);
        float remaining = seconds - minutes * 60f;
        return $"{minutes}:{remaining:00.000}";
    }

    /// <summary>Sets and shows a time in one call.</summary>
    private void ShowTime(float seconds)
    {
        elapsedTime = NonNegative(seconds);
        SetVisible(true);
        RefreshText();
    }

    /// <summary>
    /// Updates the text only when the shown string actually changes,
    /// so the UI is not rebuilt every frame for nothing.
    /// </summary>
    private void RefreshText()
    {
        if (timerText == null)
        {
            return;
        }

        string text = FormatTime(elapsedTime);
        if (text == lastShownText)
        {
            return;
        }

        lastShownText = text;
        timerText.text = text;
    }

    /// <summary>
    /// Builds a screen-space Canvas with the timer text centred at
    /// the top of the screen, scaled to any resolution.
    /// </summary>
    private Text CreateTimerText()
    {
        var canvasObject = new GameObject("RaceTimerCanvas");
        canvasObject.transform.SetParent(transform, false);

        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var textObject = new GameObject("RaceTimerText");
        textObject.transform.SetParent(canvasObject.transform, false);

        var rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -topMargin);
        rect.sizeDelta = new Vector2(600f, 90f);

        var text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = textColor;
        text.alignment = TextAnchor.UpperCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = "0:00.000";

        if (useOutline)
        {
            var outline = textObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        return text;
    }

    /// <summary>Rejects invalid inputs and prevents negative time.</summary>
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
    /// Inspector and choose "Test: Start Counting".
    /// </summary>
    [ContextMenu("Test: Start Counting")]
    private void TestStartCounting()
    {
        StartCounting();
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Stop Counting".
    /// </summary>
    [ContextMenu("Test: Stop Counting")]
    private void TestStopCounting()
    {
        StopCounting();
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Show 1:23.456".
    /// </summary>
    [ContextMenu("Test: Show 1:23.456")]
    private void TestShowSampleTime()
    {
        counting = false;
        ShowTime(83.456f);
    }

    /// <summary>
    /// Play-mode test helper: right-click this component in the
    /// Inspector and choose "Test: Reset Display".
    /// </summary>
    [ContextMenu("Test: Reset Display")]
    private void TestResetDisplay()
    {
        ResetDisplay();
    }
}