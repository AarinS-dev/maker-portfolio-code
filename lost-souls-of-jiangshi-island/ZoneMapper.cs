using UnityEngine;
using System.Collections.Generic;

// FIXED: Class name changed to ZoneMapper to match your file name and prevent duplicates
public class ZoneMapper : MonoBehaviour 
{
    [Header("Exorcist Resource Pool")] 
    [Tooltip("The total number of remaining exorcists the player has available to deploy.")] 
    public int exorcistsRemaining = 10; 

    // Core wave management methods expected by your ZoneSpawner script
    public void BeginWave(WaveData wave) 
    {
        Debug.Log($"ZoneMapper: Preparing zones for Wave index {wave.waveIndex}."); 
    }

    public void ActivateZone(ZoneWaveData zoneData, List<GameObject> spawnedJiangshi) 
    {
        Debug.Log($"ZoneMapper: Zone {zoneData.zoneId} activated with {spawnedJiangshi.Count} zombies."); 
    }

    public void CommitAllocation(string zoneId, int amount, bool isVerified) 
    {
        if (!isVerified) return;

        // Prevent deducting more exorcists than you actually have left
        int amountToDeduct = Mathf.Min(amount, exorcistsRemaining);

        Debug.Log($"ZoneMapper: Received allocation of {amountToDeduct} exorcists for Zone {zoneId}."); 

        exorcistsRemaining -= amountToDeduct; 
        if (exorcistsRemaining < 0) exorcistsRemaining = 0; 
    }
}
