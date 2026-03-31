using UnityEngine;
using UnityEngine.InputSystem;

public class HealthBarManager : MonoBehaviour
{
    [Header("Global Settings")]
    public bool showAllHealthBars = true;
    public Key toggleKey = Key.H;

    [Header("Debug")]
    public bool showDebugInfo = false;

    private Keyboard keyboard;

    void Start()
    {
        keyboard = Keyboard.current;
    }

    void Update()
    {
        if (keyboard != null && keyboard[toggleKey].wasPressedThisFrame)
        {
            ToggleAllHealthBars();
        }
    }

    public void ToggleAllHealthBars()
    {
        showAllHealthBars = !showAllHealthBars;
        ApplyToAllEnemies();
        
        if (showDebugInfo)
        {
            Debug.Log($"[HealthBarManager] Health bars: {(showAllHealthBars ? "ON" : "OFF")}");
        }
    }

    public void SetAllHealthBarsVisible(bool visible)
    {
        showAllHealthBars = visible;
        ApplyToAllEnemies();
    }

    void ApplyToAllEnemies()
    {
        EnemyHealth[] enemies = FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None);
        
        foreach (EnemyHealth enemy in enemies)
        {
            enemy.SetHealthBarVisible(showAllHealthBars);
        }

        if (showDebugInfo)
        {
            Debug.Log($"[HealthBarManager] Applied to {enemies.Length} enemies");
        }
    }

    public void OnEnemySpawned(GameObject enemy)
    {
        EnemyHealth enemyHealth = enemy.GetComponent<EnemyHealth>();
        if (enemyHealth != null)
        {
            enemyHealth.SetHealthBarVisible(showAllHealthBars);
        }
    }
}
