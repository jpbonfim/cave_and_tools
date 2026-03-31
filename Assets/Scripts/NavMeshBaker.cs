using UnityEngine;
using UnityEngine.AI;

public class NavMeshBaker : MonoBehaviour
{
    [Header("NavMesh Settings")]
    public float agentRadius = 0.5f;
    public float agentHeight = 2f;
    public float maxSlope = 45f;
    public float stepHeight = 0.4f;

    [Header("Bake Settings")]
    public int voxelSize = 3;
    public int minRegionArea = 2;
    public float cellSize = 0.3f;
    public float cellHeight = 0.2f;

    [Header("Runtime")]
    public bool bakeOnStart = false;
    public bool autoRebake = false;
    public float rebakeInterval = 5f;

    private NavMeshData navMeshData;
    private NavMeshDataInstance navMeshInstance;
    private float lastBakeTime;

    void Start()
    {
        if (bakeOnStart)
        {
            Invoke(nameof(BakeNavMesh), 0.1f);
        }
    }

    void Update()
    {
        if (autoRebake && Time.time - lastBakeTime >= rebakeInterval)
        {
            BakeNavMesh();
        }
    }

    public void BakeNavMesh()
    {
        if (navMeshInstance.valid)
        {
            navMeshInstance.Remove();
        }

        navMeshData = new NavMeshData();

        NavMeshBuildSettings buildSettings = NavMesh.GetSettingsByID(0);
        if (buildSettings.agentTypeID == -1)
        {
            buildSettings = new NavMeshBuildSettings
            {
                agentTypeID = 0,
                agentRadius = agentRadius,
                agentHeight = agentHeight,
                agentSlope = maxSlope,
                agentClimb = stepHeight,
                minRegionArea = minRegionArea,
                overrideVoxelSize = true,
                voxelSize = voxelSize,
                overrideTileSize = false
            };
        }
        else
        {
            buildSettings.agentRadius = agentRadius;
            buildSettings.agentHeight = agentHeight;
            buildSettings.agentSlope = maxSlope;
            buildSettings.agentClimb = stepHeight;
        }

        Bounds mapBounds = CalculateMapBounds();
        var sources = CollectNavMeshSources();

        NavMeshBuilder.UpdateNavMeshData(navMeshData, buildSettings, sources, mapBounds);
        navMeshInstance = NavMesh.AddNavMeshData(navMeshData);

        lastBakeTime = Time.time;
    }

    Bounds CalculateMapBounds()
    {
        MeshRenderer[] renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        
        if (renderers.Length == 0)
        {
            Debug.LogWarning("[NavMeshBaker] No MeshRenderer found, using default bounds");
            return new Bounds(Vector3.zero, Vector3.one * 100);
        }

        Bounds bounds = renderers[0].bounds;
        foreach (MeshRenderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        bounds.Expand(2f);
        return bounds;
    }

    System.Collections.Generic.List<NavMeshBuildSource> CollectNavMeshSources()
    {
        var sources = new System.Collections.Generic.List<NavMeshBuildSource>();
        MeshFilter[] meshFilters = FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);
        
        foreach (MeshFilter meshFilter in meshFilters)
        {
            MeshCollider meshCollider = meshFilter.GetComponent<MeshCollider>();
            if (meshCollider != null)
            {
                NavMeshBuildSource source = new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Mesh,
                    sourceObject = meshCollider.sharedMesh,
                    transform = meshFilter.transform.localToWorldMatrix,
                    area = 0
                };
                sources.Add(source);
            }
        }

        return sources;
    }

    public void ClearNavMesh()
    {
        if (navMeshInstance.valid)
        {
            navMeshInstance.Remove();
        }
    }

    void OnDestroy()
    {
        ClearNavMesh();
    }

    public void OnMapGenerated()
    {
        Invoke(nameof(BakeNavMesh), 0.2f);
    }

    void OnDrawGizmosSelected()
    {
        if (navMeshData != null)
        {
            Gizmos.color = Color.cyan;
            Bounds bounds = CalculateMapBounds();
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
    }
}
