using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ExorcistCombat : MonoBehaviour
{
    [Header("Combat Stats")]
    [SerializeField] private float attackRange = 2.5f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private int attackDamage = 20;

    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    private int currentHealth;

    [Header("Targeting Filters")]
    [SerializeField] private float detectionRadius = 30f;
    [SerializeField] private LayerMask jiangshiLayer;

    [Header("Zone Tracking")]
    [Tooltip("Which zone this healer belongs to (e.g., A, B, C)")]
    [SerializeField] private string assignedZoneId = "A";

    private NavMeshAgent agent;
    private Transform currentTarget;
    private float nextAttackTime = 0f;
    private WaveManager waveManager;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        waveManager = Object.FindFirstObjectByType<WaveManager>();
        currentHealth = maxHealth;
        
        if (agent != null)
        {
            agent.stoppingDistance = attackRange - 0.2f;
        }

        // Dynamically figure out what zone container this healer was spawned into
        DetermineAssignedZone();
    }

    private void DetermineAssignedZone()
    {
        // If the spawner grouped them under a zone anchor, pull the zone ID from the parent name
        if (transform.parent != null)
        {
            string parentName = transform.parent.name.ToUpper();
            if (parentName.Contains("ZONE_A") || parentName.Contains("[MONSTER_HOLDER_A]")) assignedZoneId = "A";
            else if (parentName.Contains("ZONE_B")) assignedZoneId = "B";
            else if (parentName.Contains("ZONE_C")) assignedZoneId = "C";
        }
    }

    private void Update()
    {
        if (agent == null || !agent.enabled) return;

        if (currentTarget == null || !currentTarget.gameObject.activeInHierarchy)
        {
            currentTarget = FindClosestJiangshi();
        }

        if (currentTarget != null)
        {
            PurgeTarget();
        }
        else if (agent.isOnNavMesh && agent.hasPath)
        {
            agent.ResetPath(); 
        }
    }

    private Transform FindClosestJiangshi()
    {
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, detectionRadius, jiangshiLayer);
        Transform closest = null;
        float shortestDistance = Mathf.Infinity;

        foreach (Collider col in hitColliders)
        {
            if (col != null && col.gameObject != null && col.gameObject.name.Contains("Jiangshi_Visual"))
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

    private void PurgeTarget()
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
                ExecuteWipeStrike();
                nextAttackTime = Time.time + attackCooldown;
            }
        }
    }

    private void ExecuteWipeStrike()
    {
        if (currentTarget == null) return;

        string targetZone = assignedZoneId; 
        if (currentTarget.TryGetComponent(out JiangshiBattle jiangshiComp))
        {
            targetZone = jiangshiComp.GetAssignedZoneId();
        }

        if (waveManager != null)
        {
            waveManager.CleanseZone(targetZone, 1);
        }
        else
        {
            Destroy(currentTarget.gameObject);
        }
    }

    // PUBLIC DAMAGE METHOD: Called by Jiangshis when they attack this healer
    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        Debug.Log($"<color=#33FF33>[HEALER HP]</color> {gameObject.name} took {damage} damage! HP remaining: {currentHealth}");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log($"<color=#FF3333>[HEALER DEAD]</color> {gameObject.name} has fallen in Zone {assignedZoneId}!");
        
        // Deactivate this object first so the check below doesn't count it
        gameObject.SetActive(false);

        // Check if there are any other living healers remaining in this specific zone
        CheckZoneCollapse();

        Destroy(gameObject);
    }

private void CheckZoneCollapse()
{
    ExorcistCombat[] allHealers = Object.FindObjectsByType<ExorcistCombat>(FindObjectsSortMode.None);
    int livingHealersInMyZone = 0;

    foreach (ExorcistCombat healer in allHealers)
    {
        if (healer != null && healer.gameObject.activeInHierarchy && healer.assignedZoneId == this.assignedZoneId)
        {
            livingHealersInMyZone++;
        }
    }

    // TRIGGER ZONE DEFEAT
    if (livingHealersInMyZone == 0)
    {
        Debug.LogError($"<color=#FF0000>[ZONE COLLAPSE]</color> All healers dead! Zone {assignedZoneId} has fallen!");

        // --- SELF-CONTAINED BACKEND BYPASS ---
        // Instead of triggering an outside method name, we extract the array data here directly!
        var deploymentManager = Object.FindFirstObjectByType<ExorcistDeploymentManager>();
        
        if (deploymentManager != null && deploymentManager.sliders != null)
        {
            // Search through the scene's sliders array directly to find the matching index name
            string expectedSliderName = $"SliderExorcists_{assignedZoneId}";
            
            // Loop through the manager's public sliders to lock it out natively
            for (int i = 0; i < deploymentManager.sliders.Length; i++)
            {
                var slider = deploymentManager.sliders[i];
                if (slider != null && (slider.name.Contains(assignedZoneId) || slider.name == expectedSliderName))
                {
                    slider.value = 0;
                    slider.interactable = false; // Grays out input handle interactives
                    Debug.Log($"<color=#FF5555>[SELF BYPASS]</color> Locked slider index [{i}] natively for Zone: {assignedZoneId}");
                }
            }
        }
        else
        {
            // Deep scene visual text finder safety backup
            string expectedSliderName = $"SliderExorcists_{assignedZoneId}";
            GameObject sliderObj = GameObject.Find(expectedSliderName) ?? GameObject.Find("SliderExorcists") ?? GameObject.Find("SliderExcorsists");
            
            if (sliderObj != null && sliderObj.TryGetComponent(out UnityEngine.UI.Slider uiSlider))
            {
                uiSlider.value = 0;
                uiSlider.interactable = false;
            }
        }
    }
}
}