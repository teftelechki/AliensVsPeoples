using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using Unity.Netcode;

public class WeaponManager : NetworkBehaviour
{
    private GameObject activeGun;    

    [Header("Grenade Slot (Slot 2)")]
    public GameObject grenadeModelInHand; 
    public int grenadeCount = 0;      
    public TextMeshProUGUI grenadeText;  
    public GameObject thrownGrenadePrefab; 
    public Transform throwPoint;          
    public float throwForce = 15f;

    [Header("Medkit Slot (Slot 3)")]
    public GameObject medkitModelInHand;  
    public int medkitCount = 0;          
    public TextMeshProUGUI medkitText;    
    public float medkitHealAmount = 5f;  

    [Header("Wing Slot (Slot 4)")]
    public GameObject wingModelInHand;    
    public int wingCount = 0;             
    public TextMeshProUGUI wingText;      
    public float wingJumpForce = 7f;      

    private int activeSlot = 1; // 1 — Оружие, 2 — Граната, 3 — Аптечка, 4 — Крыло

    void Awake()
    {
        if (throwPoint == null)
        {
            GameObject tp = new GameObject("AutoThrowPoint");
            tp.transform.SetParent(transform);
            tp.transform.localPosition = new Vector3(0f, 1f, 1.5f);
            throwPoint = tp.transform;
        }
    }

    void Start()
    {
        if (GameManager.Instance != null && GameManager.Instance.chosenClass.ToLower() == "contentmaker")
        {
            grenadeCount += 99;
            medkitCount += 99;
            wingCount += 99;
            UpdateUI();
        }

        FindReferences();
        UpdateUI();

        if (IsOwner || NetUtil.IsOffline)
        {
            if (PlayerHUD.LocalInstance != null)
            {
                PlayerHUD.LocalInstance.BindWeaponManagerButtons(this);
            }
        }
    }

    void FindReferences()
    {
        if (PlayerHUD.LocalInstance != null)
        {
            if (grenadeText == null) grenadeText = PlayerHUD.LocalInstance.grenadeText;
            if (medkitText == null) medkitText = PlayerHUD.LocalInstance.medkitText;
            if (wingText == null) wingText = PlayerHUD.LocalInstance.wingText;
        }
    }

    public void InitGun(GameObject gun)
    {
        activeGun = gun;
        ApplySlotVisuals(1);
        UpdateUI();

        if (IsOwner || NetUtil.IsOffline)
        {
            if (activeGun != null)
            {
                Shooting shooting = activeGun.GetComponent<Shooting>();
                if (shooting != null && PlayerHUD.LocalInstance != null)
                {
                    PlayerHUD.LocalInstance.BindShootingButtons(shooting);
                }
            }
        }
    }

