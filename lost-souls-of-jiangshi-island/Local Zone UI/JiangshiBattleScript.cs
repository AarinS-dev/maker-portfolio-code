using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class JiangshiBattle : MonoBehaviour
{
    [Header("Combat Stats")]
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private int attackDamage = 10;

    [Header("Targeting Filters")]
    [SerializeField] private float detectionRadius = 25f; 
    [SerializeField] private LayerMask exorcistLayer;

    [Header("Multiplication Engine")]
    [Tooltip("Seconds between each reproduction drop")]
    [SerializeField] private float multiplicationInterval = 10f;

    [Header("Zone Configuration")]
    [Tooltip("MUST match your JSON Zone IDs (e.g., A, B, C) so counters update!")]
    [SerializeField] private string assignedZoneId = "A";

    // EXPO SHIELD FLAG: Prevents clones from accidentally breeding more clones
    private bool isClone = false;

    private NavMeshAgent agent;
    private Transform currentTarget;
    private float nextAttackTime = 0f;
    private float multiplicationTimer;
    private WaveManager waveManager;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        multiplicationTimer = multiplicationInterval;
        waveManager = Object.FindFirstObjectByType<WaveManager>();
        
        EnsureTrackableName();
    }

    private void Start()
    {
        currentTarget = FindClosestExorcist();
    }

    public void InitializeZone(string zoneId, bool setAsClone = false)
    {
        assignedZoneId = zoneId.Trim().ToUpper();
        isClone = setAsClone; // Mark clones so they don't loop-multiply
        EnsureTrackableName();
    }

    public string GetAssignedZoneId() => assignedZoneId;

    private void EnsureTrackableName()
    {
        if (!gameObject.name.Contains("Jiangshi_Visual"))
        {
            string suffix = isClone ? "Clone" : "Parent";
            gameObject.name = $"Jiangshi_Visual_{assignedZoneId}_{suffix}_{Random.Range(100, 999)}";
        }
    }

    private void Update()
    {
        if (agent == null || !agent.enabled) return;

        // CRITICAL CHECK: Only original units multiply. Clones cannot multiply!
        if (!isClone)
        {
            HandleMultiplication();
        }

        if (currentTarget == null || !currentTarget.gameObject.activeInHierarchy)
        {
            currentTarget = FindClosestExorcist();
        }

        if (currentTarget != null)
        {
            EngageTarget();
        }
        else if (agent.isOnNavMesh && agent.hasPath)
        {
            agent.ResetPath();
        }
    }

    private void HandleMultiplication()
    {
        multiplicationTimer -= Time.deltaTime;
        if (multiplicationTimer <= 0f)
        {
            multiplicationTimer = multiplicationInterval;
            
            Vector3 spawnOffset = new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));
            Vector3 finalSpawnPos = transform.position + spawnOffset;

            if (NavMesh.SamplePosition(finalSpawnPos, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
            {
                finalSpawnPos = hit.position;
            }

            GameObject clone = Instantiate(gameObject, finalSpawnPos, transform.rotation);
            clone.transform.SetParent(transform.parent, true); 

            JiangshiBattle babyScript = clone.GetComponent<JiangshiBattle>();
            if (babyScript != null)
            {
                // CRITICAL PASS: Mark this newborn as a true Clone so its internal loop skips reproduction frames!
                babyScript.InitializeZone(assignedZoneId, true);
                babyScript.multiplicationTimer = multiplicationInterval;
                babyScript.currentTarget = null; 
            }

            if (waveManager != null)
            {
                waveManager.RegisterVisualJiangshi(assignedZoneId, clone);

                WaveData currentWave = waveManager.GetCurrentWaveData();
                if (currentWave != null && currentWave.zones != null)
                {
                    string targetKey = assignedZoneId.Trim().ToUpper();

                    for (int i = 0; i < currentWave.zones.Count; i++)
                    {
                        var zoneData = currentWave.zones[i];
                        if (zoneData.zoneId.Trim().ToUpper() == targetKey)
                        {
                            zoneData.trueJiangshiCount++;
                            zoneData.reportedCount++;
                            currentWave.zones[i] = zoneData; 
                            
                            Debug.Log($"<color=#FFCC00>[DATA ADDED]</color> Baby clone registered cleanly to Zone {assignedZoneId} data metrics.");
                            break;
                        }
                    }
                }
            }
        }
    }

    private Transform FindClosestExorcist()
    {
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, detectionRadius, exorcistLayer);
        Transform closest = null;
        float shortestDistance = Mathf.Infinity;

        foreach (Collider col in hitColliders)
        {
            if (col != null && (col.gameObject.CompareTag("Player") || col.gameObject.name.Contains("Exorcist")))
            {
                float distance = Vector3.Distance(transform.position, col.transform.position);
                if (distance < shortestDistance)
                {
                    shortestDistance = distance;
                    closest = col.transform;
                }
            }
        }
        return closest;
    }

    private void EngageTarget()
    {
        if (agent.isOnNavMesh)
        {
            agent.SetDestination(currentTarget.position);
        }

        Vector3 lookTarget = new Vector3(currentTarget.position.x, transform.position.y, currentTarget.position.z);
        transform.LookAt(lookTarget);

        if (Vector3.Distance(transform.position, currentTarget.position) <= attackRange)
        {
            if (Time.time >= nextAttackTime)
            {
                Debug.Log($"<color=#FF3333>[JIANGSHI ATTACK]</color> {gameObject.name} bit {currentTarget.name}!");
                nextAttackTime = Time.time + attackCooldown;
            }
        }
    }
}
