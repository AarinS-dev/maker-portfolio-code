using UnityEngine;
using System.Collections; // Required for IEnumerator

public class HealerDeployment : MonoBehaviour
{
    [Header("Target Configuration")]
    [Tooltip("Must match the Zone ID of the ZoneInterfaceController it listens to.")]
    public string zoneId;

    [Header("Spawn Settings")]
    public GameObject exorcistPrefab;
    public Transform[] spawnPoints; // Array of locations where units can appear
    public float spawnDelay = 0.2f;  // Delay between individual unit spawns

    private Coroutine spawnRoutine; // Track active routine to prevent double-spawning bugs

    private void OnEnable()
    {
        SpineEvents.OnZoneResolved += HandleZoneResolved;
    }

    private void OnDisable()
    {
        SpineEvents.OnZoneResolved -= HandleZoneResolved;
    }

    private void HandleZoneResolved(string incomingZoneId, ZoneOutcome outcome)
    {
        // Clean and standardize strings so typos/casing don't break your events
        string cleanLocalId = zoneId.Trim().ToUpper();
        string cleanIncomingId = incomingZoneId.Trim().ToUpper();

        if (cleanIncomingId != cleanLocalId) return;

        Debug.Log($"HealerDeployment: Zone {zoneId} resolved! Spawning {outcome.exorcistsAllocated} exorcists.");
        
        // FIX 2: Stop any currently running spawn loop before starting a new one
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
        }

        // Start spawning units over time
        spawnRoutine = StartCoroutine(SpawnExorcistsRoutine(outcome.exorcistsAllocated));
    }

    private IEnumerator SpawnExorcistsRoutine(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (exorcistPrefab == null) break;

            // Pick a spawn point
            Transform selectedPoint = transform;
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                selectedPoint = spawnPoints[i % spawnPoints.Length];
            }

            // Spawn the physical unit into the scene
            GameObject unit = Instantiate(exorcistPrefab, selectedPoint.position, selectedPoint.rotation);

            yield return new WaitForSeconds(spawnDelay);
        }

        spawnRoutine = null; // Clear tracking when finished
    }
}
