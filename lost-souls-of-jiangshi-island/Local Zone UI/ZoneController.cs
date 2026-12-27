using System.Collections.Generic;
using UnityEngine;

public class ZoneController : MonoBehaviour
{
    [Header("Exorcist Pool")]
    [Tooltip("How many Exorcists you have leeway above TRUE PRINT COUNT.")]
    [SerializeField] private int poolAdditionMax = 2;

    // How much money left in shared piggy bank
    private int exorcistsRemaining;

    // everything that we need to remember about ONE zone while active
    private class ZoneRuntimeState
    {
        public ZoneWaveData data;
        public int remainingJiangshi;      // live count, drops as exorcists cleanse
        public List<GameObject> spawnedJiangshi;
        public Transform zoneAnchor; //where brielle's camera points at
        public bool resolved;
    }

    // VERIFY STUFF (brielle's super cool camera stuff)
    public readonly struct ZoneSnapshot
    {
        public readonly string zoneId;
        public readonly int trueJiangshiCount;   
        public readonly bool resolved;
        public readonly IReadOnlyList<GameObject> spawnedJiangshi; 
        public readonly Transform zoneAnchor; 
        
        public ZoneSnapshot(string zoneId, int trueJiangshiCount, bool resolved, IReadOnlyList<GameObject> spawnedJiangshi, Transform zoneAnchor)
        {
            this.zoneId = zoneId;
            this.trueJiangshiCount = trueJiangshiCount;
            this.resolved = resolved;
            this.spawnedJiangshi = spawnedJiangshi;
            this.zoneAnchor = zoneAnchor;
        }
    }

    private readonly Dictionary<string, ZoneRuntimeState> activeZones = new Dictionary<string, ZoneRuntimeState>();

    private void OnEnable()
    {
        SpineEvents.OnWaveEnded += HandleWaveEnded; 
        SpineEvents.OnWaveReset += HandleWaveReset;
    }

    private void OnDisable()
    {
        SpineEvents.OnWaveEnded -= HandleWaveEnded;
        SpineEvents.OnWaveReset -= HandleWaveReset;
    }

    private void HandleWaveReset(WaveData wave) => BeginWave(wave);

    public void BeginWave(WaveData wave)
    {
         foreach (ZoneRuntimeState state in activeZones.Values)
         {
             DestroySpawnedInstances(state);
         }
         activeZones.Clear();
         int totalTrueJiangshiThisWave = 0;
         foreach (ZoneWaveData zone in wave.zones)
         {
             totalTrueJiangshiThisWave += zone.trueJiangshiCount;
         }
         exorcistsRemaining = totalTrueJiangshiThisWave + poolAdditionMax;
    }

    private void HandleWaveEnded(int waveIndex)
    {
        foreach (KeyValuePair<string, ZoneRuntimeState> kvp in activeZones)
        {
            if (!kvp.Value.resolved)
            {
                ResolveZone(kvp.Key, kvp.Value, exorcistsAllocated: 0, wasVerified: false);
            }
        }
    }

    public int GetExorcistsRemaining()
    {
        return exorcistsRemaining;
    }

    public IEnumerable<string> GetActiveZoneIds()
    {
        return activeZones.Keys;
    }

    public bool TryGetZoneSnapshot(string zoneId, out ZoneSnapshot snapshot)
    {
        if (!activeZones.TryGetValue(zoneId, out ZoneRuntimeState state))
        {
            snapshot = default;
            return false;
        }

        snapshot = new ZoneSnapshot(
            zoneId,
            state.data.trueJiangshiCount,
            state.resolved,
            state.spawnedJiangshi.AsReadOnly(),
            state.zoneAnchor);

        return true;
    }

