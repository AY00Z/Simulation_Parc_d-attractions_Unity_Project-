using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// A non-visiting person: walks to a random nearby spot, pauses a moment, and starts again.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class CrowdMember : MonoBehaviour
{
    [Tooltip("Maximum distance of the next random destination (meters).")]
    [SerializeField, Min(1f)] private float wanderRadius = 30f;

    [Tooltip("Pause between two walks, in seconds (x = min, y = max).")]
    [SerializeField] private Vector2 pauseRange = new Vector2(1f, 4f);

    [Tooltip("Distance to the destination at which the walk counts as finished (meters).")]
    [SerializeField] private float arrivalDistance = 1f;

    private const int MaxAttempts = 5;
    private const float MaxDistanceToNavMesh = 5f;

    private NavMeshAgent agent;
    private bool isWalking;
    private float resumeTime;

    private void Awake() => agent = GetComponent<NavMeshAgent>();

    private void Start() => PickNewDestination();

    private void Update()
    {
        if (!agent.isOnNavMesh) return;

        if (isWalking)
        {
            if (!agent.pathPending && agent.remainingDistance <= arrivalDistance)
            {
                isWalking = false;
                resumeTime = Time.time + Random.Range(pauseRange.x, pauseRange.y);
            }
        }
        else if (Time.time >= resumeTime)
        {
            PickNewDestination();
        }
    }

    private void PickNewDestination()
    {
        if (!agent.isOnNavMesh) return;

        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            Vector3 candidate = transform.position + new Vector3(offset.x, 0f, offset.y);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, MaxDistanceToNavMesh, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                isWalking = true;
                return;
            }
        }

        // Nothing walkable found this time: try again in a second.
        resumeTime = Time.time + 1f;
    }
}