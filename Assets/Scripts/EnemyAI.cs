using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using System.Linq;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("AI Settings")]
    public float detectionRange = 15f;
    public float attackRange = 2f;
    public float attackCooldown = 1.5f;
    public int attackDamage = 10;

    [Header("Movement")]
    public float chaseSpeed = 3.5f;
    public float patrolSpeed = 2f;
    public float rotationSpeed = 5f;

    [Header("Patrol")]
    public bool usePatrol = true;
    public float patrolRadius = 10f;
    public float patrolWaitTime = 2f;

    [Header("Advanced AI Behaviors")]
    [Tooltip("Tries to attack player from sides/back instead of front")]
    public bool useFlanking = true;
    [Tooltip("Retreats when health is low to regroup")]
    public bool useTacticalRetreat = true;
    [Tooltip("Coordinates with nearby allies to avoid clustering")]
    public bool useGroupCoordination = true;
    [Tooltip("Adds unpredictable zigzag movements while chasing")]
    public bool useUnpredictableMovement = true;

    [Header("Flanking Settings")]
    public float flankingRadius = 8f;
    public float flankingCheckInterval = 1f;
    public float preferredFlankAngle = 120f; // Degrees from front

    [Header("Tactical Retreat Settings")]
    [Range(0f, 1f)]
    public float retreatHealthThreshold = 0.3f; // 30% health
    public float retreatDistance = 10f;
    public float retreatDuration = 3f;

    [Header("Group Coordination Settings")]
    public float allyDetectionRadius = 8f;
    public float minDistanceBetweenAllies = 2f;
    public int maxAlliesInFrontArc = 2;

    [Header("Unpredictable Movement Settings")]
    public float zigzagInterval = 1f;
    public float zigzagDistance = 2f;

    [Header("Audio Settings")]
    [Tooltip("Idle sounds played randomly while enemy is alive")]
    public AudioClip[] idleSounds;
    [Tooltip("Min time between idle sounds")]
    public float minIdleSoundInterval = 5f;
    [Tooltip("Max time between idle sounds")]
    public float maxIdleSoundInterval = 15f;
    [Tooltip("Sound when enemy takes damage")]
    public AudioClip[] hurtSounds;
    [Tooltip("Sound when enemy dies")]
    public AudioClip[] deathSounds;
    [Tooltip("Sound when enemy attacks")]
    public AudioClip[] attackSounds;
    [Tooltip("Volume for all enemy sounds")]
    [Range(0f, 1f)]
    public float soundVolume = 0.7f;

    [Header("Animation Settings")]
    [Tooltip("Name of the attack animation trigger in the Animator")]
    public string attackAnimationTrigger = "Attack";
    [Tooltip("Name of the death animation trigger in the Animator")]
    public string deathAnimationTrigger = "Die";
    [Tooltip("Enable/disable attack animation")]
    public bool useAttackAnimation = true;

    private NavMeshAgent agent;
    private Transform player;
    private EnemyHealth healthComponent;
    private AudioSource audioSource;
    private Animator animator;
    private float lastAttackTime = 0f;
    private float patrolWaitTimer = 0f;
    private Vector3 patrolPoint;
    private bool isPatrolling = false;
    private float nextIdleSoundTime = 0f;
    
    // Advanced AI state
    private bool isRetreating = false;
    private float retreatTimer = 0f;
    private Vector3 retreatPosition;
    private float lastFlankingCheck = 0f;
    private Vector3 flankingTargetPosition;
    private bool hasFlankingPosition = false;
    private float lastZigzagTime = 0f;
    private int zigzagDirection = 1; // 1 or -1

    private enum EnemyState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Retreating,
        Flanking
    }

    private EnemyState currentState = EnemyState.Idle;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        healthComponent = GetComponent<EnemyHealth>();
        
        // Try to find Animator in this object or children
        animator = GetComponent<Animator>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            Debug.LogWarning($"[{gameObject.name}] Animator not found in this object or children");
        }
        
        // Get or create AudioSource component
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        // Configure AudioSource
        audioSource.spatialBlend = 1f; // 3D sound
        audioSource.minDistance = 5f;
        audioSource.maxDistance = 30f;
        audioSource.volume = soundVolume;
    }

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }

        if (usePatrol)
        {
            currentState = EnemyState.Patrol;
            SetNewPatrolPoint();
        }
        else
        {
            currentState = EnemyState.Idle;
        }
        
        // Schedule first idle sound
        ScheduleNextIdleSound();
        
        // Subscribe to damage event if possible
        if (healthComponent != null)
        {
            // We'll call PlayHurtSound from EnemyHealth.TakeDamage
        }
    }

    void Update()
    {
        if (player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // Play idle sounds periodically
        if (Time.time >= nextIdleSoundTime)
        {
            PlayIdleSound();
            ScheduleNextIdleSound();
        }

        // Update animator speed parameter
        if (animator != null)
        {
            animator.SetFloat("Speed", agent.velocity.magnitude);
        }

        // Check for tactical retreat
        if (useTacticalRetreat && ShouldRetreat() && currentState != EnemyState.Retreating)
        {
            StartRetreat();
        }

        switch (currentState)
        {
            case EnemyState.Idle:
                HandleIdle(distanceToPlayer);
                break;

            case EnemyState.Patrol:
                HandlePatrol(distanceToPlayer);
                break;

            case EnemyState.Chase:
                HandleChase(distanceToPlayer);
                break;

            case EnemyState.Attack:
                HandleAttack(distanceToPlayer);
                break;

            case EnemyState.Retreating:
                HandleRetreat(distanceToPlayer);
                break;

            case EnemyState.Flanking:
                HandleFlanking(distanceToPlayer);
                break;
        }
    }

    void HandleIdle(float distanceToPlayer)
    {
        if (distanceToPlayer <= detectionRange)
        {
            currentState = EnemyState.Chase;
            agent.speed = chaseSpeed;
        }
    }

    void HandlePatrol(float distanceToPlayer)
    {
        if (distanceToPlayer <= detectionRange)
        {
            currentState = EnemyState.Chase;
            agent.speed = chaseSpeed;
            return;
        }

        if (isPatrolling)
        {
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
            {
                isPatrolling = false;
                patrolWaitTimer = patrolWaitTime;
            }
        }
        else
        {
            patrolWaitTimer -= Time.deltaTime;
            if (patrolWaitTimer <= 0f)
            {
                SetNewPatrolPoint();
            }
        }
    }

    void HandleChase(float distanceToPlayer)
    {
        if (distanceToPlayer > detectionRange * 1.5f)
        {
            if (usePatrol)
            {
                currentState = EnemyState.Patrol;
                agent.speed = patrolSpeed;
                SetNewPatrolPoint();
            }
            else
            {
                currentState = EnemyState.Idle;
                agent.ResetPath();
            }
            return;
        }

        if (distanceToPlayer <= attackRange)
        {
            // Check group coordination before attacking
            if (useGroupCoordination && !CanAttackBasedOnGroupPosition())
            {
                // Too many allies in front, try flanking or wait
                if (useFlanking)
                {
                    currentState = EnemyState.Flanking;
                    return;
                }
            }
            else
            {
                currentState = EnemyState.Attack;
                agent.ResetPath();
                return;
            }
        }

        // Check if should switch to flanking
        if (useFlanking && Time.time > lastFlankingCheck + flankingCheckInterval)
        {
            lastFlankingCheck = Time.time;
            if (ShouldAttemptFlanking())
            {
                currentState = EnemyState.Flanking;
                CalculateFlankingPosition();
                return;
            }
        }

        // Normal chase with optional unpredictable movement
        Vector3 targetPosition = player.position;

        if (useUnpredictableMovement && Time.time > lastZigzagTime + zigzagInterval)
        {
            lastZigzagTime = Time.time;
            zigzagDirection *= -1; // Switch direction
            
            // Calculate zigzag offset
            Vector3 directionToPlayer = (player.position - transform.position).normalized;
            Vector3 rightVector = Vector3.Cross(Vector3.up, directionToPlayer);
            Vector3 zigzagOffset = rightVector * zigzagDistance * zigzagDirection;
            
            NavMeshHit hit;
            if (NavMesh.SamplePosition(player.position + zigzagOffset, out hit, zigzagDistance * 2f, NavMesh.AllAreas))
            {
                targetPosition = hit.position;
            }
        }

        agent.SetDestination(targetPosition);
    }

    void HandleAttack(float distanceToPlayer)
    {
        if (distanceToPlayer > attackRange)
        {
            currentState = EnemyState.Chase;
            agent.speed = chaseSpeed;
            return;
        }

        agent.ResetPath();
        LookAtPlayer();

        if (Time.time >= lastAttackTime + attackCooldown)
        {
            PerformAttack();
            lastAttackTime = Time.time;
        }
    }

    void PerformAttack()
    {
        // Play attack animation
        if (useAttackAnimation && animator != null && !string.IsNullOrEmpty(attackAnimationTrigger))
        {
            animator.SetTrigger(attackAnimationTrigger);
        }
        
        // Play attack sound
        PlayAttackSound();
        
        // Deal damage
        IDamageable damageable = player.GetComponent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(attackDamage);
        }
    }

    void LookAtPlayer()
    {
        Vector3 direction = (player.position - transform.position).normalized;
        direction.y = 0f;
        
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * rotationSpeed);
        }
    }

    void SetNewPatrolPoint()
    {
        Vector3 randomDirection = Random.insideUnitSphere * patrolRadius;
        randomDirection += transform.position;
        
        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, patrolRadius, NavMesh.AllAreas))
        {
            patrolPoint = hit.position;
            agent.SetDestination(patrolPoint);
            agent.speed = patrolSpeed;
            isPatrolling = true;
        }
    }

    // ========== ADVANCED AI METHODS ==========

    bool ShouldRetreat()
    {
        if (healthComponent == null) return false;
        
        float healthPercentage = (float)healthComponent.GetCurrentHealth() / healthComponent.maxHealth;
        return healthPercentage <= retreatHealthThreshold && !isRetreating;
    }

    void StartRetreat()
    {
        isRetreating = true;
        retreatTimer = retreatDuration;
        currentState = EnemyState.Retreating;
        agent.speed = chaseSpeed * 1.2f; // Move faster when retreating
        
        // Find retreat position away from player
        Vector3 directionAwayFromPlayer = (transform.position - player.position).normalized;
        Vector3 retreatTarget = transform.position + directionAwayFromPlayer * retreatDistance;
        
        NavMeshHit hit;
        if (NavMesh.SamplePosition(retreatTarget, out hit, retreatDistance, NavMesh.AllAreas))
        {
            retreatPosition = hit.position;
            agent.SetDestination(retreatPosition);
        }
    }

    void HandleRetreat(float distanceToPlayer)
    {
        retreatTimer -= Time.deltaTime;
        
        if (retreatTimer <= 0f || Vector3.Distance(transform.position, retreatPosition) < 1f)
        {
            isRetreating = false;
            currentState = EnemyState.Chase;
            agent.speed = chaseSpeed;
        }
        
        // Continue retreating if player gets too close
        if (distanceToPlayer < attackRange * 1.5f)
        {
            Vector3 directionAwayFromPlayer = (transform.position - player.position).normalized;
            Vector3 retreatTarget = transform.position + directionAwayFromPlayer * retreatDistance;
            
            NavMeshHit hit;
            if (NavMesh.SamplePosition(retreatTarget, out hit, retreatDistance, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
        }
    }

    bool CanAttackBasedOnGroupPosition()
    {
        Collider[] nearbyEnemies = Physics.OverlapSphere(transform.position, allyDetectionRadius);
        int alliesInFront = 0;
        
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        
        foreach (Collider col in nearbyEnemies)
        {
            if (col.gameObject == gameObject) continue;
            if (!col.CompareTag("Enemy")) continue;
            
            Vector3 directionToAlly = (col.transform.position - transform.position).normalized;
            float angle = Vector3.Angle(directionToPlayer, directionToAlly);
            
            // Check if ally is between me and player (in front arc)
            if (angle < 45f)
            {
                float distanceToAlly = Vector3.Distance(transform.position, col.transform.position);
                if (distanceToAlly < minDistanceBetweenAllies)
                {
                    alliesInFront++;
                }
            }
        }
        
        return alliesInFront < maxAlliesInFrontArc;
    }

    bool ShouldAttemptFlanking()
    {
        // Check if we're approaching from the front
        Vector3 directionToEnemy = (transform.position - player.position).normalized;
        Vector3 playerForward = player.forward;
        float angle = Vector3.Angle(playerForward, directionToEnemy);
        
        // If we're in front of player (within 90 degrees), try flanking
        return angle < 90f;
    }

    void CalculateFlankingPosition()
    {
        // Try to find a position at preferredFlankAngle from player's front
        Vector3 playerForward = player.forward;
        float angleOffset = Random.value > 0.5f ? preferredFlankAngle : -preferredFlankAngle;
        
        Quaternion rotation = Quaternion.Euler(0, angleOffset, 0);
        Vector3 flankDirection = rotation * playerForward;
        Vector3 flankTarget = player.position + flankDirection * flankingRadius;
        
        NavMeshHit hit;
        if (NavMesh.SamplePosition(flankTarget, out hit, flankingRadius * 2f, NavMesh.AllAreas))
        {
            flankingTargetPosition = hit.position;
            hasFlankingPosition = true;
            agent.SetDestination(flankingTargetPosition);
        }
        else
        {
            hasFlankingPosition = false;
            currentState = EnemyState.Chase; // Fallback to chase
        }
    }

    void HandleFlanking(float distanceToPlayer)
    {
        if (!hasFlankingPosition)
        {
            currentState = EnemyState.Chase;
            return;
        }
        
        // Check if reached flanking position or player moved too far
        if (Vector3.Distance(transform.position, flankingTargetPosition) < 2f || distanceToPlayer > detectionRange)
        {
            hasFlankingPosition = false;
            currentState = EnemyState.Chase;
            return;
        }
        
        // If close enough to attack from flank
        if (distanceToPlayer <= attackRange * 1.2f)
        {
            currentState = EnemyState.Attack;
            agent.ResetPath();
            return;
        }
        
        agent.SetDestination(flankingTargetPosition);
    }

    // ========== AUDIO METHODS ==========

    void ScheduleNextIdleSound()
    {
        if (idleSounds != null && idleSounds.Length > 0)
        {
            float randomInterval = Random.Range(minIdleSoundInterval, maxIdleSoundInterval);
            nextIdleSoundTime = Time.time + randomInterval;
        }
    }

    void PlayIdleSound()
    {
        if (idleSounds == null || idleSounds.Length == 0 || audioSource == null) return;
        
        AudioClip clip = idleSounds[Random.Range(0, idleSounds.Length)];
        if (clip != null)
        {
            audioSource.PlayOneShot(clip, soundVolume);
        }
    }

    public void PlayHurtSound()
    {
        if (hurtSounds == null || hurtSounds.Length == 0 || audioSource == null) return;
        
        AudioClip clip = hurtSounds[Random.Range(0, hurtSounds.Length)];
        if (clip != null)
        {
            audioSource.PlayOneShot(clip, soundVolume);
        }
    }

    public void PlayDeathSound()
    {
        if (deathSounds == null || deathSounds.Length == 0 || audioSource == null) return;
        
        AudioClip clip = deathSounds[Random.Range(0, deathSounds.Length)];
        if (clip != null)
        {
            audioSource.PlayOneShot(clip, soundVolume);
        }
    }

    void PlayAttackSound()
    {
        if (attackSounds == null || attackSounds.Length == 0 || audioSource == null) return;
        
        AudioClip clip = attackSounds[Random.Range(0, attackSounds.Length)];
        if (clip != null)
        {
            audioSource.PlayOneShot(clip, soundVolume);
        }
    }

    public void PlayDeathAnimation()
    {
        if (animator != null && !string.IsNullOrEmpty(deathAnimationTrigger))
        {
            animator.SetTrigger(deathAnimationTrigger);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (usePatrol)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transform.position, patrolRadius);
        }
        
        if (useFlanking)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, flankingRadius);
            
            if (hasFlankingPosition)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawSphere(flankingTargetPosition, 0.5f);
                Gizmos.DrawLine(transform.position, flankingTargetPosition);
            }
        }
        
        if (useGroupCoordination)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, allyDetectionRadius);
        }
    }
}
