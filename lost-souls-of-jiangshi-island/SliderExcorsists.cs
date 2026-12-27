using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ZoneInterfaceController : MonoBehaviour
{
    [Header("Zone Configuration")]
    [Tooltip("Must match 'A', 'B', or 'C' from your WaveManager test data!")]
    public string zoneId; 

    [Header("UI Components")]
    public Slider exorcistSlider;
    public TMP_Text sliderValueText; // Optional: shows the number next to the slider
    public Button sendButton;

    private void Start()
    {
        // 1. Listen for whenever the player moves the slider to update text dynamically
        if (exorcistSlider != null)
        {
            exorcistSlider.onValueChanged.AddListener(UpdateSliderText);
            UpdateSliderText(exorcistSlider.value); // Initial setup
        }

        // 2. Listen for the Send Button click
        if (sendButton != null)
        {
            sendButton.onClick.AddListener(SendExorcistsToZone);
        }
    }

    private void UpdateSliderText(float value)
    {
        if (sliderValueText != null)
        {
            sliderValueText.text = Mathf.RoundToInt(value).ToString();
        }
    }

    public void SendExorcistsToZone()
    {
        int allocated = Mathf.RoundToInt(exorcistSlider.value);
        Debug.Log($"UI: Sending {allocated} exorcists to Zone {zoneId}!");

        // 3. Package the data into the struct your team defined in SpineEvents
        ZoneOutcome outcome = new ZoneOutcome();
        outcome.exorcistsAllocated = allocated;
        outcome.wasVerified = true; 
        
        // Setup your win/loss win-condition logic here or let ZoneController handle it:
        // Example: if allocated >= 2, held = true, else false
        outcome.held = (allocated >= 2); 
        outcome.exorcistsLost = outcome.held ? 0 : allocated; 

        // 4. BROADCAST IT TO THE WHOLE GAME
        SpineEvents.RaiseZoneResolved(zoneId, outcome);

        // 5. Disable the button so they can't spam send to the same zone twice
        if (sendButton != null)
        {
            sendButton.interactable = false;
        }
    }
}
