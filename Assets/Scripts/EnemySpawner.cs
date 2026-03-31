using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class EnemySpawnConfig
{
    public GameObject enemyPrefab;
    [Range(0f, 1f)]
    public float spawnWeight = 1f;
    [Range(1, 10)]
    public int minGroupSize = 1;
    [Range(1, 10)]
    public int maxGroupSize = 3;
}

public class EnemySpawner : MonoBehaviour
{
    [Header("Enemy Types")]
    public List<EnemySpawnConfig> enemyTypes = new List<EnemySpawnConfig>();
    public EnemySpawnConfig finalEnemy;

    [Header("Spawn Settings")]
    [Tooltip("Total number of enemies to spawn at game start")]
    public int totalEnemiesToSpawn = 20;
    
    [Tooltip("Minimum distance from player spawn point")]
    public float minDistanceFromPlayer = 10f;
    
    [Tooltip("Height offset for enemy spawn")]
    public float spawnHeightOffset = 1f;
    
    [Tooltip("Delay before spawning enemies - Set to 0 if using ProceduralMapManager")]
    public float spawnDelay = 0f;

    [Header("Grouping Settings")]
    [Tooltip("Maximum distance between enemies in the same group")]
    [Range(1f, 10f)]
    public float groupRadius = 4f;
    
    [Tooltip("How much to prioritize grouping (0=random, 1=maximum grouping)")]
    [Range(0f, 1f)]
    public float groupingStrength = 0.7f;
    
    [Tooltip("Maximum attempts to find a valid spawn position per enemy")]
    public int maxSpawnAttempts = 100;
    
    [Tooltip("Maximum attempts to find a new group center before giving up")]
    public int maxGroupAttempts = 20;

    [Header("Validation")]
    [Tooltip("Check if spawn position has NavMesh before spawning")]
    public bool validateNavMesh = true;
    
    [Tooltip("Minimum distance between different enemy groups")]
    public float minGroupSeparation = 2f;
    
    [Tooltip("Allow partial group spawns if can't spawn all members")]
    public bool allowPartialGroups = true;

    [Header("Debug")]
    public bool showDebugLogs = true;
    public bool showGizmos = true;

    private MapGenerator mapGenerator;
    private PlayerSpawner playerSpawner;
    private HealthBarManager healthBarManager;
    private Vector3 playerSpawnPosition;
    private List<Vector3> spawnedPositions = new List<Vector3>();
    private System.Random random;

    void Start()
    {
        // Don't auto-start if controlled by ProceduralMapManager
        // The manager will call InitializeAndSpawn() when ready
    }

    /// <summary>
    /// Called by ProceduralMapManager to initialize and spawn enemies
    /// </summary>
    public void InitializeAndSpawn()
    {
        mapGenerator = FindFirstObjectByType<MapGenerator>();
        playerSpawner = FindFirstObjectByType<PlayerSpawner>();
        healthBarManager = FindFirstObjectByType<HealthBarManager>();

        if (mapGenerator == null)
        {
            Debug.LogError("[EnemySpawner] MapGenerator not found in scene!");
            return;
        }

        if (mapGenerator.map == null)
        {
            Debug.LogError("[EnemySpawner] MapGenerator.map is null! Map not generated yet?");
            return;
        }

        if (showDebugLogs)
            Debug.Log($"[EnemySpawner] Map size: {mapGenerator.map.GetLength(0)}x{mapGenerator.map.GetLength(1)}");

        if (enemyTypes.Count == 0 || enemyTypes.TrueForAll(e => e.enemyPrefab == null))
        {
            Debug.LogError("[EnemySpawner] No valid enemy prefabs assigned!");
            return;
        }

        random = new System.Random((int)(Time.realtimeSinceStartup * 1000));
        
        // Get player spawn position
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerSpawnPosition = player.transform.position;
            if (showDebugLogs)
                Debug.Log($"[EnemySpawner] Player found at position: {playerSpawnPosition}");
        }
        else
        {
            Debug.LogWarning("[EnemySpawner] Player not found, using world origin as reference");
            playerSpawnPosition = Vector3.zero;
        }

