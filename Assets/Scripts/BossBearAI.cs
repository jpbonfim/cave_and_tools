using UnityEngine;
using UnityEngine.AI;
using System.Collections;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class BossBearAI : MonoBehaviour
{
    [Header("General Settings")]
    public float detectionRange = 25f;
    public float rotationSpeed = 10f;
    
    [Header("Stats & Combat")]
    public float maxHealth = 500f;
    private float currentHealth;
    public int normalDamage = 20;
    public int chargeDamage = 40;
    public float attackRange = 3.5f;
    public float attackCooldown = 1.2f;

    [Header("Movement Speeds")]
    public float walkSpeed = 2f;
    public float runSpeed = 6f;
    public float chargeSpeed = 12f; 

    [Header("Special Ability: Charge")]
    public bool canCharge = true;
    public float chargeCooldown = 8f;
    public float minDistanceToCharge = 8f;
    public float chargeDuration = 2f;
    public float chargeRange = 2f;

    [Header("Phase 2: Enrage")]
    [Tooltip("Health percentage (0-1) to trigger enrage")]
    public float enrageThreshold = 0.5f; 
    public float enrageSpeedMultiplier = 1.3f;
    public float enrageDamageMultiplier = 1.5f;
    public Color enragedColor = Color.red; // Para debug ou alterar material

    // Estado interno
    private enum BossState { Idle, Chasing, Attacking, Charging, Roaring, Dead }
    private BossState currentState = BossState.Idle;

    // Referências
    private NavMeshAgent agent;
    private Animator animator;
    private Transform player;
    private PlayerResources playerResources;
    
    // Timers e Flags
    private float nextAttackTime = 0f;
    private float lastChargeTime = 0f;
    private bool isEnraged = false;
    private bool isCharging = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        // animator = GetComponent<Animator>();
        currentHealth = maxHealth;

        // Tenta achar o player automaticamente
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerResources = playerObj.GetComponent<PlayerResources>();
        }

        // Configurações iniciais do NavMesh
        agent.speed = walkSpeed;
        agent.stoppingDistance = attackRange - 0.5f;
    }

    void Update()
    {
        if (currentState == BossState.Dead || player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // Máquina de Estados Simplificada para Força Bruta
        switch (currentState)
        {
            case BossState.Idle:
                HandleIdle(distanceToPlayer);
                break;
            case BossState.Chasing:
                HandleChasing(distanceToPlayer);
                break;
            case BossState.Attacking:
                HandleAttacking(distanceToPlayer);
                break;
            case BossState.Charging:
                // A lógica do Charge é tratada na Coroutine, aqui só garantimos que ele não mude de estado
                break;
            case BossState.Roaring:
                // Travado na animação de rugido
                break;
        }

        // Atualiza animações
        // UpdateAnimator();
    }

    // --- Lógica dos Estados ---

    void HandleIdle(float distance)
    {
        if (distance <= detectionRange)
        {
            Roar(); // O boss sempre ruge ao ver o player pela primeira vez
        }
    }

    void HandleChasing(float distance)
    {
        // 1. Verifica se pode atacar
        if (distance <= attackRange)
        {
            currentState = BossState.Attacking;
            agent.isStopped = true;
            return;
        }

        // 2. Verifica se deve usar a Investida (Charge)
        if (canCharge && !isCharging && Time.time >= lastChargeTime + chargeCooldown)
        {
            if (distance >= minDistanceToCharge)
            {
                StartCoroutine(PerformCharge());
                return;
            }
        }

        // 3. Perseguição padrão
        agent.isStopped = false;
        agent.speed = isEnraged ? runSpeed * enrageSpeedMultiplier : runSpeed;
        agent.SetDestination(player.position);
    }

    void HandleAttacking(float distance)
    {
        // Olha para o player
        RotateTowardsPlayer();

        if (Time.time >= nextAttackTime)
        {
            // Executa Ataque
            // animator.SetTrigger("Attack"); // Precisa ter esse Trigger no Animator
            
            // Aplica dano (assumindo que acerta)
            // Idealmente usaria Animation Events, mas aqui faremos via distância direta
            if (distance <= attackRange + 1f && playerResources != null)
            {
                int dmg = isEnraged ? (int)(normalDamage * enrageDamageMultiplier) : normalDamage;
                playerResources.DecreaseHealth(dmg); 
                Debug.Log($"[Boss] Hit player for {dmg} damage!");
            }

            nextAttackTime = Time.time + attackCooldown;
        }

        // Se o player fugiu, volta a perseguir
        if (distance > attackRange)
        {
            currentState = BossState.Chasing;
            agent.isStopped = false;
        }
    }

    // --- Habilidades Especiais ---

    IEnumerator PerformCharge()
    {
        isCharging = true;
        currentState = BossState.Charging;
        lastChargeTime = Time.time;

        // Prepara o charge (pequeno delay ou animação de "preparar")
        // animator.SetTrigger("PrepareCharge");
        agent.isStopped = true;
        yield return new WaitForSeconds(0.5f);

        // Executa o charge
        agent.isStopped = false;
        agent.speed = chargeSpeed;
        agent.acceleration = 100f; // Aceleração explosiva
        
        float timer = 0f;
        while (timer < chargeDuration)
        {
            if (player == null) break;

            agent.SetDestination(player.position);
            
            // Verifica colisão durante o charge (atropelamento)
            if (Vector3.Distance(transform.position, player.position) < chargeRange)
            {
                if (playerResources != null)
                {
                    playerResources.DecreaseHealth(chargeDamage);
                    Debug.Log("[Boss] Charge Hit!");
                    // Efeito de empurrão/knockback poderia ser adicionado aqui
                }
                break; // Para o charge se bater
            }

            timer += Time.deltaTime;
            yield return null;
        }

        // Recuperação pós-charge
        agent.speed = runSpeed;
        agent.acceleration = 8f; // Volta ao normal
        isCharging = false;
        currentState = BossState.Chasing;
    }

    public void TakeDamage(int damage)
    {
        if (currentState == BossState.Dead) return;

        currentHealth -= damage;
        
        // Verifica fase de Fúria (Enrage)
        if (!isEnraged && currentHealth <= (maxHealth * enrageThreshold))
        {
            StartCoroutine(EnterEnrageMode());
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    IEnumerator EnterEnrageMode()
    {
        isEnraged = true;
        BossState previousState = currentState;
        currentState = BossState.Roaring;
        
        agent.isStopped = true;
        // animator.SetTrigger("Roar"); // Animação de rugido
        
        // Feedback visual (fica vermelho)
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null) rend.material.color = enragedColor;

        yield return new WaitForSeconds(2f); // Tempo do rugido

        // Aplica buffs
        attackCooldown /= 1.5f; // Ataca mais rápido
        
        currentState = previousState == BossState.Idle ? BossState.Chasing : previousState;
        agent.isStopped = false;
    }

    void Roar()
    {
        StartCoroutine(EnterEnrageMode()); // Reutiliza a lógica visual do Enrage para o primeiro rugido, ou cria uma separada
    }

    void Die()
    {
        currentState = BossState.Dead;
        agent.isStopped = true;
        // animator.SetTrigger("Die");
        GetComponent<Collider>().enabled = false; // Remove colisão
        this.enabled = false; // Desativa script
    }

    // --- Utilitários ---

    void RotateTowardsPlayer()
    {
        Vector3 direction = (player.position - transform.position).normalized;
        Quaternion lookRotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * rotationSpeed);
    }

    void UpdateAnimator()
    {
        // Passa a velocidade para o Blend Tree do Animator
        float velocity = agent.velocity.magnitude;
        animator.SetFloat("Speed", velocity);
        animator.SetBool("IsEnraged", isEnraged);
    }
    
    // Debug visual
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, minDistanceToCharge);
    }
}