using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class WaveResultUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject reportPanel;
    [SerializeField] private TMP_Text waveTitleText;
    [SerializeField] private TMP_Text allStatsText; 
    [SerializeField] private Button continueButton;

    [Header("Manager Reference")]
    [SerializeField] private WaveManager waveManager;

    [Header("Branch Routing")]
    [Tooltip("Leave empty to auto-find. Required when reportPanel is one of MapManager's " +
             "allMaps branch roots, so showing the report goes through the same navigation " +
             "everything else uses instead of fighting it with SetActive.")]
    [SerializeField] private MapManager mapManager;
    [Tooltip("Branch to return to after the player clicks Continue (usually Map Selection).")]
    [SerializeField] private GameObject returnBranch;

    private void OnEnable()
    {
        SpineEvents.OnWaveEnded += HandleWaveEnded;
        SpineEvents.OnWaveStarted += HandleWaveStarted;
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueClicked);
        }
    }

    private void OnDisable()
    {
        SpineEvents.OnWaveEnded -= HandleWaveEnded;
        SpineEvents.OnWaveStarted -= HandleWaveStarted;
        if (continueButton != null)
        {
            continueButton.onClick.RemoveListener(OnContinueClicked);
        }
    }

    private void Start()
    {
        if (mapManager == null)
        {
            mapManager = FindAnyObjectByType<MapManager>();
        }

        // Only hide directly if the panel is a standalone object. When it doubles as a
        // MapManager branch root, MapManager already owns which branch is visible and
        // calling SetActive here would desync its currentMap.
        if (reportPanel != null && !IsBranch(reportPanel))
        {
            reportPanel.SetActive(false);
        }
    }

    /// <summary>True when reportPanel is one of MapManager's navigable branch roots.</summary>
    private bool IsBranch(GameObject go)
    {
        if (mapManager == null || mapManager.allMaps == null || go == null) return false;
        for (int i = 0; i < mapManager.allMaps.Length; i++)
        {
            if (mapManager.allMaps[i] == go) return true;
        }
        return false;
    }

    private void HandleWaveStarted(WaveData wave)
    {
        if (reportPanel == null) return;

        if (IsBranch(reportPanel))
        {
            // Route the dismissal through MapManager, otherwise the report branch is
            // switched off behind MapManager's back and its currentMap goes stale.
            if (returnBranch != null)
            {
                mapManager.GoToBranch(returnBranch);
            }
        }
        else
        {
            reportPanel.SetActive(false);
        }
    }

    private void HandleWaveEnded(int waveIndex)
    {
        int totalHumans = 0;
        int totalTrueJiangshi = 0;
        int totalReported = 0;

        string reportBody = "";

        // FIXED: Pull the live data summary directly out of the WaveManager arrays
        // This is safe from scene object cleanup deletions and force-wipes
        WaveData currentWave = waveManager != null ? waveManager.GetCurrentWaveData() : null; 
        
        if (currentWave != null && currentWave.zones != null)
        {
            for (int i = 0; i < currentWave.zones.Count; i++)
            {
                var zone = currentWave.zones[i];
                
                totalHumans += zone.humansInZone;
                totalTrueJiangshi += zone.trueJiangshiCount;
                totalReported += zone.reportedCount;

                string cleanDisplayId = zone.zoneId.Trim().ToUpper();
                reportBody += $"<b>Zone {cleanDisplayId}:</b>\n";
                reportBody += $"  • Humans: {zone.humansInZone}\n";
                reportBody += $"  • True Jiangshi: {zone.trueJiangshiCount}\n";
                reportBody += $"  • Reported Scanner: {zone.reportedCount}\n\n";
            }
        }
        else
        {
            reportBody = "<color=#FF3333>Error: Data matrix unreadable or WaveManager unassigned.</color>\n\n";
        }

        if (waveTitleText != null) waveTitleText.text = $"Wave {waveIndex + 1} Report Summary";
        
        if (allStatsText != null)
        {
            allStatsText.text = reportBody + 
                               "---------------------------------------\n" +
                               "<b>TOTAL DATA VALUES:</b>\n" +
                               $"  • Total Humans: {totalHumans}\n" +
                               $"  • Total True Jiangshi: <color=#FF5555>{totalTrueJiangshi}</color>\n" +
                               $"  • Total Reported Scan: <color=#33FFFF>{totalReported}</color>";
        }

        if (reportPanel == null) return;

        if (IsBranch(reportPanel))
        {
            // Navigate to the report. Without this the panel was force-activated alongside
            // whatever branch the player was already on; the next navigation click then
            // deactivated it, taking the Continue button with it — and since Continue is the
            // only caller of ContinueToNextWave, the run stalled in TruthReport forever and
            // the timer never restarted.
            mapManager.GoToBranch(reportPanel);
        }
        else
        {
            reportPanel.SetActive(true);
        }
    }

    private void OnContinueClicked()
    {
        // ContinueToNextWave raises OnWaveStarted, and HandleWaveStarted does the dismissal
        // (returning to returnBranch). Hiding here as well would double up the transition.
        if (reportPanel != null && !IsBranch(reportPanel))
        {
            reportPanel.SetActive(false);
        }
        if (waveManager != null)
        {
            waveManager.ContinueToNextWave();
        }
    }
}
