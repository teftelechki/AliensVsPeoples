using UnityEngine;
using Unity.Netcode;

public class ThrownGrenade : NetworkBehaviour
{
    public float fuseTime = 3f;
    public float explosionRadius = 6f;
    public float explosionDamage = 80f;
    public float healOnKill = 3f;
    public GameObject explosionEffect;

    [Header("Physics Knockback")]
    public float maxKnockbackMass = 10f;
    public float explosionForce = 400f;
    public float knockbackMultiplier = 0.75f;
    public float knockbackThreshold = 1f;

    [Header("Enemies Knockback Reduction")]
    [Tooltip("Множитель откидывания взрывом для объектов с тегами people, alien, Enemy")]
    public float enemyKnockbackMultiplier = 0.1f;

    [Header("Sound")]
    public AudioClip explosionSoundclip;
    [Range(0f, 25f)] public float soundVolume = 7f;

    private bool hasExploded = false;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (IsServer)
        {
            Invoke(nameof(ExplodeServer), fuseTime);
        }
    }

    private void Start()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening || !IsSpawned)
        {
            Invoke(nameof(ExplodeServer), fuseTime);
        }
    }

    private void ExplodeServer()
    {
        if (hasExploded) return;
        hasExploded = true;

        bool isMultiplayer = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && IsSpawned;

        if (!isMultiplayer || IsServer)
        {
            Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (Collider hit in colliders)
            {
                Health health = hit.GetComponentInParent<Health>();
                if (health != null)
                {
                    health.TakeDamage(explosionDamage, healOnKill);
                }

                Rigidbody rb = hit.attachedRigidbody;
                if (rb != null && !rb.isKinematic && rb.mass <= maxKnockbackMass)
                {
                    #if UNITY_6000_0_OR_NEWER
                    rb.linearVelocity = rb.linearVelocity * 0.15f;
                    #else
                    rb.velocity = rb.velocity * 0.15f;
                    #endif

                    float appliedForce = (rb.mass > knockbackThreshold) ? (explosionForce * knockbackMultiplier * rb.mass) : explosionForce;

                    if (IsTargetEnemy(hit))
                    {
                        appliedForce *= enemyKnockbackMultiplier;
                    }

                    rb.AddExplosionForce(appliedForce, transform.position, explosionRadius, 1f, ForceMode.Impulse);
                }
            }
        }

        if (isMultiplayer)
        {
            TriggerExplosionClientRpc(transform.position);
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

        Destroy(gameObject);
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
    private void TriggerExplosionClientRpc(Vector3 position)
    {
        PlayExplosionFX(position);
    }

    private void PlayExplosionFX(Vector3 position)
    {
        if (explosionEffect != null)
        {
            GameObject fx = Instantiate(explosionEffect, position, Quaternion.identity);
            Destroy(fx, 2f);
        }

        if (explosionSoundclip != null)
        {
            GameObject soundObj = new GameObject("GrenadeExplosionSound");
            soundObj.transform.position = position;

            AudioSource source = soundObj.AddComponent<AudioSource>();
            source.clip = explosionSoundclip;
            source.volume = soundVolume;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = 50f;
            source.Play();

            Destroy(soundObj, explosionSoundclip.length);
        }
    }
}