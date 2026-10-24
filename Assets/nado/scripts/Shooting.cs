using UnityEngine;
using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class Shooting : NetworkBehaviour
{
    public enum SoundPlayTime
    {
        OnStartPreparing,
        OnActualShot
    }

    [System.Serializable]
    public struct RecoilStep
    {
        public float horizontal;
        public float vertical;
    }

    [Header("Settings")]
    public float normalRange = 100f;
    public float adsRange = 400f;
    [HideInInspector] public float range;
    public float damage = 1f;
    public Camera playerCamera;
    public LayerMask hitLayers;

    [Header("Shoot Through / Wallbang Settings")]
    [Tooltip("Слои объектов, которые можно прострелить насквозь (пуля оставляет декаль/эффект, но летит дальше)")]
    public LayerMask shootThroughLayers;
    [Tooltip("Максимальное количество прострелов сквозь объекты за один выстрел")]
    public int maxPenetrations = 3;

    [Header("Physics Knockback")]
    public float maxKnockbackMass = 50f; 
    public float knockbackForce = 10f;   
    public float knockbackMultiplier = 0.75f; 
    public float knockbackThreshold = 2f; 
    public float hitComboResetTime = 0.5f; 
    private Rigidbody lastHitRigidbody = null;
    public float accumulatedKnockbackMass = 0f;
    
    [Header("Enemies Knockback Reduction")]
    [Tooltip("Множитель откидывания для объектов с тегами people, alien, Enemy")]
    public float enemyKnockbackMultiplier = 0.1f;

    private int consecutiveHits = 0;
    private float lastHitTime = 0f;

    [Header("Weapon Type")]
    public bool isKnife = false;

    [Header("Economy / Reward")]
    public int killReward = 10;

    [Header("Gun Behavior")]
    public float fireRate = 0.06f;
    private float nextFireTime = 0f;

    [Header("Pre-Shot Delay")]
    public float preShotDelay = 0f;
    private bool isPreparingShot = false;

    [Header("Ammo Settings")]
    public int maxAmmo = 30;
    private int currentAmmo;
    public float reloadTime = 2f;
    private bool isReloading = false;
    private Coroutine reloadCoroutine;

    [Header("Recoil / Spray Settings")]
    public RigidbodyPlayer playerScript;
    public float recoilMultiplier = 1f;
    public float adsRecoilMultiplier = 0.5f;

    public RecoilStep[] recoilPattern = new RecoilStep[]
    {
        new RecoilStep { horizontal =  0.02f, vertical = 0.9f },
        new RecoilStep { horizontal = -0.03f, vertical = 0.95f },
        new RecoilStep { horizontal =  0.04f, vertical = 0.9f },
        new RecoilStep { horizontal = -0.05f, vertical = 0.85f },
        new RecoilStep { horizontal =  0.03f, vertical = 0.8f },
        new RecoilStep { horizontal = -0.04f, vertical = 0.75f },
        new RecoilStep { horizontal =  0.05f, vertical = 0.6f },
        new RecoilStep { horizontal = -0.06f, vertical = 0.5f },
        new RecoilStep { horizontal =  0.02f, vertical = 0.3f },
        new RecoilStep { horizontal = -0.4f,  vertical = 0.1f },
        new RecoilStep { horizontal = -0.5f,  vertical = 0.05f },
        new RecoilStep { horizontal = -0.55f, vertical = 0.0f },
        new RecoilStep { horizontal = -0.5f,  vertical = -0.05f },
        new RecoilStep { horizontal = -0.45f, vertical = 0.05f },
        new RecoilStep { horizontal = -0.4f,  vertical = 0.0f },
        new RecoilStep { horizontal = -0.35f, vertical = -0.05f },
        new RecoilStep { horizontal = -0.2f,  vertical = 0.05f },
        new RecoilStep { horizontal = -0.1f,  vertical = 0.0f },
        new RecoilStep { horizontal =  0.4f,  vertical = 0.05f },
        new RecoilStep { horizontal =  0.5f,  vertical = -0.05f },
        new RecoilStep { horizontal =  0.55f, vertical = 0.0f },
        new RecoilStep { horizontal =  0.5f,  vertical = 0.05f },
        new RecoilStep { horizontal =  0.45f, vertical = -0.05f },
        new RecoilStep { horizontal =  0.4f,  vertical = 0.0f },
        new RecoilStep { horizontal =  0.35f, vertical = 0.05f },
        new RecoilStep { horizontal =  0.25f, vertical = -0.05f },
        new RecoilStep { horizontal =  0.15f, vertical = 0.0f },
        new RecoilStep { horizontal = -0.3f,  vertical = 0.0f },
        new RecoilStep { horizontal = -0.4f,  vertical = 0.0f },
        new RecoilStep { horizontal = -0.45f, vertical = 0.0f }
    };

    public float spreadRandomness = 0.05f;
    public bool loopLastPatternStep = true;
    private int shotIndex = 0;

    [Header("ADS (Aim Down Sights)")]
    public float normalFOV = 60f;
    public float adsFOV = 40f;
    public float adsSpeed = 12f;
    public float adsSensitivityMultiplier = 0.5f;
    private bool isAiming = false;

    [Header("Mobile Fire Control")]
    private bool isMobileFiring = false;

    [Header("UI")]
    public RectTransform crosshairUI;
    public TextMeshProUGUI ammoText;

    [Header("Effects")]
    public GameObject impactEffect;

    [Header("Animator")]
    public Animator gunAnimator; 
    public string FireAnimationName;
    public string IdleAnimationStateName = "Idle"; 

    [Header("Sound")]
    public AudioSource audioSource;
    public AudioClip soundclip;
    public SoundPlayTime soundTriggerTime = SoundPlayTime.OnActualShot;

    private NetworkObject playerNetObj;

    void Awake()
    {
        FindBaseReferences();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        FindBaseReferences();
        
        if (IsLocalOwner())
        {
            StartCoroutine(BindUIRoutine());
        }
    }

    void Start()
    {
        // Если класс контент-мейкера, добавляем +35 к урону
        if (GameManager.Instance != null && GameManager.Instance.chosenClass.ToLower() == "contentmaker")
        {
            damage += 35f;
        }

        range = normalRange;
        currentAmmo = maxAmmo;
        
        FindBaseReferences();

        if (IsLocalOwner())
        {
            StartCoroutine(BindUIRoutine());
        }
        
        UpdateAmmoUI();
    }

    public bool IsLocalOwner()
    {
        if (NetUtil.IsOffline) return true;

        if (playerNetObj == null)
        {
            playerNetObj = GetComponentInParent<NetworkObject>();
        }

        if (playerNetObj == null || !playerNetObj.IsSpawned) return false;
        
        return playerNetObj.IsOwner;
    }

    void FindBaseReferences()
    {
        if (transform != null && transform.root != null)
        {
            if (playerNetObj == null) playerNetObj = GetComponentInParent<NetworkObject>();
            if (playerCamera == null) playerCamera = transform.root.GetComponentInChildren<Camera>(true);
            if (playerScript == null) playerScript = transform.root.GetComponent<RigidbodyPlayer>();
        }

        if (playerCamera == null && Camera.main != null) playerCamera = Camera.main;

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        }

        if (gunAnimator == null)
        {
            gunAnimator = GetComponent<Animator>();
            if (gunAnimator == null) gunAnimator = GetComponentInChildren<Animator>();
        }
    }

    IEnumerator BindUIRoutine()
    {
        while (ammoText == null || crosshairUI == null)
        {
            if (PlayerHUD.LocalInstance != null)
            {
                if (ammoText == null) ammoText = PlayerHUD.LocalInstance.ammoText;
                if (crosshairUI == null) crosshairUI = PlayerHUD.LocalInstance.crosshairUI;
            }
            yield return null;
        }
        
        UpdateAmmoUI();
    }

    void OnDisable()
    {
        CancelReload();
        isPreparingShot = false;
        isMobileFiring = false;
    }

    void Update()
    {
        bool local = IsLocalOwner();
        if (!local) return;

        bool isMobileMode = Application.isMobilePlatform || (playerScript != null && playerScript.mobileUI != null && playerScript.mobileUI.gameObject.activeInHierarchy);

        if (isReloading)
        {
            isAiming = false;
        }
        else if (!isMobileMode)
        {
            isAiming = Input.GetButton("Fire2");
        }

        HandleADS();

        if (isReloading || isPreparingShot) return;

        if (!isKnife && Input.GetKeyDown(KeyCode.R) && currentAmmo < maxAmmo)
        {
            StartReloadFromButton();
            return;
        }

        bool canFire = isMobileFiring;

        if (!isMobileMode)
        {
            bool mouseFire = Input.GetButton("Fire1");
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                mouseFire = false;
            }
            canFire = canFire || mouseFire;
        }

        if (canFire && Time.time >= nextFireTime)
        {
            if (isKnife || currentAmmo > 0)
            {
                nextFireTime = Time.time + fireRate;
                
                if (preShotDelay > 0f)
                {
                    StartCoroutine(DelayedShoot());
                }
                else
                {
                    Shoot();
                }
            }
        }

        if (!canFire && !isPreparingShot)
        {
            shotIndex = 0;
        }
    }

    public void StartReloadFromButton()
    {
        if (!IsLocalOwner()) return;
        if (isKnife) return;

        if (!isReloading && currentAmmo < maxAmmo)
        {
            if (isPreparingShot) return;
            
            if (!NetUtil.IsOffline && IsSpawned && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                ReloadServerRpc();
            }

            reloadCoroutine = StartCoroutine(Reload());
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ReloadServerRpc()
    {
        ReloadClientRpc();
    }

    [ClientRpc]
    private void ReloadClientRpc()
    {
        if (!IsLocalOwner())
        {
            if (gunAnimator != null)
            {
                gunAnimator.SetTrigger("Reload");
            }
        }
    }

    public void SetMobileFiring(bool firing) => isMobileFiring = firing;
    public void ToggleMobileADS() => isAiming = !isAiming;

    void HandleADS()
    {
        range = isAiming ? adsRange : normalRange;

        if (playerCamera != null)
        {
            float targetFOV = isAiming ? adsFOV : normalFOV;
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, adsSpeed * Time.deltaTime);
        }

        if (playerScript != null)
            playerScript.currentSensitivityMultiplier = isAiming ? adsSensitivityMultiplier : 1f;

        if (crosshairUI != null)
        {
            float targetScale = isAiming ? 0.6f : 1f;
            crosshairUI.localScale = Vector3.Lerp(crosshairUI.localScale, new Vector3(targetScale, targetScale, 1f), adsSpeed * Time.deltaTime);
        }
    }

    IEnumerator Reload()
    {
        isReloading = true;
        isAiming = false;
        shotIndex = 0;
        if (ammoText != null) ammoText.text = "R";

        if (gunAnimator != null)
        {
            gunAnimator.SetTrigger("Reload");
        }

        yield return new WaitForSeconds(reloadTime);

        currentAmmo = maxAmmo;
        isReloading = false;
        reloadCoroutine = null;
        UpdateAmmoUI();
    }

    public void CancelReload()
    {
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }

        if (isReloading)
        {
            isReloading = false;
            if (ammoText != null) UpdateAmmoUI();
        }

        if (gunAnimator != null)
        {
            gunAnimator.ResetTrigger("Reload");
            gunAnimator.Play(IdleAnimationStateName, 0, 0f);
        }
    }

    IEnumerator DelayedShoot()
    {
        isPreparingShot = true;

        PlayShootVisuals();

        if (soundTriggerTime == SoundPlayTime.OnStartPreparing)
        {
            PlaySound();
        }

        yield return new WaitForSeconds(preShotDelay);

        if (!isReloading)
        {
            ExecuteShotLogic();
        }

        if (soundTriggerTime == SoundPlayTime.OnActualShot)
        {
            PlaySound();
        }

        isPreparingShot = false;
    }

    void Shoot()
    {
        PlayShootVisuals();
        ExecuteShotLogic();

        if (soundTriggerTime == SoundPlayTime.OnActualShot)
        {
            PlaySound();
        }
    }

    void PlayShootVisuals()
    {
        if (gunAnimator != null && !string.IsNullOrEmpty(FireAnimationName))
        {
            gunAnimator.Play(FireAnimationName, 0, 0f);
        }

        if (!NetUtil.IsOffline && IsSpawned && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            ShootServerRpc();
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ShootServerRpc()
    {
        ShootClientRpc();
    }

    [ClientRpc]
    private void ShootClientRpc()
    {
        if (!IsLocalOwner())
        {
            if (gunAnimator != null && !string.IsNullOrEmpty(FireAnimationName))
            {
                gunAnimator.Play(FireAnimationName, 0, 0f);
            }
            PlaySound();
        }
    }

    void ExecuteShotLogic()
    {
        if (!isKnife)
        {
            currentAmmo--;
        }
        UpdateAmmoUI();

        ApplyCameraRecoil();

        if (playerCamera == null) return;

        Ray ray;
        if (crosshairUI != null)
        {
            ray = playerCamera.ScreenPointToRay(crosshairUI.position);
        }
        else
        {
            ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        }

        // Логика прострелов (Wallbang) с использованием RaycastAll
        RaycastHit[] hits = Physics.RaycastAll(ray, range, hitLayers);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        int penetrationsCount = 0;

        foreach (RaycastHit hit in hits)
        {
            // Наносим урон, отбрасываем и спавним декали для каждого объекта на пути пули
            ProcessHit(hit, ref ray, ref penetrationsCount);

            // Проверяем, принадлежит ли объект к слою прострела
            bool isShootThrough = ((1 << hit.collider.gameObject.layer) & shootThroughLayers) != 0;

            if (isShootThrough)
            {
                penetrationsCount++;
                if (penetrationsCount >= maxPenetrations)
                {
                    break; // Прекращаем полет пули после исчерпания лимита прострелов
                }
            }
            else
            {
                break; // Если попали в непростреливаемый объект — пуля останавливается окончательно
            }
        }
    }

    void ProcessHit(RaycastHit hit, ref Ray ray, ref int penetrationsCount)
    {
        Health targetHealth = hit.transform.GetComponentInParent<Health>();
        if (targetHealth != null)
        {
            ApplyDamageToTarget(targetHealth, hit.collider, damage);
        }

        Rigidbody rb = hit.collider.attachedRigidbody;
        if (rb != null && !rb.isKinematic)
        {
            if (rb != lastHitRigidbody || (Time.time - lastHitTime > hitComboResetTime))
            {
                lastHitRigidbody = rb;
                accumulatedKnockbackMass = maxKnockbackMass; 
            }
            else
            {
                accumulatedKnockbackMass += accumulatedKnockbackMass * 0.15f;
            }

            lastHitTime = Time.time;

            if (rb.mass <= accumulatedKnockbackMass)
            {
                float baseForce = (rb.mass > knockbackThreshold) ? (knockbackForce * knockbackMultiplier) : knockbackForce;
                float hitMultiplier = accumulatedKnockbackMass / maxKnockbackMass;
                float appliedForce = baseForce * hitMultiplier;

                if (IsTargetEnemy(hit.collider))
                {
                    appliedForce *= enemyKnockbackMultiplier;
                }

                Vector3 finalForce = ray.direction * appliedForce;

                bool isOnline = !NetUtil.IsOffline && IsSpawned && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
                NetworkObject targetNetObj = rb.GetComponent<NetworkObject>();

                if (isOnline && targetNetObj != null && targetNetObj.IsSpawned)
                {
                    ApplyKnockbackServerRpc(targetNetObj, finalForce, hit.point);
                }
                else
                {
                    ApplyKnockbackWithVelocityDampening(rb, finalForce, hit.point);
                }
            }
        }

        // Декали и эффекты будут создаваться для каждого простреленного объекта
        if (DecalSpawner.Instance != null)
        {
            DecalSpawner.Instance.SpawnDecal(hit);
        }

        if (impactEffect != null) 
        {
            Destroy(Instantiate(impactEffect, hit.point, Quaternion.LookRotation(hit.normal)), 2f);
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void ApplyKnockbackServerRpc(NetworkObjectReference targetRef, Vector3 force, Vector3 hitPoint)
    {
        if (targetRef.TryGet(out NetworkObject targetNetObj))
        {
            Rigidbody rb = targetNetObj.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                ApplyKnockbackWithVelocityDampening(rb, force, hitPoint);
            }
        }
    }

    private void ApplyKnockbackWithVelocityDampening(Rigidbody rb, Vector3 force, Vector3 hitPoint)
    {
        if (Time.time - lastHitTime > hitComboResetTime)
        {
            consecutiveHits = 0;
        }

        consecutiveHits++;
        lastHitTime = Time.time;

        float retainedVelocityPercent = Mathf.Clamp(consecutiveHits * 0.01f, 0.01f, 0.30f);

        #if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = rb.linearVelocity * retainedVelocityPercent;
        #else
        rb.velocity = rb.velocity * retainedVelocityPercent;
        #endif

        rb.AddForceAtPosition(force, hitPoint, ForceMode.Impulse);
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

    private void ApplyDamageToTarget(Health targetHealth, Collider hitCollider, float damageAmount)
    {
        bool isHeadshot = (targetHealth.isBoss && targetHealth.headCollider != null && hitCollider == targetHealth.headCollider);
        NetworkObject targetNetObj = targetHealth.GetComponentInParent<NetworkObject>();

        bool isOnline = !NetUtil.IsOffline && IsSpawned && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

        if (isOnline)
        {
            if (targetNetObj != null && targetNetObj.IsSpawned)
            {
                DealDamageServerRpc(targetNetObj, damageAmount, isHeadshot);
            }
        }
        else
        {
            ApplyLocalDamage(targetHealth, hitCollider, damageAmount, isHeadshot);
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void DealDamageServerRpc(NetworkObjectReference targetRef, float damageAmount, bool isHeadshot)
    {
        if (targetRef.TryGet(out NetworkObject targetNetObj))
        {
            Health targetHealth = targetNetObj.GetComponentInChildren<Health>();
            if (targetHealth != null)
            {
                bool wasAlive = targetHealth.currentHealth > 0;

                if (isHeadshot)
                {
                    targetHealth.TakeHeadshot(targetHealth.headshotDamage + damageAmount);
                }
                else
                {
                    targetHealth.TakeDamage(damageAmount);
                }

                if (wasAlive && targetHealth.currentHealth <= 0)
                {
                    GiveKillRewardClientRpc();
                }
            }
        }
    }

    private void ApplyLocalDamage(Health targetHealth, Collider hitCollider, float damageAmount, bool isHeadshot)
    {
        bool wasAlive = targetHealth.currentHealth > 0;
        bool wasHeadshotApplied = false;

        if (isHeadshot)
        {
            wasHeadshotApplied = targetHealth.CheckAndApplyHeadshot(hitCollider, damageAmount);
        }

        if (!wasHeadshotApplied)
        {
            targetHealth.TakeDamage(damageAmount);
        }

        if (wasAlive && targetHealth.currentHealth <= 0)
        {
            GiveKillReward();
        }
    }

    [ClientRpc]
    private void GiveKillRewardClientRpc()
    {
        if (IsLocalOwner())
        {
            GiveKillReward();
        }
    }

    void GiveKillReward()
    {
        if (CoinManager.Instance != null && killReward > 0)
        {
            CoinManager.Instance.AddCoins(killReward);
        }
    }

    void ApplyCameraRecoil()
    {
        if (recoilPattern == null || recoilPattern.Length == 0) return;

        int currentIndex = shotIndex;
        if (currentIndex >= recoilPattern.Length)
        {
            currentIndex = loopLastPatternStep ? recoilPattern.Length - 1 : (currentIndex % recoilPattern.Length);
        }

        RecoilStep step = recoilPattern[currentIndex];
        float mult = isAiming ? recoilMultiplier * adsRecoilMultiplier : recoilMultiplier;

        float randomX = Random.Range(-spreadRandomness, spreadRandomness);
        float randomY = Random.Range(-spreadRandomness, spreadRandomness);

        float finalRecoilX = (step.horizontal + randomX) * mult;
        float finalRecoilY = (step.vertical + randomY) * mult;

        if (playerScript != null) 
        {
            playerScript.ApplyRecoil(finalRecoilY, finalRecoilX);
        }

        shotIndex++;
    }

    void UpdateAmmoUI()
    {
        if (ammoText == null) return;

        if (isKnife)
        {
            ammoText.text = "Knife";
        }
        else
        {
            ammoText.text = (currentAmmo > 0) ? currentAmmo.ToString() : "R";
        }
    }

    public void PlaySound()
    {
        if (audioSource != null && soundclip != null)
        {
            audioSource.PlayOneShot(soundclip);
        }
    }
}