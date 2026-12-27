using UnityEngine;
using UnityEngine.AI;

public class NPCRandomMovement : MonoBehaviour
{
    public float wanderRadius = 10f;
    public float wanderTimer = 5f;

    private NavMeshAgent agent;
    private float timer;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        timer = wanderTimer;
    }

    void Update()
    {
        // 1. SAFETY GUARD: Exit immediately if the agent is missing, inactive, or not placed on a NavMesh yet.
        if (agent == null || !agent.gameObject.activeInHierarchy || !agent.isOnNavMesh)
        {
            return;
        }

        timer += Time.deltaTime;

        // 2. YOUR ORIGINAL LOGIC: Safe to run now that we verified agent.isOnNavMesh above!
        if (timer >= wanderTimer || !agent.hasPath || agent.remainingDistance <= agent.stoppingDistance)
        {
            Vector3 newPos = RandomNavMeshLocation(wanderRadius);
            
            agent.SetDestination(newPos);
            
            timer = 0;
        }
    }

    public Vector3 RandomNavMeshLocation(float radius)
    {
        Vector3 randomDirection = Random.insideUnitSphere * radius;
        randomDirection += transform.position;

        NavMeshHit navHit;

        if (NavMesh.SamplePosition(randomDirection, out navHit, radius, NavMesh.AllAreas))
        {
            return navHit.position;
        }

        return transform.position;
    }
}