    void Update()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && !IsOwner) return;

        if (Input.GetKeyDown(KeyCode.Alpha1)) SwitchSlot(1);
        if (Input.GetKeyDown(KeyCode.Alpha2) && grenadeCount > 0) SwitchSlot(2);
        if (Input.GetKeyDown(KeyCode.Alpha3) && medkitCount > 0) SwitchSlot(3);
        if (Input.GetKeyDown(KeyCode.Alpha4) && wingCount > 0) SwitchSlot(4);

        bool isMobile = Application.isMobilePlatform;
        RigidbodyPlayer playerScript = GetComponent<RigidbodyPlayer>();
        if (playerScript != null && playerScript.mobileUI != null)
        {
            if (playerScript.mobileUI.gameObject.activeInHierarchy)
            {
                isMobile = true;
            }
        }

        if (!isMobile && Input.GetButtonDown("Fire1"))
        {
            if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
            {
                UseActiveItem();
            }
        }
    }

    public void UseActiveItem()
    {
        if (activeSlot == 2 && grenadeCount > 0)
        {
            ThrowGrenade();
        }
        else if (activeSlot == 3 && medkitCount > 0)
        {
            UseMedkitFromHand();
        }
        else if (activeSlot == 4 && wingCount > 0)
        {
            UseWingFromHand();
        }
    }

    public void SelectSlot(int slot)
    {
        if (slot == 2 && grenadeCount <= 0) return;
        if (slot == 3 && medkitCount <= 0) return;
        if (slot == 4 && wingCount <= 0) return;
        SwitchSlot(slot);
    }

    void SwitchSlot(int slot)
    {
        if (activeSlot == 1 && activeGun != null)
        {
            Shooting shootingScript = activeGun.GetComponent<Shooting>();
            if (shootingScript != null)
            {
                shootingScript.CancelReload();
            }
        }

        if (NetUtil.IsOffline)
        {
            ApplySlotVisuals(slot);
        }
        else
        {
            ChangeSlotServerRpc(slot);
        }
    }

    [ServerRpc]
    private void ChangeSlotServerRpc(int slot)
    {
        ChangeSlotClientRpc(slot);
    }

    [ClientRpc]
    private void ChangeSlotClientRpc(int slot)
    {
        ApplySlotVisuals(slot);
    }

    private void ApplySlotVisuals(int slot)
    {
        activeSlot = slot;

        if (grenadeModelInHand != null) grenadeModelInHand.SetActive(false);
        if (medkitModelInHand != null) medkitModelInHand.SetActive(false);
        if (wingModelInHand != null) wingModelInHand.SetActive(false);

        if (activeGun != null)
        {
            bool isGunActive = (activeSlot == 1);
            activeGun.SetActive(isGunActive);
            
            var shooting = activeGun.GetComponent<Shooting>();
            if (shooting != null) shooting.enabled = isGunActive;
        }

        if (activeSlot == 2 && grenadeModelInHand != null) grenadeModelInHand.SetActive(true);
        else if (activeSlot == 3 && medkitModelInHand != null) medkitModelInHand.SetActive(true);
        else if (activeSlot == 4 && wingModelInHand != null) wingModelInHand.SetActive(true);
    }

    [ServerRpc]
    public void AddItemServerRpc(int itemTypeInt)
    {
        if (itemTypeInt == 0) AddGrenade();
        else if (itemTypeInt == 1) AddMedkit();
        else if (itemTypeInt == 2) AddWing();

        ulong ownerId = 0;
        if (TryGetComponent<NetworkObject>(out var netObj))
        {
            ownerId = netObj.OwnerClientId;
        }

        AddItemClientRpc(itemTypeInt, ownerId);
    }

    [ClientRpc]
    private void AddItemClientRpc(int itemTypeInt, ulong ownerClientId)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening || NetworkManager.Singleton.LocalClientId == ownerClientId)
        {
            if (itemTypeInt == 0) AddGrenade();
            else if (itemTypeInt == 1) AddMedkit();
            else if (itemTypeInt == 2) AddWing();
        }
    }

    public void AddGrenade() { grenadeCount++; UpdateUI(); }
    public void AddMedkit() { medkitCount++; UpdateUI(); }
    public void AddWing() { wingCount++; UpdateUI(); }

    void UseMedkitFromHand()
    {
        Health playerHealth = GetComponent<Health>();
        if (playerHealth != null)
        {
            // Сразу тратим локально, чтобы UI мгновенно отреагировал
            medkitCount--;
            UpdateUI();
            if (medkitCount <= 0) SwitchSlot(1);

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                UseMedkitServerRpc();
            }
            else
            {
                playerHealth.Heal(medkitHealAmount);
            }
        }
    }

    [ServerRpc]
    private void UseMedkitServerRpc()
    {
        Health playerHealth = GetComponent<Health>();
        if (playerHealth != null)
        {
            playerHealth.Heal(medkitHealAmount);
        }
    }

    void UseWingFromHand()
    {
        RigidbodyPlayer playerMovement = GetComponent<RigidbodyPlayer>();
        if (playerMovement != null)
        {
            // Тратим локально для отзывчивости UI
            wingCount--;
            UpdateUI();
            if (wingCount <= 0) SwitchSlot(1);

            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                UseWingServerRpc();
            }
            else
            {
                playerMovement.AirJump(wingJumpForce);
            }
        }
    }

    [ServerRpc]
    private void UseWingServerRpc()
    {
        RigidbodyPlayer playerMovement = GetComponent<RigidbodyPlayer>();
        if (playerMovement != null)
        {
            playerMovement.AirJump(wingJumpForce);
        }
    }

    void ThrowGrenade()
    {
        if (thrownGrenadePrefab == null || throwPoint == null) return;

        // Сразу уменьшаем счетчик у себя на клиенте
        grenadeCount--;
        UpdateUI();
        if (grenadeCount <= 0) SwitchSlot(1);

        // Передаем точные координаты точки спавна с клиента на сервер
        Vector3 spawnPos = throwPoint.position;
        Quaternion spawnRot = throwPoint.rotation;
        Vector3 forwardDir = throwPoint.forward;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            ThrowGrenadeServerRpc(spawnPos, spawnRot, forwardDir);
        }
        else
        {
            SpawnGrenadeLogic(spawnPos, spawnRot, forwardDir);
        }
    }

    [ServerRpc]
    private void ThrowGrenadeServerRpc(Vector3 pos, Quaternion rot, Vector3 forwardDir)
    {
        SpawnGrenadeLogic(pos, rot, forwardDir);
    }

    private void SpawnGrenadeLogic(Vector3 pos, Quaternion rot, Vector3 forwardDir)
    {
        GameObject nade = Instantiate(thrownGrenadePrefab, pos, rot);
        
        Rigidbody rb = nade.GetComponent<Rigidbody>();
        if (rb != null)
        {
            #if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
            #else
            rb.velocity = Vector3.zero;
            #endif
            rb.angularVelocity = Vector3.zero;
            
            // Придаем импульс вперед по направлению взгляда игрока
            rb.AddForce(forwardDir * throwForce + Vector3.up * 3f, ForceMode.VelocityChange);
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkObject netObj = nade.GetComponent<NetworkObject>();
            if (netObj != null) 
            {
                netObj.Spawn(true);
            }
        }
    }

    void UpdateUI()
    {
        if (IsOwner || NetUtil.IsOffline)
        {
            if (grenadeText != null) grenadeText.text = grenadeCount.ToString();
            if (medkitText != null) medkitText.text = medkitCount.ToString();
            if (wingText != null) wingText.text = wingCount.ToString();
        }
    }
}