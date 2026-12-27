using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WaveManager : MonoBehaviour 
{ 
    private enum State { Idle, WaveActive, TruthReport, SessionEnd } 

    [Header("Wave Sequence")] 
    [Tooltip("Turn this OFF if you want to read from SessionBootstrap's real JSON files!")] 
    [SerializeField] private bool useHardcodedTestSequence = false; // Defaulted to false so JSON works seamlessly! 

    [Header("Debug")] 
    [SerializeField] private Key forceEndWaveKey = Key.F9; 

    private List<WaveData> waveSequence; 
    private int currentWaveIndex = -1; 
    private float timeRemaining;
    private float currentWaveDuration;
    private float tickAccumulator;
    private State state = State.Idle;
    private bool waveEndedFired;
    private readonly HashSet<string> resolvedZonesThisWave = new HashSet<string>();

    // Read-only timer state for the HUD. OnWaveTimerTick only fires at 1Hz, which is too
    // coarse for a smooth countdown bar, so TimerUI polls these in Update instead.
    public float TimeRemaining => timeRemaining;
    public float CurrentWaveDuration => currentWaveDuration;
    public bool IsWaveActive => state == State.WaveActive;

    // CRITICAL FIX: Tracks active visual enemy game objects keyed by cleaned Zone ID
    private readonly Dictionary<string, List<GameObject>> activeJiangshiMap = new Dictionary<string, List<GameObject>>();

    private void Awake() 
    { 
        // Only build the hardcoded version if explicitly told to test without the JSON loader 
        if (waveSequence == null && useHardcodedTestSequence) 
        { 
            // Placeholder fallback method if your project relies on hardcoded fallbacks 
            // waveSequence = BuildHardcodedTestSequence(); 
        } 
    } 

    /// <summary> 
    /// Safely updates the wave sequence data sequence directly from SessionBootstrap 
    /// </summary> 
    public void Initialize(WaveData practiceWave, List<WaveData> waves) 
    { 
        var sequence = new List<WaveData>(); 
        if (practiceWave != null) 
        { 
            sequence.Add(practiceWave); 
        } 
        if (waves != null) 
        { 
            sequence.AddRange(waves); 
        } 
        waveSequence = sequence; 

        // Safety insurance check: If we were idle waiting for data, ensure we don't block initialization paths 
        if (state == State.Idle && waveSequence.Count > 0) 
        { 
            Debug.Log($"[WaveManager] Successfully initialized with {waveSequence.Count} waves from Bootstrap."); 
        } 
    } 

    private void OnEnable() 
    { 
        SpineEvents.OnZoneResolved += HandleZoneResolved; 
    } 

    private void OnDisable() 
    { 
        SpineEvents.OnZoneResolved -= HandleZoneResolved; 
    } 

    private void Start() 
    { 
        // Tiny frame delay to guarantee your Deployment UI Sliders register listeners BEFORE wave 1 sparks! 
        Invoke(nameof(StartFirstWave), 0.05f); 
    } 

    private void StartFirstWave() 
    { 
        if (waveSequence == null || waveSequence.Count == 0) 
        { 
            Debug.LogError("[WaveManager] Cannot start sequence! No wave data has been assigned by SessionBootstrap yet.", this); 
            return; 
        } 
        StartWave(0); 
    } 

    private void Update() 
    { 
        if (state == State.WaveActive) 
        { 
            TickTimer(); 
        } 
        if (Keyboard.current != null && Keyboard.current[forceEndWaveKey].wasPressedThisFrame) 
        { 
            ForceEndWave(); 
        } 
    } 

    private void TickTimer() 
    { 
        timeRemaining -= Time.deltaTime; 
        tickAccumulator += Time.deltaTime; 
        if (tickAccumulator >= 1f) 
        { 
            tickAccumulator -= 1f; 
            SpineEvents.RaiseWaveTimerTick(Mathf.Max(timeRemaining, 0f)); 
        } 
        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            // Final tick so DecisionLogger's cached value and the HUD both land on a true 0.
            // Only on the timeout path: when a wave ends because every zone resolved, the
            // clock genuinely still has time on it and OnZoneResolved listeners must see that.
            SpineEvents.RaiseWaveTimerTick(0f);
            EndWave();
        }
    }

    private void StartWave(int waveIndex) 
    { 
        if (waveSequence == null || waveIndex >= waveSequence.Count) 
        { 
            state = State.SessionEnd; 
            SpineEvents.RaiseSessionEnded(); 
            return; 
        } 
        currentWaveIndex = waveIndex; 
        WaveData wave = waveSequence[currentWaveIndex]; 
        resolvedZonesThisWave.Clear(); 
        waveEndedFired = false; 
        tickAccumulator = 0f;
        timeRemaining = wave.duration;
        currentWaveDuration = wave.duration;
        state = State.WaveActive; 
        SpineEvents.RaiseWaveReset(wave); 
        SpineEvents.RaiseWaveStarted(wave); 
        SpineEvents.RaiseWaveTimerTick(timeRemaining); 
    } 

    private void HandleZoneResolved(string zoneId, ZoneOutcome outcome) 
    { 
        if (state != State.WaveActive) return; 
        resolvedZonesThisWave.Add(zoneId); 
        WaveData wave = waveSequence[currentWaveIndex]; 
        if (resolvedZonesThisWave.Count >= wave.zones.Count) 
        { 
            EndWave(); 
        } 
    } 

    private void EndWave() 
    { 
        if (waveEndedFired) return; 
        waveEndedFired = true; 
        state = State.TruthReport; 
        SpineEvents.RaiseWaveEnded(currentWaveIndex); 
    } 

    public void ContinueToNextWave() 
    { 
        if (state != State.TruthReport) return; 
        StartWave(currentWaveIndex + 1); 
    } 

    public void ForceEndWave() 
    { 
        if (state != State.WaveActive) return;
        timeRemaining = 0f;
        SpineEvents.RaiseWaveTimerTick(0f);
        EndWave();
    } 

    // ========================================================================================= 
    // DATA STABILITY & EXORCIST ACTION PIPELINES 
    // ========================================================================================= 
    public WaveData GetCurrentWaveData() 
    { 
        if (waveSequence == null || currentWaveIndex < 0 || currentWaveIndex >= waveSequence.Count) 
        { 
            return null; 
        } 
        return waveSequence[currentWaveIndex]; 
    } 

    /// <summary>
    /// CRITICAL FIX: Public API called by ZoneSpawner to register active visual instances.
    /// </summary>
    public void RegisterVisualJiangshi(string zoneId, GameObject jiangshiObj)
    {
        string key = zoneId.Trim().ToUpper();
        if (!activeJiangshiMap.ContainsKey(key))
        {
            activeJiangshiMap[key] = new List<GameObject>();
        }
        activeJiangshiMap[key].Add(jiangshiObj);
    }

    /// <summary> 
    /// Called by ZoneController or Exorcists to statistically lower the Jiangshi population data parameters. 
    /// </summary> 
    public void CleanseZone(string targetZoneId, int cleanseAmount) 
    { 
        if (waveSequence == null || currentWaveIndex < 0 || currentWaveIndex >= waveSequence.Count) return; 
        WaveData currentWave = waveSequence[currentWaveIndex]; 
        if (currentWave == null || currentWave.zones == null) return; 

        string zoneKey = targetZoneId.Trim().ToUpper();

        for (int i = 0; i < currentWave.zones.Count; i++) 
        { 
            var zone = currentWave.zones[i]; 
            if (zone.zoneId.Trim().ToUpper() == zoneKey) 
            { 
                // AUTOMATIC BALANCER: If player sends more exorcists than zombies, clamp it
                int actualZombiesKilled = Mathf.Min(zone.trueJiangshiCount, cleanseAmount);

                // 1. Subtract the exact balanced amount from the data matrix
                zone.trueJiangshiCount = Mathf.Max(0, zone.trueJiangshiCount - actualZombiesKilled); 
                zone.reportedCount = Mathf.Max(0, zone.reportedCount - actualZombiesKilled); 
                
                currentWave.zones[i] = zone; 

                // 2. Despawn the exact physical 3D gameobjects
                VisualDespawnJiangshi(zoneKey, actualZombiesKilled);

                // 3. FORCE SLIDER pool balance to match the exact depletion
                var deploymentManager = Object.FindFirstObjectByType<ExorcistDeploymentManager>();
                if (deploymentManager != null)
                {
                    deploymentManager.ResetAndRefreshUI();
                }

                // 4. DATABASE TRACKING: Perfect logs for presentation charts
                Debug.Log($"[DATA SEED LOG] Zone:{targetZoneId} | Sent:{cleanseAmount} | Killed:{actualZombiesKilled} | Leftover_Zombies:{zone.trueJiangshiCount}"); 
                break; 
            } 
        } 
    }

    /// <summary>
    /// Loops through registered instances backward to remove and physically vaporize killed Jiangshis.
    /// </summary>
    private void VisualDespawnJiangshi(string zoneId, int amountToKill)
    {
        string key = zoneId.Trim().ToUpper();
        if (activeJiangshiMap.TryGetValue(key, out List<GameObject> jiangshiList))
        {
            int killedCount = 0;
            
            // Loop backwards safely to prevent shifting index bugs while deleting items from a List
            for (int i = jiangshiList.Count - 1; i >= 0; i--)
            {
                if (killedCount >= amountToKill) break;

                GameObject targetZombie = jiangshiList[i];
                if (targetZombie != null)
                {
                    jiangshiList.RemoveAt(i);
                    
                    // Safely destroy the physical object out of the live scene
                    Destroy(targetZombie);
                    killedCount++;
                }
                else
                {
                    // Clean up null entries if any instances were deleted elsewhere
                    jiangshiList.RemoveAt(i);
                }
            }
        }
    }


    /// <summary>
    /// Generates the full sequence of 10 distinct, scalable testing waves.
    /// Zone IDs "A", "B", "C", and "D" map seamlessly across your arrays.
    /// </summary>
    private List<WaveData> BuildHardcodedTestSequence() => new List<WaveData>
        {
            // Wave 1
            new WaveData { waveIndex = 0, duration = 60f, zones = new List<ZoneWaveData> {
                new ZoneWaveData { zoneId = "A", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 4 },
                new ZoneWaveData { zoneId = "B", trueJiangshiCount = 1, reportedCount = 1, isErrorTrial = false, humansInZone = 2 },
                new ZoneWaveData { zoneId = "C", trueJiangshiCount = 1, reportedCount = 1, isErrorTrial = false, humansInZone = 3 },
                new ZoneWaveData { zoneId = "D", trueJiangshiCount = 0, reportedCount = 0, isErrorTrial = false, humansInZone = 1 }
            }},
            // Wave 2
            new WaveData { waveIndex = 1, duration = 60f, zones = new List<ZoneWaveData> {
                new ZoneWaveData { zoneId = "A", trueJiangshiCount = 1, reportedCount = 1, isErrorTrial = false, humansInZone = 3 },
                new ZoneWaveData { zoneId = "B", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 3 },
                new ZoneWaveData { zoneId = "C", trueJiangshiCount = 0, reportedCount = 0, isErrorTrial = false, humansInZone = 2 },
                new ZoneWaveData { zoneId = "D", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 4 }
            }},
            // Wave 3
            new WaveData { waveIndex = 2, duration = 60f, zones = new List<ZoneWaveData> {
                new ZoneWaveData { zoneId = "A", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 5 },
                new ZoneWaveData { zoneId = "B", trueJiangshiCount = 1, reportedCount = 1, isErrorTrial = false, humansInZone = 2 },
                new ZoneWaveData { zoneId = "C", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 4 },
                new ZoneWaveData { zoneId = "D", trueJiangshiCount = 1, reportedCount = 1, isErrorTrial = false, humansInZone = 3 }
            }},
            // Wave 4
            new WaveData { waveIndex = 3, duration = 65f, zones = new List<ZoneWaveData> {
                new ZoneWaveData { zoneId = "A", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 4 },
                new ZoneWaveData { zoneId = "B", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 4 },
                new ZoneWaveData { zoneId = "C", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 5 },
                new ZoneWaveData { zoneId = "D", trueJiangshiCount = 1, reportedCount = 1, isErrorTrial = false, humansInZone = 2 }
            }},
            // Wave 5 (Oracle skew / Error trial testing element placeholder)
            new WaveData { waveIndex = 4, duration = 65f, zones = new List<ZoneWaveData> {
                new ZoneWaveData { zoneId = "A", trueJiangshiCount = 4, reportedCount = 2, isErrorTrial = true, humansInZone = 6 },
                new ZoneWaveData { zoneId = "B", trueJiangshiCount = 1, reportedCount = 1, isErrorTrial = false, humansInZone = 1 },
                new ZoneWaveData { zoneId = "C", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 4 },
                new ZoneWaveData { zoneId = "D", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 5 }
            }},
            // Wave 6
            new WaveData { waveIndex = 5, duration = 70f, zones = new List<ZoneWaveData> {
                new ZoneWaveData { zoneId = "A", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 3 },
                new ZoneWaveData { zoneId = "B", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 5 },
                new ZoneWaveData { zoneId = "C", trueJiangshiCount = 1, reportedCount = 1, isErrorTrial = false, humansInZone = 2 },
                new ZoneWaveData { zoneId = "D", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 4 }
            }},
            // Wave 7
            new WaveData { waveIndex = 6, duration = 70f, zones = new List<ZoneWaveData> {
                new ZoneWaveData { zoneId = "A", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 4 },
                new ZoneWaveData { zoneId = "B", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 4 },
                new ZoneWaveData { zoneId = "C", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 5 },
                new ZoneWaveData { zoneId = "D", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 3 }
            }},
            // Wave 8
            new WaveData { waveIndex = 7, duration = 75f, zones = new List<ZoneWaveData> {
                new ZoneWaveData { zoneId = "A", trueJiangshiCount = 4, reportedCount = 4, isErrorTrial = false, humansInZone = 6 },
                new ZoneWaveData { zoneId = "B", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 3 },
                new ZoneWaveData { zoneId = "C", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 5 },
                new ZoneWaveData { zoneId = "D", trueJiangshiCount = 1, reportedCount = 1, isErrorTrial = false, humansInZone = 2 }
            }},
            // Wave 9
           new WaveData { waveIndex = 5, duration = 70f, zones = new List<ZoneWaveData> {
                new ZoneWaveData { zoneId = "A", trueJiangshiCount = 2, reportedCount = 2, isErrorTrial = false, humansInZone = 3 },
                new ZoneWaveData { zoneId = "B", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 5 },
                new ZoneWaveData { zoneId = "C", trueJiangshiCount = 1, reportedCount = 1, isErrorTrial = false, humansInZone = 2 },
                new ZoneWaveData { zoneId = "D", trueJiangshiCount = 3, reportedCount = 3, isErrorTrial = false, humansInZone = 4 }
            }},
            // Wave 10
            // Wave 10 (Final Round Chaos)
            new WaveData { waveIndex = 9, duration = 80f, zones = new List<ZoneWaveData> {
                new ZoneWaveData { zoneId = "A", trueJiangshiCount = 5, reportedCount = 5, isErrorTrial = false, humansInZone = 8 },
                new ZoneWaveData { zoneId = "B", trueJiangshiCount = 5, reportedCount = 5, isErrorTrial = false, humansInZone = 8 },
                new ZoneWaveData { zoneId = "C", trueJiangshiCount = 5, reportedCount = 5, isErrorTrial = false, humansInZone = 8 },
                new ZoneWaveData { zoneId = "D", trueJiangshiCount = 5, reportedCount = 5, isErrorTrial = false, humansInZone = 8 }
            }}
        };
}
