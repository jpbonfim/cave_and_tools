using UnityEngine;
using System.Collections;

public class PickaxeWeapon : Weapon
{
    [Header("Pickaxe Settings")]
    public Transform origin;
    public float range = 2.5f;
    public int damage = 25;
    public LayerMask hitMask;
    public float hitSphereRadius = 0.2f;

    [Header("Animation Settings")]
    public bool useAnimation = false;
    public string attackTrigger = "Attack";
    public float hitDetectionDelay = 0.2f;
    
    [Header("Audio Settings")]
    public AudioSource audioSource;
    public AudioClip swingSound;
    public AudioClip hitSound;
    [Range(0f, 1f)] public float swingVolume = 0.7f;
    [Range(0f, 1f)] public float hitVolume = 0.8f;
    
    private Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
        
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
        }
    }

    void Reset()
    {
        cooldown = 0.6f;
        hitDetectionDelay = 0.2f;
        swingVolume = 0.7f;
        hitVolume = 0.8f;
    }

    public override void Use()
    {
        if (!CanUse()) return;
        
        MarkUsed();

        if (origin == null)
        {
            Debug.LogError("[PickaxeWeapon] Attack origin not configured!");
            return;
        }

        PlaySwingSound();

        if (useAnimation && animator != null)
        {
            animator.SetTrigger(attackTrigger);
        }

        StartCoroutine(DelayedHitDetection());
    }

    IEnumerator DelayedHitDetection()
    {
        yield return new WaitForSeconds(hitDetectionDelay);

        RaycastHit hit;
        Vector3 direction = origin.forward;
        
        if (Physics.SphereCast(origin.position, hitSphereRadius, direction, out hit, range, hitMask, QueryTriggerInteraction.Ignore))
        {
            IDamageable damageable = hit.collider.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(damage);
                PlayHitSound();
            }
        }
    }

    void PlaySwingSound()
    {
        if (audioSource != null && swingSound != null)
        {
            audioSource.PlayOneShot(swingSound, swingVolume);
        }
    }

    void PlayHitSound()
    {
        if (audioSource != null && hitSound != null)
        {
            audioSource.PlayOneShot(hitSound, hitVolume);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (origin == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(origin.position, origin.position + origin.forward * range);
        Gizmos.DrawWireSphere(origin.position + origin.forward * range, hitSphereRadius);
    }
}
