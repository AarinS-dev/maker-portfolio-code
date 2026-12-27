using System.Collections.Generic;
using UnityEngine;

public class HumanSpawner : MonoBehaviour
{
    [System.Serializable]
    public struct ZoneSetup
    {
        [Tooltip("The text ID from your wave data (e.g. Housing, A, B)")]
        public string zoneId;
        [Tooltip("The physical location transform where units will spawn")]
        public Transform spawnPoint;
    }

    [Header("Dependencies")]
    [Tooltip("Drag your Wave Manager component/GameObject here!")]
    [SerializeField] private WaveManager waveManager;

    [Header("Prefabs")]
    [SerializeField] private GameObject humanPrefab;
    [SerializeField] private GameObject healerPrefab;
    
    [Header("Healer Ratio Calculation")]
    [Tooltip("X-Axis = Total humans in the zone from WaveManager.\nY-Axis = Exact number of healers to spawn.")]
    [SerializeField] private AnimationCurve healerCalculationCurve = AnimationCurve.Linear(0, 0, 10, 2);

    [Header("Manual Zone Mapping")]
    [SerializeField] private List<ZoneSetup> configuredZones = new List<ZoneSetup>();

    private readonly List<GameObject> activeUnits = new List<GameObject>();
    private readonly Dictionary<string, Transform> zonePoints = new Dictionary<string, Transform>();

    private void Awake()
    {
        InitializeZoneDictionary();
    }

    private void OnEnable()
    {
        SpineEvents.OnWaveStarted += HandleWaveStarted;
        SpineEvents.OnWaveReset += HandleWaveReset;
    }

    private void OnDisable()
    {
        SpineEvents.OnWaveStarted -= HandleWaveStarted;
        SpineEvents.OnWaveReset -= HandleWaveReset;
    }

    private void InitializeZoneDictionary()
    {
        zonePoints.Clear();
        foreach (var zone in configuredZones)
        {
            if (zone.spawnPoint == null || string.IsNullOrEmpty(zone.zoneId)) continue;

            string key = zone.zoneId.Trim();
            if (!zonePoints.ContainsKey(key))
            {
                zonePoints.Add(key, zone.spawnPoint);
            }
        }
    }

    private void HandleWaveStarted(WaveData wave)
    {
        ClearActiveUnits();

        if (wave.zones == null) return;

        foreach (ZoneWaveData zoneData in wave.zones)
        {
            string targetZone = zoneData.zoneId.Trim();

            if (zonePoints.TryGetValue(targetZone, out Transform spawnParent))
            {
                // 1. Pull the exact data count from the manager
                int dataHumanCount = zoneData.humansInZone;

                // 2. Evaluate how many healers should be made based on your curve
                int healerCount = Mathf.RoundToInt(healerCalculationCurve.Evaluate(dataHumanCount));
                
                // 3. Keep the full human count from data intact, adding healers on top!
                int standardHumanCount = dataHumanCount;

                // CONSOLE LOGGER: Check your Unity Console to see these exact calculations live!
                Debug.Log($"<color=cyan><b>[HumanSpawner]</b></color> Zone: <b>{targetZone}</b> | Wave Data requested: <b>{dataHumanCount}</b> humans. Curve evaluated: <b>{healerCount}</b> healers. Spawning total of {standardHumanCount + healerCount} units.");

                // 4. Run the spawn engine
                SpawnUnitsInZone(humanPrefab, standardHumanCount, spawnParent);
                SpawnUnitsInZone(healerPrefab, healerCount, spawnParent);
            }
        }
    }

    private void HandleWaveReset(WaveData wave)
    {
        ClearActiveUnits();
    }

    private void SpawnUnitsInZone(GameObject prefab, int count, Transform parentTransform)
    {
        if (prefab == null || count <= 0) return;

        for (int i = 0; i < count; i++)
            {
            Vector3 randomOffset = new Vector3(Random.Range(-2.0f, 2.0f), 0f, Random.Range(-2.0f, 2.0f));
            Vector3 spawnPos = parentTransform.position + randomOffset;

            GameObject newUnit = Instantiate(prefab, spawnPos, parentTransform.rotation, parentTransform);
            activeUnits.Add(newUnit);
        }
    }

    private void ClearActiveUnits()
    {
        foreach (var unit in activeUnits)
        {
            if (unit != null) Destroy(unit);
        }
        activeUnits.Clear();
    }
}
