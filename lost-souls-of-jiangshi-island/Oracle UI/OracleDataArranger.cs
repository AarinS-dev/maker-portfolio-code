using UnityEngine;
using TMPro;

public class OracleWaveController : MonoBehaviour
{
    [Header("UI Text Field")]
    [SerializeField] private TextMeshProUGUI combinedDisplayText;

    [Header("Manager Reference")]
    [SerializeField] private WaveManager waveManager;

    private void OnEnable()
    {
        // Listen to WaveStarted so the prediction updates as soon as the round begins
        SpineEvents.OnWaveStarted += HandleWaveStarted;
    }

    private void OnDisable()
    {
        SpineEvents.OnWaveStarted -= HandleWaveStarted;
    }

    private void Start()
    {
        // Auto-hook the WaveManager if you forgot to assign it in the inspector
        if (waveManager == null)
        {
            waveManager = FindFirstObjectByType<WaveManager>();
        }
    }

    private void HandleWaveStarted(WaveData wave)
    {
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (waveManager == null || combinedDisplayText == null) return;

        // Pull the live active WaveData the exact same way WaveResultUI does
        WaveData currentWave = waveManager.GetCurrentWaveData(); 
        if (currentWave == null || currentWave.zones == null) return;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("=== ORACLE REPORTED JIANGSHI ===");

        int totalReported = 0;

        // Loop through the live zones just like your working results panel
        foreach (var zone in currentWave.zones)
        {
            totalReported += zone.reportedCount;

            // Pulls the explicit zoneId string ("A", "B", etc.) directly from your active data
            sb.AppendLine($"Zone {zone.zoneId}: {zone.reportedCount}");
        }

        sb.AppendLine("----------------------------");
        sb.AppendLine($"Total Reports: {totalReported}");

        // Output all data cleanly to your single text box
        combinedDisplayText.text = sb.ToString();
    }
}
