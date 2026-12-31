using UnityEngine;
using TMPro;

/// <summary>
/// SPD-01: Displays the current vehicle speed in MPH.
/// Reads speed data from SpeedDataProvider.
/// </summary>
/// 
[RequireComponent(typeof(TMP_Text))]
public class SpeedometerUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpeedDataProvider speedDataProvider;

    private TMP_Text speedText;

    private void Awake()
    {
        speedText = GetComponent<TMP_Text>();
    }

    private void Update()
    {
        if (speedDataProvider != null)
        {
            speedText.text = speedDataProvider.SpeedText;
        }
        else
        {
            speedText.text = "0 MPH";
        }
    }
}