using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class NPCRandomSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private GameObject npcPrefab;
    [SerializeField] private int numberOfNPCs = 5;

    [Header("Spawn Area")]
    [SerializeField] private Vector3 spawnAreaCenter = Vector3.zero;
    [SerializeField] private Vector3 spawnAreaSize = new Vector3(50f, 0f, 50f);

    [Header("Random Waypoints in Area")]
    [Tooltip("How many random waypoints to generate per NPC")]
    public int randomWaypointsPerNPC = 4;
    [Tooltip("Maximum distance from spawn point for waypoints")]
    public float maxWaypointDistance = 15f;

    [Header("NavMesh Settings")]
    [SerializeField] private float maxNavMeshDistance = 10f; // How far to search for valid NavMesh
    [SerializeField] private int maxSpawnAttempts = 30; // Attempts per NPC before giving up

    [Header("Spacing (Optional)")]
    [SerializeField] private bool enforceMinimumSpacing = false;
    [SerializeField] private float minimumSpacingBetweenNPCs = 5f;

    private void Start()
    {
        SpawnNPCs();
        npcPrefab.SetActive(false);

    }

    private void SpawnNPCs()
    {
        int spawnedCount = 0;

        for (int i = 0; i < numberOfNPCs; i++)
        {
            Vector3 spawnPosition;

            if (TryFindValidSpawnPosition(out spawnPosition))
            {
                GameObject npc = Instantiate(npcPrefab, spawnPosition, Quaternion.identity);
                npc.name = $"NPC_{i + 1}";
                npc.transform.parent = this.transform;

                // Assign random patrol points
                AssignRandomPatrol(npc, spawnPosition);

                spawnedCount++;

                //Debug.Log($"Spawned NPC {i + 1} at {spawnPosition}");

            }
            else
            {
                Debug.LogWarning($"Failed to find valid spawn position for NPC {i + 1}");
            }
        }

        //Debug.Log($"Successfully spawned {spawnedCount}/{numberOfNPCs} NPCs");
    }

    private bool TryFindValidSpawnPosition(out Vector3 position)
    {
        position = Vector3.zero;

        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            // Generate random position within spawn area
            Vector3 randomPoint = GetRandomPointInArea();

            // Check if point is on NavMesh
            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, maxNavMeshDistance, NavMesh.AllAreas))
            {
                // Check spacing if enabled
                if (enforceMinimumSpacing && !IsValidSpacing(hit.position))
                {
                    continue; // Try again
                }

                position = hit.position;
                return true;
            }
        }

        return false;
    }

    private void AssignRandomPatrol(GameObject npc, Vector3 spawnPosition)
    {
        MazeHunterAI hunterAI = npc.GetComponent<MazeHunterAI>();
        if (hunterAI == null)
        {
            Debug.LogWarning($"NPC {npc.name} has no MazeHunterAI component!");
            return;
        }

        // Create a parent object to organize waypoints
        GameObject waypointParent = new GameObject($"{npc.name}_Waypoints");
        waypointParent.transform.position = spawnPosition;
        waypointParent.transform.parent = this.transform;

        List<Transform> waypoints = new List<Transform>();

        // Generate random waypoints
        for (int i = 0; i < randomWaypointsPerNPC; i++)
        {
            // Generate random offset within sphere
            Vector3 randomOffset = Random.insideUnitSphere * maxWaypointDistance;
            randomOffset.y = 0; // Keep waypoints on same height level

            Vector3 targetPos = spawnPosition + randomOffset;

            // Find nearest valid NavMesh position
            if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            {
                // Create waypoint GameObject
                GameObject waypoint = new GameObject($"Waypoint_{i + 1}");
                waypoint.transform.position = hit.position;
                waypoint.transform.parent = waypointParent.transform;

                waypoints.Add(waypoint.transform);
            }
            else
            {
                Debug.LogWarning($"Could not find valid NavMesh position for waypoint {i + 1} of {npc.name}");
            }
        }

        // Assign waypoints to the NPC's AI
        if (waypoints.Count > 0)
        {
            hunterAI.patrolPoints = waypoints.ToArray();
            Debug.Log($"Created {waypoints.Count} random waypoints for {npc.name}");
        }
        else
        {
            Debug.LogWarning($"Failed to create any valid waypoints for {npc.name}");
        }
    }

    private Vector3 GetRandomPointInArea()
    {
        float randomX = Random.Range(-spawnAreaSize.x / 2f, spawnAreaSize.x / 2f);
        float randomZ = Random.Range(-spawnAreaSize.z / 2f, spawnAreaSize.z / 2f);

        Vector3 localPoint = new Vector3(randomX, 0f, randomZ);
        Vector3 worldPoint = transform.TransformPoint(spawnAreaCenter + localPoint);

        return worldPoint;
    }

    private bool IsValidSpacing(Vector3 proposedPosition)
    {
        // Check distance to all already spawned NPCs
        MazeHunterAI[] existingNPCs = transform.GetComponentsInChildren<MazeHunterAI>();

        foreach (MazeHunterAI npc in existingNPCs)
        {
            float distance = Vector3.Distance(proposedPosition, npc.transform.position);
            if (distance < minimumSpacingBetweenNPCs)
            {
                return false; // Too close to another NPC
            }
        }

        return true;
    }

    // Call this to respawn all NPCs (useful for restarting game)
    public void RespawnAllNPCs()
    {
        // Clear existing NPCs
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }

        SpawnNPCs();
    }

    // Visualize spawn area in editor
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(spawnAreaCenter, spawnAreaSize);

        Gizmos.color = new Color(1f, 1f, 0f, 0.1f);
        Gizmos.DrawCube(spawnAreaCenter, spawnAreaSize);

        // Draw max waypoint distance preview 
        Gizmos.color = Color.green;
        Gizmos.matrix = Matrix4x4.identity;
        Vector3 previewCenter = transform.TransformPoint(spawnAreaCenter);
        Gizmos.DrawWireSphere(previewCenter, maxWaypointDistance);

        Gizmos.color = new Color(0f, 1f, 0f, 0.1f);
        Gizmos.DrawSphere(previewCenter, maxWaypointDistance);
    }
}