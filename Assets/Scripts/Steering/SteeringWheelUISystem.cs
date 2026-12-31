using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// STS-01: Displays the steering wheel as a UI Image and starts
/// steering only when the player presses that wheel.
/// </summary>
[RequireComponent(typeof(Image))]
public class SteeringWheelUISystem : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler
{
    [Header("System Reference")]
    [SerializeField] private SteeringInputSystem inputSystem;

    [Header("Interaction Feedback")]
    [SerializeField] private bool useActiveTint = true;
    [SerializeField] private Color activeTint =
        new Color(0.75f, 0.9f, 1f, 1f);

    [Header("Runtime State")]
    [SerializeField] private bool isInteracting;

    private Image wheelImage;
    private Color normalColor;
    private int activePointerId;

    public bool IsInteracting => isInteracting;

    private void Awake()
    {
        wheelImage = GetComponent<Image>();
        normalColor = wheelImage.color;

        // Preserve the wheel sprite's proportions.
        wheelImage.preserveAspect = true;

        // Allow the steering wheel to receive pointer events.
        wheelImage.raycastTarget = true;

        isInteracting = false;

        if (wheelImage.sprite == null)
            Debug.LogWarning("Assign a steering wheel sprite.", this);

        if (inputSystem == null)
            Debug.LogError("Assign the SteeringInputSystem.", this);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || isInteracting || inputSystem == null ||
            eventData.button != PointerEventData.InputButton.Left)
            return;

        // Only a successful wheel press activates STS-02.
        if (!inputSystem.TryBeginSteering()) // TODO: Implement this method in SteeringInputSystem.cs
            return;

        activePointerId = eventData.pointerId;
        isInteracting = true;

        if (useActiveTint)
            wheelImage.color = normalColor * activeTint;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // Only the pointer that grabbed the wheel can release it.
        if (isInteracting && eventData.pointerId == activePointerId &&
            eventData.button == PointerEventData.InputButton.Left)
        {
            StopInteraction();
        }
    }

    private void Update()
    {
        // Recover if steering is cancelled or the mouse is lost.
        if (isInteracting &&
            (inputSystem == null || !inputSystem.IsSteering))
        {
            StopInteraction();
        }
    }

    private void StopInteraction()
    {
        if (isInteracting && inputSystem != null)
            inputSystem.EndSteering(); // TODO: Implement this method in SteeringInputSystem.cs

        isInteracting = false;

        if (wheelImage != null)
            wheelImage.color = normalColor;
    }

    private void OnDisable()
    {
        StopInteraction();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            StopInteraction();
    }
}
