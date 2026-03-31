using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    [Header("Player Setup")]
    public GameObject playerPrefab;
    public float playerSpawnHeight = -3.0f;
    
    [Header("Goal Seetup")]
    public GameObject goalPrefab;
    public float goalSpawnHeight;

    private GameObject spawnedPlayer;
    private GameObject spawnedGoal;

    public void SpawnPlayer(Vector3 spawnPosition)
    {
        spawnPosition.y = playerSpawnHeight;

        if (playerPrefab != null)
        {
            spawnedPlayer = Instantiate(playerPrefab, spawnPosition, Quaternion.identity);
        }
        else
        {
            GameObject existingPlayer = GameObject.FindGameObjectWithTag("Player");
            if (existingPlayer != null)
            {
                existingPlayer.transform.position = spawnPosition;
                spawnedPlayer = existingPlayer;
            }
            else
            {
                Debug.LogError("[PlayerSpawner] No player prefab assigned and no GameObject with 'Player' tag found!");
            }
        }
    }

    public void RespawnPlayer(Vector3 position)
    {
        if (spawnedPlayer != null)
        {
            CharacterController controller = spawnedPlayer.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
                spawnedPlayer.transform.position = position;
                controller.enabled = true;
            }
            else
            {
                spawnedPlayer.transform.position = position;
            }
        }
    }

    public void SpawnGoal(Vector3 spawnPosition)
    {
        if (SettingsManager.Instance.GetStage() > 3) return;
        
        spawnPosition.y = goalSpawnHeight;
        spawnedPlayer = Instantiate(goalPrefab, spawnPosition, Quaternion.identity);
    }

    public GameObject GetPlayer()
    {
        return spawnedPlayer;
    }
}
