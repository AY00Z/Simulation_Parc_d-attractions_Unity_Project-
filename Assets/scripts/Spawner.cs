using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Creates visitors and crowd members on the NavMesh, scattered around spawn points.
/// SpawnVisitors() and SpawnCrowd() are meant to be called by UI buttons.
/// </summary>
public class Spawner : MonoBehaviour
{
    [Header("Prefabs")]
    [Tooltip("Prefab with a NavMeshAgent and the Visitor script.")]
    public GameObject visitorPrefab;

    [Tooltip("Prefab with a NavMeshAgent and the CrowdMember script.")]
    public GameObject crowdPrefab;

    [Header("Where")]
    [Tooltip("Agents appear around one of these points, picked at random. If empty, around this object.")]
    public Transform[] spawnPoints;

    [Tooltip("Agents are scattered within this radius around the spawn point (meters).")]
    [Min(0f)] public float spawnRadius = 10f;

    [Header("How many")]
    [Tooltip("Number of agents created per button click.")]
    [Min(1)] public int amountPerClick = 25;

    private const int MaxAttemptsPerAgent = 10;
    private const float MaxDistanceToNavMesh = 5f;

    // Empty parent objects, to keep the Hierarchy tidy.
    private Transform visitorsParent;
    private Transform crowdParent;

    public int VisitorCount => visitorsParent != null ? visitorsParent.childCount : 0;
    public int CrowdCount => crowdParent != null ? crowdParent.childCount : 0;

    private void Awake()
    {
        visitorsParent = new GameObject("Visitors (spawned)").transform;
        crowdParent = new GameObject("Crowd (spawned)").transform;
    }

    public void SpawnVisitors() => Spawn(visitorPrefab, visitorsParent);

    public void SpawnCrowd() => Spawn(crowdPrefab, crowdParent);

    private void Spawn(GameObject prefab, Transform parent)
    {
        if (prefab == null)
        {
            Debug.LogWarning("Spawner: a prefab is not assigned in the Inspector.", this);
            return;
        }

        int created = 0;
        for (int i = 0; i < amountPerClick; i++)
        {
            if (!TryGetSpawnPosition(out Vector3 position)) continue;

            Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            Instantiate(prefab, position, rotation, parent);
            created++;
        }

        if (created < amountPerClick)
        {
            Debug.LogWarning($"Spawner: only {created}/{amountPerClick} agents created. Move the spawn points onto the NavMesh.", this);
        }
    }

    // Random point around a spawn point, moved onto the closest walkable spot.
    private bool TryGetSpawnPosition(out Vector3 position)
    {
        Transform point = PickSpawnPoint();

        for (int attempt = 0; attempt < MaxAttemptsPerAgent; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * spawnRadius;
            Vector3 candidate = point.position + new Vector3(offset.x, 0f, offset.y);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, MaxDistanceToNavMesh, NavMesh.AllAreas))
            {
                position = hit.position;
                return true;
            }
        }

        position = Vector3.zero;
        return false;
    }

    private Transform PickSpawnPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0) return transform;

        Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
        return point != null ? point : transform;
    }

    // Scene view: the spawn zones, for the level designer.
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Gizmos.DrawWireSphere(transform.position, spawnRadius);
            return;
        }

        foreach (Transform point in spawnPoints)
        {
            if (point != null) Gizmos.DrawWireSphere(point.position, spawnRadius);
        }
    }
}