        // if (SettingsManager.Instance.GetStage() > 3) SpawnBoss();
        // else SpawnAllEnemies();
        // SpawnAllEnemies();
        // SpawnBoss();
        SpawnAllEnemies();
    }

    void SpawnAllEnemies()
    {
        if (showDebugLogs)
            Debug.Log($"[EnemySpawner] Starting spawn of {totalEnemiesToSpawn} enemies");

        int enemiesSpawned = 0;
        int remainingEnemies = totalEnemiesToSpawn;
        int consecutiveFailures = 0;
        int maxConsecutiveFailures = 5;

        while (remainingEnemies > 0 && enemiesSpawned < totalEnemiesToSpawn)
        {
            // Select random enemy type based on weights
            EnemySpawnConfig selectedConfig = SelectEnemyType();
            if (selectedConfig == null || selectedConfig.enemyPrefab == null)
            {
                Debug.LogWarning("[EnemySpawner] No valid enemy type selected");
                break;
            }

            // Determine group size
            int groupSize = random.Next(selectedConfig.minGroupSize, selectedConfig.maxGroupSize + 1);
            groupSize = Mathf.Min(groupSize, remainingEnemies);

            // Spawn the group
            int groupSpawned = SpawnEnemyGroup(selectedConfig, groupSize);
            enemiesSpawned += groupSpawned;
            remainingEnemies -= groupSpawned;

            if (groupSpawned == 0)
            {
                consecutiveFailures++;
                if (consecutiveFailures >= maxConsecutiveFailures)
                {
                    Debug.LogWarning($"[EnemySpawner] Failed to spawn {maxConsecutiveFailures} consecutive groups, ending spawn process");
                    break;
                }
            }
            else
            {
                consecutiveFailures = 0; // Reset on success
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"[EnemySpawner] Spawning complete! Total enemies spawned: {enemiesSpawned}/{totalEnemiesToSpawn}");
            if (enemiesSpawned < totalEnemiesToSpawn)
            {
                float percentage = (enemiesSpawned / (float)totalEnemiesToSpawn) * 100f;
                Debug.LogWarning($"[EnemySpawner] Only spawned {percentage:F1}% of requested enemies. Consider adjusting spawn parameters.");
            }
        }
    }

    void SpawnBoss()
    {
        if (showDebugLogs)
            Debug.Log("[EnemySpawner] Initializing Final Enemy Spawn Sequence...");

        if (finalEnemy == null || finalEnemy.enemyPrefab == null)
        {
            Debug.LogError("[EnemySpawner] Final Enemy prefab is not assigned in the inspector!");
            return;
        }

        Vector3 spawnPos = Vector3.zero;
        int attempts = 0;

        while (spawnPos == Vector3.zero && attempts < maxSpawnAttempts)
        {
            spawnPos = FindValidSpawnPosition(Vector3.zero, false);
            attempts++;
        }

        if (spawnPos != Vector3.zero)
        {
            GameObject boss = Instantiate(finalEnemy.enemyPrefab, spawnPos, Quaternion.identity);
            spawnedPositions.Add(spawnPos);

            if (healthBarManager != null)
            {
                healthBarManager.OnEnemySpawned(boss);
            }

            if (showDebugLogs)
                Debug.Log($"[EnemySpawner] Final Enemy spawned at {spawnPos}");
        }
        else
        {
            Debug.LogError("[EnemySpawner] Could not find valid position for Final Enemy!");
        }
    }

    EnemySpawnConfig SelectEnemyType()
    {
        // Filter valid configs
        List<EnemySpawnConfig> validConfigs = enemyTypes.FindAll(e => e.enemyPrefab != null);
        if (validConfigs.Count == 0) return null;

        // Calculate total weight
        float totalWeight = 0f;
        foreach (var config in validConfigs)
        {
            totalWeight += config.spawnWeight;
        }

        // Select based on weight
        float randomValue = (float)random.NextDouble() * totalWeight;
        float cumulativeWeight = 0f;

        foreach (var config in validConfigs)
        {
            cumulativeWeight += config.spawnWeight;
            if (randomValue <= cumulativeWeight)
            {
                return config;
            }
        }

        return validConfigs[0];
    }

    int SpawnEnemyGroup(EnemySpawnConfig config, int groupSize)
    {
        // Try multiple times to find a good group center
        Vector3 groupCenter = Vector3.zero;
        int groupAttempt = 0;
        
        while (groupCenter == Vector3.zero && groupAttempt < maxGroupAttempts)
        {
            groupCenter = FindValidSpawnPosition(Vector3.zero, false);
            groupAttempt++;
        }
        
        if (groupCenter == Vector3.zero)
        {
            if (showDebugLogs)
                Debug.LogWarning($"[EnemySpawner] Could not find valid spawn position for group after {maxGroupAttempts} attempts");
            return 0;
        }

        int spawned = 0;
        int failedInGroup = 0;
        int maxFailedInGroup = Mathf.Max(1, groupSize / 2); // Allow up to half the group to fail

        for (int i = 0; i < groupSize; i++)
        {
            Vector3 spawnPos;
            
            if (i == 0)
            {
                // First enemy spawns at group center
                spawnPos = groupCenter;
            }
            else
            {
                // Subsequent enemies spawn near the group center
                spawnPos = FindValidSpawnPosition(groupCenter, true);
                if (spawnPos == Vector3.zero)
                {
                    failedInGroup++;
                    if (!allowPartialGroups || failedInGroup >= maxFailedInGroup)
                    {
                        if (showDebugLogs)
                            Debug.LogWarning($"[EnemySpawner] Too many failures in group ({failedInGroup}/{groupSize}), stopping group spawn");
                        break;
                    }
                    continue;
                }
            }

            // Spawn the enemy
            GameObject enemy = Instantiate(config.enemyPrefab, spawnPos, Quaternion.identity);
            spawnedPositions.Add(spawnPos);
            spawned++;

            // Register with health bar manager
            if (healthBarManager != null)
            {
                healthBarManager.OnEnemySpawned(enemy);
            }

            if (showDebugLogs && i == 0)
                Debug.Log($"[EnemySpawner] Spawned group of {config.enemyPrefab.name} at {spawnPos} (target size: {groupSize})");
        }

        if (showDebugLogs && spawned < groupSize)
            Debug.Log($"[EnemySpawner] Spawned partial group: {spawned}/{groupSize} enemies");

        return spawned;
    }

    Vector3 FindValidSpawnPosition(Vector3 preferredCenter, bool isGroupMember)
    {
        float searchRadius = isGroupMember ? groupRadius : 0f;
        
        int failedAttempts = 0;
        int failReasons_bounds = 0;
        int failReasons_wall = 0;
        int failReasons_playerDistance = 0;
        int failReasons_groupSeparation = 0;
        int failReasons_navmesh = 0;
        
        // For group members, gradually increase search radius if failing
        float currentSearchRadius = searchRadius;
        int attemptsPerRadiusIncrease = maxSpawnAttempts / 4;
        
        for (int attempt = 0; attempt < maxSpawnAttempts; attempt++)
        {
            // Gradually expand search radius for group members
            if (isGroupMember && attempt > 0 && attempt % attemptsPerRadiusIncrease == 0)
            {
                currentSearchRadius *= 1.5f;
                if (showDebugLogs)
                    Debug.Log($"[EnemySpawner] Expanding search radius to {currentSearchRadius:F2}");
            }
            
            Vector3 candidatePos;

            if (isGroupMember && preferredCenter != Vector3.zero)
            {
                // Spawn near group center with some randomness
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float distance = (float)random.NextDouble() * currentSearchRadius;
                
                // Use grouping strength to blend between clustered and random
                distance = Mathf.Lerp(currentSearchRadius, distance, groupingStrength);
                
                candidatePos = preferredCenter + new Vector3(
                    Mathf.Cos(angle) * distance,
                    0f,
                    Mathf.Sin(angle) * distance
                );
            }
            else
            {
                // Random position on the map
                candidatePos = GetRandomMapPosition();
            }

            // Validate position with detailed feedback
            var validationResult = IsValidSpawnPositionDetailed(candidatePos, isGroupMember);
            if (validationResult.isValid)
            {
                candidatePos.y = spawnHeightOffset;
                return candidatePos;
            }
            else
            {
                failedAttempts++;
                switch (validationResult.failReason)
                {
                    case "bounds": failReasons_bounds++; break;
                    case "wall": failReasons_wall++; break;
                    case "playerDistance": failReasons_playerDistance++; break;
                    case "groupSeparation": failReasons_groupSeparation++; break;
                    case "navmesh": failReasons_navmesh++; break;
                }
            }
        }

        // Log detailed failure reasons
        if (showDebugLogs)
        {
            Debug.LogWarning($"[EnemySpawner] Failed to find valid position after {failedAttempts} attempts:");
            Debug.LogWarning($"  - Out of bounds: {failReasons_bounds}");
            Debug.LogWarning($"  - Hit wall: {failReasons_wall}");
            Debug.LogWarning($"  - Too close to player: {failReasons_playerDistance}");
            Debug.LogWarning($"  - Too close to other group: {failReasons_groupSeparation}");
            Debug.LogWarning($"  - No NavMesh: {failReasons_navmesh}");
        }

        return Vector3.zero;
    }

    Vector3 GetRandomMapPosition()
    {
        int width = mapGenerator.map.GetLength(0);
        int height = mapGenerator.map.GetLength(1);
        
        int randomX = random.Next(0, width);
        int randomY = random.Next(0, height);
        
        float mapHeight = height * mapGenerator.squareSize;
        float mapWidth = width * mapGenerator.squareSize;
        
        Vector3 position = new Vector3(
            (-mapWidth / 2) + randomX * mapGenerator.squareSize + mapGenerator.squareSize / 2f,
            spawnHeightOffset,
            (-mapHeight / 2) + randomY * mapGenerator.squareSize + mapGenerator.squareSize / 2f
        );
        
        return position;
    }

    bool IsValidSpawnPosition(Vector3 position, bool isGroupMember)
    {
        return IsValidSpawnPositionDetailed(position, isGroupMember).isValid;
    }

    (bool isValid, string failReason) IsValidSpawnPositionDetailed(Vector3 position, bool isGroupMember)
    {
        // Convert world position to map coordinates
        Vector3 mapPosition = WorldToMapCoordinates(position);
        int x = Mathf.RoundToInt(mapPosition.x);
        int y = Mathf.RoundToInt(mapPosition.y);

        // Check if within map bounds
        if (x < 0 || x >= mapGenerator.map.GetLength(0) || 
            y < 0 || y >= mapGenerator.map.GetLength(1))
        {
            return (false, "bounds");
        }

        // Check if tile is walkable (0 = free space, 1 = wall)
        if (mapGenerator.map[x, y] != 0)
        {
            return (false, "wall");
        }

        // Check distance from player spawn
        float distanceFromPlayer = Vector3.Distance(position, playerSpawnPosition);
        if (distanceFromPlayer < minDistanceFromPlayer)
        {
            return (false, "playerDistance");
        }

        // If not a group member, check minimum separation from other groups
        if (!isGroupMember && minGroupSeparation > 0f)
        {
            foreach (Vector3 spawnedPos in spawnedPositions)
            {
                float distance = Vector3.Distance(position, spawnedPos);
                if (distance < minGroupSeparation)
                {
                    return (false, "groupSeparation");
                }
            }
        }

        // Optional: Validate NavMesh
        if (validateNavMesh)
        {
            UnityEngine.AI.NavMeshHit hit;
            if (!UnityEngine.AI.NavMesh.SamplePosition(position, out hit, 2f, UnityEngine.AI.NavMesh.AllAreas))
            {
                return (false, "navmesh");
            }
        }

        return (true, "");
    }

    Vector3 WorldToMapCoordinates(Vector3 worldPosition)
    {
        float mapHeight = mapGenerator.map.GetLength(1) * mapGenerator.squareSize;
        float mapWidth = mapGenerator.map.GetLength(0) * mapGenerator.squareSize;

        float x = (worldPosition.x + mapWidth / 2f) / mapGenerator.squareSize;
        float y = (worldPosition.z + mapHeight / 2f) / mapGenerator.squareSize;

        return new Vector3(x, y, 0);
    }

    void OnDrawGizmos()
    {
        if (!showGizmos) return;

        // Draw spawned enemy positions
        Gizmos.color = Color.red;
        foreach (Vector3 pos in spawnedPositions)
        {
            Gizmos.DrawWireSphere(pos, 0.5f);
        }

        // Draw player exclusion zone
        if (Application.isPlaying && playerSpawnPosition != Vector3.zero)
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
            DrawCircle(playerSpawnPosition, minDistanceFromPlayer, 32);
        }
    }

    void DrawCircle(Vector3 center, float radius, int segments)
    {
        float angle = 0f;
        Vector3 lastPoint = center + new Vector3(radius, 0, 0);

        for (int i = 1; i <= segments; i++)
        {
            angle = i * 360f / segments * Mathf.Deg2Rad;
            Vector3 newPoint = center + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
            Gizmos.DrawLine(lastPoint, newPoint);
            lastPoint = newPoint;
        }
    }
}
