using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// GSA-01: Tracks gear shifter click, hold, vertical drag and release.
// The Slider and GearSelectionSystem remain responsible for selecting gears.
[RequireComponent(typeof(Slider))]
public class GearShiftUIInputSystem : MonoBehaviour,
    IPointerDownHandler, IDragHandler, IPointerUpHandler, IEndDragHandler
{
    [Header("Input Settings")]
    [SerializeField, Min(0f)] private float movementDeadZone = 0.1f;

    [Header("Input Events")]
    [SerializeField] private UnityEvent<bool> onGearShiftModeChanged =
        new UnityEvent<bool>();

    // Direction values: +1 = upward, -1 = downward, 0 = no vertical motion.
    [SerializeField] private UnityEvent<int> onVerticalDirectionChanged =
        new UnityEvent<int>();

    private Slider gearSlider;
    private int activePointerId;
    private float previousPointerY;

    // Read these from other gameplay scripts if needed.
    public bool IsGearShiftActive { get; private set; }
    public int VerticalDirection { get; private set; }
    public float LastVerticalDelta { get; private set; }

    private void Awake()
    {
        gearSlider = GetComponent<Slider>();

       movementDeadZone = Mathf.Max(0f, movementDeadZone);
    }

    private void Update()
    {
        // Exit shift mode if the shifter becomes unavailable mid-drag.
        if (IsGearShiftActive && !CanInteract())
            EndGearShift();
    }

    // Activates gearshift mode when the player presses the shifter.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || !CanInteract() || IsGearShiftActive ||
            eventData.button != PointerEventData.InputButton.Left)
            return;

        activePointerId = eventData.pointerId;
        previousPointerY = eventData.position.y;
        LastVerticalDelta = 0f;
        VerticalDirection = 0;

       IsGearShiftActive = true;
        onGearShiftModeChanged.Invoke(true);
    }

    // Detects up/down screen-space movement while the same pointer is held.
    public void OnDrag(PointerEventData eventData)
    {
        if (!IsActivePointer(eventData))
            return;

        if (!CanInteract())
        {
            EndGearShift();
            return;
        }

        LastVerticalDelta = eventData.position.y - previousPointerY;
        previousPointerY = eventData.position.y;

        int direction = 0;

       if (LastVerticalDelta > movementDeadZone)
            direction = 1;
        else if (LastVerticalDelta < -movementDeadZone)
            direction = -1;

        SetVerticalDirection(direction);

        // Do not call ShiftUp or ShiftDown here.
        // Unity's Slider already updates GearSelectionSystem.
    }

    // A normal button release exits gearshift mode.
    public void OnPointerUp(PointerEventData eventData)
    {
        if (IsActivePointer(eventData))
            EndGearShift();
    }

    // Also handles the completion of a drag outside the shifter.
    public void OnEndDrag(PointerEventData eventData)
    {
        if (IsActivePointer(eventData))
            EndGearShift();
    }

          private bool IsActivePointer(PointerEventData eventData)
    {
        return IsGearShiftActive &&
            eventData.pointerId == activePointerId &&
            eventData.button == PointerEventData.InputButton.Left;
    }

    private bool CanInteract()
    {
        return gearSlider != null && gearSlider.isActiveAndEnabled &&
            gearSlider.IsInteractable();
    }

    private void SetVerticalDirection(int direction)
    {
        if (VerticalDirection == direction)
            return;

        VerticalDirection = direction;
        onVerticalDirectionChanged.Invoke(direction);
    }

    private void EndGearShift()
    {
        if (!IsGearShiftActive)
            return;

        IsGearShiftActive = false;
        LastVerticalDelta = 0f;
        previousPointerY = 0f;

        SetVerticalDirection(0);
        onGearShiftModeChanged.Invoke(false);
        }

    // Avoid stuck interaction when disabling UI, changing scenes or alt-tabbing.
    private void OnDisable()
    {
        EndGearShift();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            EndGearShift();
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
            EndGearShift();
    }
}


    //     movementDeadZone = Mathf.Max(0f, movementDeadZone);
    // }

    // private void Update()