    public void CommitAllocation(string zoneId, int exorcistsAllocated, bool wasVerified = false)
    {
        if (!activeZones.TryGetValue(zoneId, out ZoneRuntimeState state))
        {
            Debug.LogError($"ZoneController: CommitAllocation called for unknown zoneId {zoneId}");
            return;
        }

        if (state.resolved) return;

        exorcistsAllocated = Mathf.Clamp(exorcistsAllocated, 0, exorcistsRemaining);
        exorcistsRemaining -= exorcistsAllocated;

        ResolveZone(zoneId, state, exorcistsAllocated, wasVerified);
    }

    public void ActivateZone(ZoneWaveData zoneData, List<GameObject> spawnedJiangshi, Transform zoneAnchor)
    {
        if (activeZones.ContainsKey(zoneData.zoneId))
        {
            Debug.LogError($"ZoneController: ActivateZone called for zoneId {zoneData.zoneId}");    
            return;
        }

        activeZones[zoneData.zoneId] = new ZoneRuntimeState
        {
            data = zoneData,
            remainingJiangshi = zoneData.trueJiangshiCount,
            spawnedJiangshi = spawnedJiangshi,
            zoneAnchor = zoneAnchor,
            resolved = false,
        };

        SpineEvents.RaiseZoneActivated(zoneData.zoneId);
    }

    // ==========================================
    // NEW PIPELINE METHOD: HEALER EXORCISM ACTION
    // ==========================================
    /// <summary>
    /// Visually and statistically banishes Jiangshi directly out of the active runtime zone.
    /// </summary>
    public void CleanseRuntimeZoneEntities(string targetZoneId, int cleanseAmount)
    {
        if (!activeZones.TryGetValue(targetZoneId, out ZoneRuntimeState state)) return;
        if (state.resolved || state.data == null) return;

        // 1. VISUAL CLEANSE: Clean up physical GameObjects running on screen
        int objectsToRemove = 0;
        if (state.spawnedJiangshi != null)
        {
            objectsToRemove = Mathf.Min(cleanseAmount, state.spawnedJiangshi.Count);
            for (int i = 0; i < objectsToRemove; i++)
            {
                int targetIndex = state.spawnedJiangshi.Count - 1;
                GameObject zombieInstance = state.spawnedJiangshi[targetIndex];

                if (zombieInstance != null)
                {
                    Destroy(zombieInstance);
                }
                state.spawnedJiangshi.RemoveAt(targetIndex);
            }
        }

        // ONLY touch the live count here. state.data is the config truth and it's the literal
        // same object the logger writes rows from — poke it and every CSV row comes out lying :(
        state.remainingJiangshi = Mathf.Max(0, state.remainingJiangshi - cleanseAmount);

        Debug.Log($"<color=#FF3333>[EXORCISM LOG]</color> Purged <b>Zone {targetZoneId}</b>! " +
                  $"Exorcists Deployed: {cleanseAmount} | Models Destroyed: {objectsToRemove} | Remaining in Data: {state.remainingJiangshi}");

        SpineEvents.RaiseZoneCleanse();
    }

    private void ResolveZone(string zoneId, ZoneRuntimeState state, int exorcistsAllocated, bool wasVerified)
    {
        if (state.resolved) return;
        
        // Compare against the ORIGINAL count, not the cleansed one. CleanseRuntimeZoneEntities
        // already ran for this zone, so subtracting the allocation again would make every
        // exorcist count twice and you'd hold a 4-jiangshi zone with 2 guys.
        bool zoneSecure = exorcistsAllocated >= state.data.trueJiangshiCount;
        
        var outcome = new ZoneOutcome
        {
            held = zoneSecure,
            exorcistsAllocated = exorcistsAllocated,
            wasVerified = wasVerified,
            exorcistsLost = 0 
        };

        state.resolved = true;
        SpineEvents.RaiseZoneResolved(zoneId, outcome);
    }

    private void DestroySpawnedInstances(ZoneRuntimeState state)
    {
        if (state.spawnedJiangshi == null) return;
        foreach (var obj in state.spawnedJiangshi)
        {
            if (obj != null) Destroy(obj);
        }
        state.spawnedJiangshi.Clear();
    }
}
