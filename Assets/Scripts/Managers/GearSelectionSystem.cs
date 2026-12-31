using UnityEngine;
using UnityEngine.UI;

// GSA-02: Selects a gear based on shifter position.
// GearShiftDecelerationSystem remains the shared gear state.
public class GearSelectionSystem : MonoBehaviour
{
    [Header("System Reference")]
    [SerializeField] private GearShiftDecelerationSystem gearSystem;

    [Header("Optional UI Shifter")]
    [SerializeField] private Slider gearSlider;

    public int CurrentGear => gearSystem != null
        ? gearSystem.CurrentGear : 1;

    private void OnEnable()
    {
        if (gearSystem == null)
        {
            Debug.LogError("Assign the GearShiftDecelerationSystem.", this);
            return;
        }

        gearSystem.OnGearChanged.AddListener(SyncSlider);

        if (gearSlider != null)
        {
            ConfigureSlider();
            gearSlider.onValueChanged.AddListener(OnSliderChanged);
        }
    }

    private void Start()
    {
        // Sync after the shared gear system has completed Awake.
        SyncSlider(CurrentGear);
    }

    private void OnDisable()
      {
        if (gearSystem != null)
            gearSystem.OnGearChanged.RemoveListener(SyncSlider);

        if (gearSlider != null)
            gearSlider.onValueChanged.RemoveListener(OnSliderChanged);
    }

    private void ConfigureSlider()
    {
        gearSlider.minValue = 1;
        gearSlider.maxValue = gearSystem.MaxGear;
        gearSlider.wholeNumbers = true;

        SyncSlider(CurrentGear);
       }

    // Unity's slider maps the drag position to a gear number.
    private void OnSliderChanged(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            SyncSlider(CurrentGear);
            return;
        }

        TrySelectGear(Mathf.RoundToInt(value));
    }

    // Rejects invalid gears instead of allowing an out-of-range shift.
    // Returns true only when the shared gear actually changes.
    public bool TrySelectGear(int gear)
    {
        if (gearSystem == null)
            return false;

        if (gear < 1 || gear > gearSystem.MaxGear)
        {
            SyncSlider(CurrentGear);
            return false;
        }

        bool changed = gearSystem.TrySetGear(gear);

        // Restore the displayed gear if the shift was not applied.
        SyncSlider(CurrentGear);
        return changed;
    }

    // For a custom shifter: 0 = first gear, 1 = highest gear.
    // Values outside the track are rejected.
    public bool TrySelectGearFromPosition(float normalizedPosition)
    {
        if (gearSystem == null ||
            float.IsNaN(normalizedPosition) ||
            float.IsInfinity(normalizedPosition) ||
            normalizedPosition < 0f || normalizedPosition > 1f)
            return false;

        int selectedGear = Mathf.RoundToInt(
            Mathf.Lerp(1f, gearSystem.MaxGear, normalizedPosition));

        return TrySelectGear(selectedGear);
    }

    // Optional sequential gear controls.
    public void ShiftUp()
    {
        TrySelectGear(CurrentGear + 1);
       }

    public void ShiftDown()
    {
        TrySelectGear(CurrentGear - 1);
    }

    private void SyncSlider(int gear)
    {
        // Avoid invoking the slider callback again during synchronization.
        if (gearSlider != null)
            gearSlider.SetValueWithoutNotify(gear);
    }
}
