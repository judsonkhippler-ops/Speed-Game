using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyChase : MonoBehaviour
{
    [Header("Target")]
    public Transform player; // Leave empty to auto-find the object tagged "Player"

    [Header("Movement")]
    public float moveSpeed = 3.5f;
    public float stoppingDistance = 1.8f; // Stops right in front of you instead of pushing inside you

    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
        agent.stoppingDistance = stoppingDistance;

        // Auto-find the player if you didn't drag them into the Inspector
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }
    }

    void Update()
    {
        if (player == null || !agent.isOnNavMesh) return;

        // Continuously walk toward the player while staying snapped to the NavMesh floor
        agent.SetDestination(player.position);
    }
}
