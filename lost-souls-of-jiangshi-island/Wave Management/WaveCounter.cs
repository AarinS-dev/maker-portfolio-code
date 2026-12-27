using UnityEngine;
using TMPro; // Change to UnityEngine.UI if you use standard Text
using System.Reflection;

public class WaveCounter : MonoBehaviour
{
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private TextMeshProUGUI waveText; 

    private FieldInfo waveIndexField;

    private void Start()
    {
        if (waveManager != null)
        {
            // Safely finds the private currentWaveIndex inside WaveManager
            waveIndexField = typeof(WaveManager).GetField("currentWaveIndex", BindingFlags.NonPublic | BindingFlags.Instance);
        }
    }

    private void Update()
    {
        if (waveManager != null && waveText != null && waveIndexField != null)
        {
            // Grabs the value directly from WaveManager
            int rawWaveIndex = (int)waveIndexField.GetValue(waveManager);
            
            // Forces the UI to show Wave 1 if index is -1, otherwise adds 1
            int displayWave = rawWaveIndex < 0 ? 1 : rawWaveIndex + 1;
            
            waveText.text = "Wave: " + displayWave;
        }
    }
}
