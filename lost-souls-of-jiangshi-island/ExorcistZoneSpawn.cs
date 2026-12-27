using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ExorcistZoneSpawner : MonoBehaviour
{
    [System.Serializable]
    private struct ZoneSpawnPoint
    {
        public string zoneId;
        public Transform spawnPoint;
    }

    [Header("Zone Spawnpoints")]
    [Tooltip("One entry per zoneId. MUST MATCH ZoneController active IDs exactly.")]
    [SerializeField] private List<ZoneSpawnPoint> zoneSpawnPoints = new List<ZoneSpawnPoint>();

    [Header("Exorcist Prefabs")]
    [Tooltip("The Exorcist prefab model to deploy into the zones")]
    [SerializeField] private GameObject exorcistPrefab;

    private Dictionary<string, Transform> spawnPointLookup;

    // Exorcists we actually created, per zone. Tracking them explicitly is what lets us clean
    // up precisely instead of sweeping an area and hoping we only hit our own units.
    private readonly Dictionary<string, List<GameObject>> spawnedByZone = new Dictionary<string, List<GameObject>>();

    private void OnEnable()
    {
        SpineEvents.OnWaveReset += HandleWaveReset;
    }

    private void OnDisable()
    {
        SpineEvents.OnWaveReset -= HandleWaveReset;
    }

    // Exorcists used to survive the wave that deployed them: nothing here listened to any wave
    // event, so they were only ever removed when the player next committed to that same zone.
    // A wave that timed out without pressing OK left them standing in the verify camera.
    private void HandleWaveReset(WaveData wave)
    {
        foreach (var kv in spawnedByZone)
        {
            DestroyList(kv.Value);
        }
        spawnedByZone.Clear();
    }

    private void DestroyList(List<GameObject> units)
    {
        if (units == null) return;
        for (int i = units.Count - 1; i >= 0; i--)
        {
            if (units[i] != null) Destroy(units[i]);
        }
        units.Clear();
    }

    private void Awake()
    {
        // TRAP BREAKER: If this spawner script accidentally got attached to an Exorcist clone,
        // kill this script immediately so it doesn't spawn ghost duplicates!
        if (GetComponent<NPCRandomMovement>() != null || GetComponent<NavMeshAgent>() != null || (transform.parent != null && transform.parent.name.Contains("Clone")))
        {
            Destroy(this);
            return;
        }

        InitializeSpawner();
    }

    private void InitializeSpawner()
    {
        spawnPointLookup = new Dictionary<string, Transform>();

        foreach (ZoneSpawnPoint zoneSpawnPoint in zoneSpawnPoints)
        {
            if (zoneSpawnPoint.spawnPoint != null && !string.IsNullOrEmpty(zoneSpawnPoint.zoneId))
            {
                string cleanedId = zoneSpawnPoint.zoneId.Trim().ToUpper();
                spawnPointLookup[cleanedId] = zoneSpawnPoint.spawnPoint;
            }
        }
    }

    public void SpawnExorcistsInZone(string zoneId, int count)
    {
        if (string.IsNullOrEmpty(zoneId)) return;

        if (spawnPointLookup == null)
        {
            InitializeSpawner();
        }

        string upperId = zoneId.Trim().ToUpper();

        if (spawnPointLookup.TryGetValue(upperId, out Transform spawnTarget))
        {
            // --- CLEAR THIS ZONE'S PREVIOUS EXORCISTS ---
            // This used to destroy every NPCRandomMovement within 35 units of the spawn point,
            // then every child of the spawn transform. Jiangshi, villagers and healers all carry
            // NPCRandomMovement, so deploying exorcists silently deleted civilians and Jiangshi
            // standing nearby — Shrine's civilian spawn is only ~31 units away, and the others
            // came into range as NPCs wandered. Jiangshi removed that way never counted as
            // exorcised, which corrupted zone_held. Now only our own tracked units are removed.
            List<GameObject> previous;
            if (!spawnedByZone.TryGetValue(upperId, out previous))
            {
                previous = new List<GameObject>();
                spawnedByZone[upperId] = previous;
            }
            DestroyList(previous);

            if (count <= 0)
            {
                Debug.LogWarning($"[ExorcistZoneSpawner] Absolute wipe successful for Zone: {zoneId}. No new units spawned.");
                return; 
            }

            // --- SPAWN FRESH LIVING CLONES ---
            for (int s = 0; s < count; s++)
            {
                Vector3 spreadOffset = new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f));
                Vector3 finalSpawnPosition = spawnTarget.position + spreadOffset;
                
                GameObject newUnit = Instantiate(exorcistPrefab, finalSpawnPosition, spawnTarget.rotation);
                
                if (newUnit != null)
                {
                    // FIXED: Using 'true' ensures the model doesn't inherit parent scale/offset multiplication artifact anomalies
                    newUnit.transform.SetParent(spawnTarget, true);
                    newUnit.transform.position = finalSpawnPosition;
                    previous.Add(newUnit);
                }
            }

            Debug.Log($"<color=#33FF33>[SPAWNER LOG]</color> Visual cleanup complete! Spawned <b>{count}</b> fresh Exorcists into Zone: {zoneId}");
        }
    }
}
