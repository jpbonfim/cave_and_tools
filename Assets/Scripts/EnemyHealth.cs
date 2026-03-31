using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    public int maxHealth = 100;
    public float disappearDelay = 2f;
    
    [Header("Health Bar")]
    public bool showHealthBar = true;
    public HealthBar healthBar;

    private int currentHealth;

    void Awake()
    {
        currentHealth = maxHealth;
        
        if (healthBar == null)
        {
            healthBar = GetComponentInChildren<HealthBar>();
        }
    }

    void Start()
    {
        if (healthBar != null)
        {
            healthBar.SetActive(showHealthBar);
            healthBar.UpdateHealth(currentHealth, maxHealth);
        }
    }

    public void TakeDamage(int amount)
    {
        currentHealth -= amount;
        
        // Play hurt sound
        EnemyAI enemyAI = GetComponent<EnemyAI>();
        if (enemyAI != null)
        {
            enemyAI.PlayHurtSound();
        }
        
        if (healthBar != null)
        {
            healthBar.UpdateHealth(currentHealth, maxHealth);
        }
        
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        // Get EnemyAI component
        EnemyAI enemyAI = GetComponent<EnemyAI>();
        
        // Play death animation
        if (enemyAI != null)
        {
            enemyAI.PlayDeathAnimation();
            enemyAI.PlayDeathSound();
            
            // Disable AI behavior
            enemyAI.enabled = false;
        }
        
        // Disable NavMeshAgent to stop movement
        UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null)
        {
            agent.enabled = false;
        }
        
        if (healthBar != null)
        {
            healthBar.SetVisible(false);
        }
        
        // Delay destruction to let death animation and sound play
        Destroy(gameObject, disappearDelay);
    }

    public void SetHealthBarVisible(bool visible)
    {
        showHealthBar = visible;
        if (healthBar != null)
        {
            healthBar.SetActive(visible);
        }
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }
}
