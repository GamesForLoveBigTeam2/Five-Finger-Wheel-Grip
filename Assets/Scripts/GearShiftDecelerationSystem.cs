using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

// GSD-01: Downshift Input & Gear Selection
public class GearShiftDecelerationSystem : MonoBehaviour,
    IPointerDownHandler, IDragHandler,
    IPointerUpHandler, IEndDragHandler
{
    [Header("Gear Settings")]
    [SerializeField, Min(1)] private int maxGear = 5;
    [SerializeField, Min(1)] private int currentGear = 1;

    [Header("Input Settings")]
    [SerializeField, Min(1f)] private float downshiftThreshold = 50f;

    [Header("Gear Change Event")]
    [SerializeField] private UnityEvent<int> onGearChanged = new UnityEvent<int>();

    private bool isHoldingShifter;
    private bool shiftConsumed;
    private int activePointerId;
    private float startingMouseY;

    // Allows other systems to access the current gear.
    public int CurrentGear => currentGear;

    public int MaxGear => maxGear;
    public UnityEvent<int> OnGearChanged => onGearChanged;

    private void Awake()
    {
        // Ensure all initial settings are valid.
        maxGear = Mathf.Max(1, maxGear);
        currentGear = Mathf.Clamp(currentGear, 1, maxGear);
        downshiftThreshold = Mathf.Max(1f, downshiftThreshold);
    }

    // Detects when the player clicks the gear shifter.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || isHoldingShifter ||
            eventData.button != PointerEventData.InputButton.Left)
            return;

        isHoldingShifter = true;
        shiftConsumed = false;

        activePointerId = eventData.pointerId;
        startingMouseY = eventData.position.y;
    }

    // Detects downward mouse movement.
    public void OnDrag(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || !isHoldingShifter ||
            shiftConsumed || 
            eventData.pointerId != activePointerId)
            return;

        float downwardDistance =
            startingMouseY - eventData.position.y;

        // Check if the player has dragged far enough.
        if (downwardDistance >= downshiftThreshold)
        {
            // Prevent multiple shifts during one drag.
            shiftConsumed = true;

            TryDownshift();
        }
    }

    // Reduces the current gear by one.
    public bool TryDownshift()
    {
        // Prevent shifting below first gear.
        if (currentGear <= 1)
            return false;

        return TrySetGear(currentGear - 1);
    }

    // Updates the selected gear.
    // Can also be accessed by future upshift systems.
    public bool TrySetGear(int gear)
    {
        // Prevent invalid or unchanged gear selections.
        if (gear < 1 || gear > maxGear || gear == currentGear)
            return false;

        currentGear = gear;

        Debug.Log("Current gear: " + currentGear, this);

        // Notify connected systems of the gear change.
        onGearChanged.Invoke(currentGear);

        return true;
    }

    // Detects when the player releases the gear shifter.
    public void OnPointerUp(PointerEventData eventData)
    {
        ReleasePointer(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        ReleasePointer(eventData);
    }

    private void ReleasePointer(PointerEventData eventData)
    {
        if (isHoldingShifter &&
            eventData.pointerId == activePointerId)
        {
            ResetGesture();
        }
    }

    private void OnDisable()
    {
        ResetGesture();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            ResetGesture();
        }
    }

    // Resets the input for the next downshift.
    private void ResetGesture()
    {
        isHoldingShifter = false;
        shiftConsumed = false;
    }
}
