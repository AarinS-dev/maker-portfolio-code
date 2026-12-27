using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks which zones the player actually opened a camera on during the current wave.
///
/// This backs the `verified` column in the decision CSV, which is the study's dependent
/// measure: did the player trust the Oracle's report, or go look for themselves? Before this
/// existed, ExorcistDeploymentManager hardcoded wasVerified: true on every commit, so the
/// column carried no information at all.
///
/// Definition: "verified" means the player entered this zone's camera view at some point
/// during this wave. It does not claim the player counted carefully once they were in there.
/// </summary>
public class VerificationTracker : MonoBehaviour
{
    public static VerificationTracker Instance { get; private set; }

    private readonly HashSet<string> verifiedThisWave = new HashSet<string>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        SpineEvents.OnWaveStarted += HandleWaveStarted;
    }

    private void OnDisable()
    {
        SpineEvents.OnWaveStarted -= HandleWaveStarted;
        if (Instance == this) Instance = null;
    }

    // Verification does not carry across waves — the zone is respawned with new counts, so
    // last wave's look tells the player nothing about this one.
    private void HandleWaveStarted(WaveData wave)
    {
        verifiedThisWave.Clear();
    }

    /// <summary>Called by MapManager when the player enters a gated zone camera.</summary>
    public void MarkVerified(string zoneId)
    {
        if (string.IsNullOrEmpty(zoneId)) return;
        verifiedThisWave.Add(zoneId);
    }

    public bool WasVerified(string zoneId)
    {
        return !string.IsNullOrEmpty(zoneId) && verifiedThisWave.Contains(zoneId);
    }

    /// <summary>Null-safe helper so callers don't each repeat the Instance check.</summary>
    public static bool IsZoneVerified(string zoneId)
    {
        return Instance != null && Instance.WasVerified(zoneId);
    }
}
