using UnityEngine;
using System.Collections;

public class ProceduralMapManager : MonoBehaviour
{
    [Header("References")]
    public MapGenerator mapGenerator;
    public PlayerSpawner playerSpawner;
    public EnemySpawner enemySpawner;
    public NavMeshBaker navMeshBaker;

    [Header("Timing Settings")]
    [Tooltip("Delay after map generation before baking NavMesh")]
    public float navMeshBakeDelay = 0.5f;
    
    [Tooltip("Delay after NavMesh baking before spawning enemies")]
    public float enemySpawnDelay = 1.0f;

    [Header("Debug")]
    public bool showDebugLogs = true;

    private bool isMapGenerated = false;
    private bool isPlayerSpawned = false;
    private bool isNavMeshBaked = false;
    private bool areEnemiesSpawned = false;

    void Awake()
    {
        // Auto-find components on same GameObject
        if (mapGenerator == null)
            mapGenerator = GetComponent<MapGenerator>();
        
        if (navMeshBaker == null)
            navMeshBaker = GetComponent<NavMeshBaker>();
        
        // Find in scene if not assigned
        if (playerSpawner == null)
            playerSpawner = FindFirstObjectByType<PlayerSpawner>();
        
        if (enemySpawner == null)
            enemySpawner = FindFirstObjectByType<EnemySpawner>();
    }

    void Start()
    {
        StartCoroutine(GenerateCompleteMap());
    }

    IEnumerator GenerateCompleteMap()
    {
        if (showDebugLogs)
            Debug.Log("[ProceduralMapManager] Starting complete map generation sequence...");

        // Step 1: Generate the procedural map
        yield return StartCoroutine(GenerateMapStep());

        // Step 2: Bake NavMesh
        yield return StartCoroutine(BakeNavMeshStep());

        // Step 3: Spawn enemies
        yield return StartCoroutine(SpawnEnemiesStep());

        if (showDebugLogs)
            Debug.Log("[ProceduralMapManager] Complete map generation sequence finished!");
    }

    IEnumerator GenerateMapStep()
    {
        if (mapGenerator == null)
        {
            Debug.LogError("[ProceduralMapManager] MapGenerator not assigned!");
            yield break;
        }

        if (showDebugLogs)
            Debug.Log("[ProceduralMapManager] Step 1/3: Generating procedural map...");

        // Generate the map (calculates spawn positions)
        mapGenerator.GenerateMapExternal();
        isMapGenerated = true;

        if (showDebugLogs)
            Debug.Log("[ProceduralMapManager] Map generated successfully!");

        // Now spawn player and goal
        yield return StartCoroutine(SpawnPlayerAndGoal());
    }

    IEnumerator SpawnPlayerAndGoal()
    {
        if (playerSpawner == null)
        {
            Debug.LogWarning("[ProceduralMapManager] PlayerSpawner not assigned, skipping player spawn.");
            yield break;
        }

        if (showDebugLogs)
            Debug.Log("[ProceduralMapManager] Spawning player and goal...");

        // Spawn player at calculated position
        Vector3 playerPos = mapGenerator.PlayerSpawnPosition;
        playerSpawner.SpawnPlayer(playerPos);

        // Spawn goal at calculated position
        Vector3 goalPos = mapGenerator.GoalSpawnPosition;
        playerSpawner.SpawnGoal(goalPos);

        isPlayerSpawned = true;

        if (showDebugLogs)
            Debug.Log("[ProceduralMapManager] Player and goal spawned successfully!");

        yield return null;
    }

    IEnumerator BakeNavMeshStep()
    {
        if (showDebugLogs)
            Debug.Log($"[ProceduralMapManager] Step 2/3: Waiting {navMeshBakeDelay}s before baking NavMesh...");

        yield return new WaitForSeconds(navMeshBakeDelay);

        if (navMeshBaker != null)
        {
            if (showDebugLogs)
                Debug.Log("[ProceduralMapManager] Baking NavMesh...");

            navMeshBaker.BakeNavMesh();
            isNavMeshBaked = true;

            if (showDebugLogs)
                Debug.Log("[ProceduralMapManager] NavMesh baked successfully!");
        }
        else
        {
            Debug.LogWarning("[ProceduralMapManager] NavMeshBaker not assigned, skipping NavMesh baking.");
        }
    }

    IEnumerator SpawnEnemiesStep()
    {
        if (showDebugLogs)
            Debug.Log($"[ProceduralMapManager] Step 3/3: Waiting {enemySpawnDelay}s before spawning enemies...");

        yield return new WaitForSeconds(enemySpawnDelay);

        if (enemySpawner != null)
        {
            if (showDebugLogs)
                Debug.Log("[ProceduralMapManager] Spawning enemies...");

            // Call EnemySpawner to initialize and spawn all enemies
            enemySpawner.InitializeAndSpawn();
            areEnemiesSpawned = true;

            if (showDebugLogs)
                Debug.Log("[ProceduralMapManager] Enemy spawning completed!");
        }
        else
        {
            Debug.LogWarning("[ProceduralMapManager] EnemySpawner not assigned, skipping enemy spawning.");
        }
    }

    /// <summary>
    /// Regenerates the entire map, clearing enemies and restarting the process
    /// </summary>
    public void RegenerateMap()
    {
        if (showDebugLogs)
            Debug.Log("[ProceduralMapManager] Regenerating map...");

        StopAllCoroutines();

        // Clear existing enemies
        DestroyAllEnemies();

        // Clear player if exists
        DestroyPlayer();

        // Clear NavMesh
        if (navMeshBaker != null)
            navMeshBaker.ClearNavMesh();

        // Reset flags
        isMapGenerated = false;
        isPlayerSpawned = false;
        isNavMeshBaked = false;
        areEnemiesSpawned = false;

        // Restart generation
        StartCoroutine(GenerateCompleteMap());
    }

    void DestroyAllEnemies()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in enemies)
        {
            Destroy(enemy);
        }

        if (showDebugLogs)
            Debug.Log($"[ProceduralMapManager] Destroyed {enemies.Length} enemies.");
    }

    void DestroyPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            Destroy(player);
            if (showDebugLogs)
                Debug.Log("[ProceduralMapManager] Destroyed player.");
        }
    }

    /// <summary>
    /// Returns whether the complete map generation is finished
    /// </summary>
    public bool IsGenerationComplete()
    {
        return isMapGenerated && isPlayerSpawned && isNavMeshBaked && areEnemiesSpawned;
    }

    /// <summary>
    /// Returns the current state of the generation process
    /// </summary>
    public string GetGenerationStatus()
    {
        if (!isMapGenerated) return "Generating map...";
        if (!isPlayerSpawned) return "Spawning player...";
        if (!isNavMeshBaked) return "Baking NavMesh...";
        if (!areEnemiesSpawned) return "Spawning enemies...";
        return "Complete!";
    }
}
