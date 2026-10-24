using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Health))]
public class ExplosiveBarrel : NetworkBehaviour
{
    public float explosionRadius = 5f;
    public float explosionDamage = 50f;
    public float healOnKill = 5f;
    public GameObject explosionEffect;

    [Header("Physics Knockback")]
    public float maxKnockbackMass = 10f;
    public float explosionForce = 500f;
    public float knockbackMultiplier = 0.75f;
    public float knockbackThreshold = 1f;

    [Header("Enemies Knockback Reduction")]
    [Tooltip("Множитель откидывания бочкой для объектов с тегами people, alien, Enemy")]
    public float enemyKnockbackMultiplier = 0.1f;

    [Header("Sound")]
    public AudioClip explosionSoundclip;
    [Range(0f, 100f)] public float soundVolume = 10f;

    private bool isExploded = false;
    private Health healthScript;

    private void Awake()
    {
        healthScript = GetComponent<Health>();
    }

    private void Update()
    {
        CheckExplosion();
    }

    private void OnDisable()
    {
        CheckExplosion();
    }

    private void CheckExplosion()
    {
        if (isExploded) return;

        bool isMultiplayer = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && IsSpawned;
        if (isMultiplayer && !IsServer) return;

        if (healthScript != null && healthScript.currentHealth <= 0f)
        {
            Explode();
        }
    }

    public void Explode()
    {
        if (isExploded) return;
        isExploded = true;

        bool isMultiplayer = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && IsSpawned;

        if (!isMultiplayer || IsServer)
        {
            Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (Collider nearbyObject in colliders)
            {
                Health targetHealth = nearbyObject.GetComponentInParent<Health>();
                if (targetHealth != null && targetHealth.gameObject != gameObject)
                {
                    targetHealth.TakeDamage(explosionDamage, healOnKill);
                }

                Rigidbody rb = nearbyObject.attachedRigidbody;
                if (rb != null && !rb.isKinematic && rb.mass <= maxKnockbackMass)
                {
                    #if UNITY_6000_0_OR_NEWER
                    rb.linearVelocity = rb.linearVelocity * 0.15f;
                    #else
                    rb.velocity = rb.velocity * 0.15f;
                    #endif

                    float appliedForce = (rb.mass > knockbackThreshold) ? (explosionForce * knockbackMultiplier * rb.mass) : explosionForce;

                    if (IsTargetEnemy(nearbyObject))
                    {
                        appliedForce *= enemyKnockbackMultiplier;
                    }

                    rb.AddExplosionForce(appliedForce, transform.position, explosionRadius, 1f, ForceMode.Impulse);
                }
            }
        }

        if (isMultiplayer)
        {
            TriggerBarrelExplosionClientRpc(transform.position);
        }
        else
        {
            PlayExplosionFX(transform.position);
        }

        if (isMultiplayer && IsServer)
        {
            if (TryGetComponent<NetworkObject>(out var netObj) && netObj.IsSpawned)
            {
                netObj.Despawn(true);
                return;
            }
        }

        if (!isMultiplayer && gameObject != null)
        {
            Destroy(gameObject);
        }
    }

    private bool IsTargetEnemy(Collider col)
    {
        Transform current = col.transform;
        while (current != null)
        {
            if (current.CompareTag("people") || current.CompareTag("alien") || current.CompareTag("Enemy"))
            {
                return true;
            }
            current = current.parent;
        }
        return false;
    }

    [ClientRpc]
    private void TriggerBarrelExplosionClientRpc(Vector3 position)
    {
        PlayExplosionFX(position);
    }

    private void PlayExplosionFX(Vector3 position)
    {
        if (explosionEffect != null)
        {
            GameObject effect = Instantiate(explosionEffect, position, Quaternion.identity);
            Destroy(effect, 2f);
        }

        if (explosionSoundclip != null)
        {
            AudioSource.PlayClipAtPoint(explosionSoundclip, position, soundVolume);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}