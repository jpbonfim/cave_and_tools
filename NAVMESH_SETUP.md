# Runtime NavMesh for Procedural Maps - Setup Guide

## Overview
This setup allows your procedurally generated cave map to have a NavMesh that is baked at runtime, enabling enemies to navigate the map properly.

## Components Created

### 1. **NavMeshBaker.cs**
Handles runtime NavMesh baking after your map is generated.

### 2. **ProceduralMapManager.cs**
Coordinates the entire process: Map Generation → NavMesh Baking → Enemy Spawning

## Setup Instructions

### Step 1: Add Components to MapGenerator GameObject

1. Find your MapGenerator GameObject in the scene
2. Add the following components to it:
   - **NavMeshBaker** script
   - **ProceduralMapManager** script

### Step 2: Configure NavMeshBaker

In the Inspector, configure these settings:

**NavMesh Settings:**
- Agent Radius: `0.5` (adjust based on your enemy size)
- Agent Height: `2.0` (adjust based on your enemy height)
- Max Slope: `45`
- Step Height: `0.4`

**Bake Settings:**
- Voxel Size: `3` (lower = more accurate but slower)
- Min Region Area: `2`
- Cell Size: `0.3`
- Cell Height: `0.2`

**Runtime:**
- ✅ Check "Bake On Start" if you want automatic baking
- ⬜ Uncheck "Auto Rebake" (unless you want periodic rebaking)

### Step 3: Configure ProceduralMapManager

**Settings:**
- NavMesh Bake Delay: `0.5` seconds (time to wait after map generation)
- Enemy Spawn Delay: `1.0` seconds (time to wait after NavMesh is ready)

**References:** (will auto-find if on same GameObject)
- Nav Mesh Baker: (auto-assigned)
- Enemy Spawner: (will find in scene)

### Step 4: Setup Enemy Spawner

1. Create an empty GameObject named "EnemySpawner"
2. Add the **EnemySpawner** script to it
3. Configure:
   - Enemy Prefab: (assign your enemy prefab)
   - Spawn Interval: `5` seconds
   - Max Enemies: `10`
   - Min Spawn Distance: `10`
   - Max Spawn Distance: `20`
   - Spawn Height: `5`
   - ⬜ Uncheck "Start Spawning On Awake" (ProceduralMapManager will handle this)

### Step 5: Create Enemy Prefab

1. Create an enemy GameObject with:
   - **EnemyAI** script
   - **EnemyHealth** script
   - **NavMeshAgent** component
   - **Capsule Collider** (or any collider for gravity)
   - A visual mesh (cube, capsule, or your model)
   
2. Configure the components:
   
   **NavMeshAgent:**
   - Agent Type: Humanoid (or create custom)
   - Radius: `0.5`
   - Height: `2`
   - Speed: `3.5`
   - Angular Speed: `120`
   - Acceleration: `8`
   - Stopping Distance: `2`
   - Auto Braking: ✅
   
   **EnemyAI:**
   - Detection Range: `15`
   - Attack Range: `2`
   - Attack Cooldown: `1.5`
   - Attack Damage: `10`
   - Chase Speed: `3.5`
   - Patrol Speed: `2`
   - Gravity: `-9.81`
   - Ground Layer: Everything

3. **Tag the enemy as "Enemy"**
4. Drag to Prefabs folder to create prefab
5. Delete from scene

### Step 6: Tag Your Player

Make sure your player GameObject has the tag **"Player"**

### Step 7: Verify MeshColliders

The NavMesh baking requires colliders on your map geometry. Your `MeshGenerator.cs` already adds MeshColliders, so this should be automatic.

## How It Works

### Execution Flow:
```
1. Scene Start
2. MapGenerator generates the procedural cave mesh
3. MeshGenerator adds MeshColliders to the geometry
4. ProceduralMapManager waits (0.5s)
5. NavMeshBaker collects all mesh colliders
6. NavMeshBaker bakes NavMesh at runtime
7. ProceduralMapManager waits (1s)
8. EnemySpawner starts spawning enemies
9. Enemies fall with gravity until they hit the ground
10. Enemies activate AI and start patrolling/chasing
```

## Testing

1. Run the game
2. Watch the console for messages:
   - "Iniciando bake do NavMesh..."
   - "NavMesh baked com sucesso!"
   - "Iniciando spawn de inimigos..."
   - "Inimigo spawnado em..."

3. Enemies should:
   - Spawn around the player
   - Fall to the ground
   - Start moving on NavMesh
   - Chase and attack the player

## Troubleshooting

### Problem: Enemies spawn but don't move
**Solution:** 
- Check that NavMesh baked successfully (console message)
- In Scene view, enable Gizmos and look for NavMesh visualization (blue surface)
- Make sure enemy has NavMeshAgent component

### Problem: NavMesh doesn't cover the floor
**Solution:**
- Increase Agent Radius in NavMeshBaker
- Check that floor has MeshCollider
- Adjust Voxel Size (lower = more accurate)

### Problem: Enemies fall through the floor
**Solution:**
- Make sure floor GameObject has a MeshCollider
- Check Ground Layer in EnemyAI script
- Verify Ground Check Distance is appropriate

### Problem: Console shows "NavMeshAgent not on NavMesh"
**Solution:**
- This is normal when enemies are falling
- They will automatically activate once they land on valid NavMesh
- Make sure spawn points have ground below them

## Advanced: Regenerate Map at Runtime

To regenerate the map during gameplay:

```csharp
ProceduralMapManager manager = FindObjectOfType<ProceduralMapManager>();
manager.RegenerateMap();
```

This will:
1. Stop enemy spawning
2. Destroy all enemies
3. Clear the NavMesh
4. Regenerate the map
5. Rebake NavMesh
6. Restart enemy spawning

## Performance Tips

- Lower `voxelSize` = more accurate NavMesh but slower baking
- Adjust `maxEnemies` based on your performance target
- Use `minRegionArea` to remove tiny NavMesh islands
- Disable `autoRebake` unless you're modifying the map dynamically

## Notes

- The NavMesh is baked at runtime, so there's a small delay at start
- Enemies spawn at height and fall with gravity to handle uneven terrain
- The system automatically finds the player by tag "Player"
- Enemy count is managed automatically based on `maxEnemies` setting
