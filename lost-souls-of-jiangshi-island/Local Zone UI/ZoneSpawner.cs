using System.Collections.Generic;
using UnityEngine;

public class ZoneSpawner : MonoBehaviour
{
    [System.Serializable]
    private struct ZoneSpawnPoint
    {
        public string zoneId;
        public Transform spawnPoint;
    }

    [Header("Zone Spawnpoints")]
    [Tooltip("One entry per zoneId for condition JSON. MUST MATCH AARIN'S KnownZoneIds EXACTLY OR ITS COOKED")]
    [SerializeField] private List<ZoneSpawnPoint> zoneSpawnPoints = new List<ZoneSpawnPoint>();

    [Header("Jiangshi Prefabs")]
    [Tooltip("Saf's amazing Jiangshi prefab model")]
    [SerializeField] private GameObject jiangshiPrefab;

    [Header("References")]
    [Tooltip("The zonecontroller for this scene (drag in) - NOTE: there should only ever be ONE.")]
    [SerializeField] private ZoneController zoneController;

    [Tooltip("Reference to the scene's WaveManager so we can register visual objects for despawning.")]
    [SerializeField] private WaveManager waveManager;

    private Dictionary<string, Transform> spawnPointLookup;

    private void Awake()
    {   
        spawnPointLookup = new Dictionary<string, Transform>();
        foreach (ZoneSpawnPoint zoneSpawnPoint in zoneSpawnPoints)
        {
            if (zoneSpawnPoint.spawnPoint != null)
            {
                string cleanedId = zoneSpawnPoint.zoneId.Trim().ToUpper();
                spawnPointLookup[cleanedId] = zoneSpawnPoint.spawnPoint;
            }
        }

        // Automated fallback fallback discovery if you forget to drag it into the Inspector
        if (waveManager == null)
        {
            waveManager = Object.FindFirstObjectByType<WaveManager>();
        }
    }

    private void OnEnable()
    {
        SpineEvents.OnWaveStarted += HandleWaveStarted;
    }

    private void OnDisable()
    {
        SpineEvents.OnWaveStarted -= HandleWaveStarted;
    }
    
    private void HandleWaveStarted(WaveData wave)
    {
        foreach (ZoneWaveData zoneData in wave.zones)
        {
            string cleanedId = zoneData.zoneId.Trim().ToUpper();
            List<GameObject> spawnedJiangshi = SpawnJiangshiForZone(zoneData);
            
            spawnPointLookup.TryGetValue(cleanedId, out Transform zoneAnchor);

            if (zoneController != null)
            {
                zoneController.ActivateZone(zoneData, spawnedJiangshi, zoneAnchor);
            }
        }
    }
    
    private List<GameObject> SpawnJiangshiForZone(ZoneWaveData zoneData)
    {
       var spawned = new List<GameObject>();
       string cleanedId = zoneData.zoneId.Trim().ToUpper();

       if (!spawnPointLookup.TryGetValue(cleanedId, out Transform spawnPoint))
       {
           Debug.LogError($"ZoneSpawner: No spawn point found for zoneId '{cleanedId}'. Cannot spawn Jiangshi.");
           return spawned;
       }

       for (int i = 0; i < zoneData.trueJiangshiCount; i++)
       {    
            Vector3 offset = Random.insideUnitSphere * 2f;
            offset.y = 0f;

            GameObject instance = Instantiate(
                jiangshiPrefab,
                spawnPoint.position + offset,
                spawnPoint.rotation,
                spawnPoint);
            
            spawned.Add(instance);

            // CRITICAL FIX: Inform WaveManager about this specific visual instance
            if (waveManager != null)
            {
                waveManager.RegisterVisualJiangshi(cleanedId, instance);
            }
       }
       return spawned;
    }
}
