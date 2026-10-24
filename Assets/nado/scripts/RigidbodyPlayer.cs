using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Unity.Netcode;

public class RigidbodyPlayer : NetworkBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 10f;
    public float jumpForce = 5f;
    private Rigidbody rb;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.3f;
    public LayerMask groundLayer;
    public LayerMask wallOnlyLayer;
    public bool isGrounded;
    private bool wasGroundedLastFrame = true;

    [Header("Mouse & Touch Look")]
    public Transform playerCamera;
    public float mouseSensitivity = 200f;
    private float xRotation = 0f;
    [HideInInspector] public float currentSensitivityMultiplier = 1f;
    
    private int lookFingerId = -1;

    [Header("Crouch Settings")]
    public KeyCode crouchKey = KeyCode.LeftControl;
    public float crouchScaleY = 0.5f;
    public float crouchSpeedMultiplier = 0.5f;
    public float crouchTransitionSpeed = 10f;
    private Vector3 originalScale;
    private Vector3 crouchScale;
    private bool isCrouching;

    [Header("Bunnyhop / E-Boost Settings")]
    public float speedBonus = 0f;
    public float maxSpeedBonus = 25f;
    public float PlusSpeedBonus = 0.75f;
    public float MinusSpeedBonusOnGrounded = 3f;
    public float groundDecayPerSecond = 0.5f;    

    [Header("Strafe Boost Dynamic Settings")]
    public float maxAirStrafeBonus = 1.0f;        
    public float maxGroundStrafeBonus = 0.2f;      
    public float strafeCooldown = 0.25f;          
    
    public float minAngleThreshold = 2.0f;        
    public float maxAngleForMaxBoost = 30.0f;      
    public float fastTurnSpeedThreshold = 300.0f;  
    
    private float lastStrafeTime = -999f;
    private int lastTurnDirection = 0;
    private float accumulatedAngleInCurrentDir = 0f;

    [Header("Mobile UI Reference")]
    public MobileUIController mobileUI;
    private bool mobileJumpPressed;

    [Header("UI & Settings")]
    public TextMeshProUGUI boostText;
    public TMP_InputField sensitivityInputField;

    [Header("Настройки Инженера")]
    public GameObject turretPrefab;
    public int maxTurrets = 3; 
    private int currentTurretsCount = 0; 
    public Button turretButton;

    [Header("Sound")]
    public AudioSource audioSource;
    public AudioClip JumpSoundClip;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!NetUtil.IsOffline && !IsOwner)
        {
            if (playerCamera != null) 
            {
                Camera cam = playerCamera.GetComponent<Camera>();
                if (cam != null) cam.enabled = false;

                AudioListener listener = playerCamera.GetComponent<AudioListener>();
                if (listener != null) listener.enabled = false;
            }

            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
            }
        }
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.freezeRotation = true;

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }

        if (!NetUtil.IsOwnerOrOffline(this)) return;

        FindReferences();

        if (!IsMobileActive())
        {
            UnityEngine.Cursor.lockState = CursorLockMode.Locked;
        }

        if (PlayerPrefs.HasKey("MouseSensitivity"))
        {
            mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity");
        }

        if (sensitivityInputField != null)
        {
            sensitivityInputField.text = mouseSensitivity.ToString("F0");
        }

        originalScale = transform.localScale;
        crouchScale = new Vector3(originalScale.x, originalScale.y * crouchScaleY, originalScale.z);

        PhysicsMaterial noFrictionMat = new PhysicsMaterial("NoFriction")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };

        Collider col = GetComponent<Collider>();
        if (col != null) col.material = noFrictionMat;

        UpdateBoostUI();
        UpdateTurretButtonState();
    }

    void FindReferences()
    {
        if (PlayerHUD.LocalInstance != null)
        {
            if (boostText == null) boostText = PlayerHUD.LocalInstance.boostText;
            if (sensitivityInputField == null) sensitivityInputField = PlayerHUD.LocalInstance.sensitivityInputField;
            if (turretButton == null) turretButton = PlayerHUD.LocalInstance.turretButton;

            // Автоматически подвязываем кнопки управления в HUD
            PlayerHUD.LocalInstance.BindPlayerButtons(this);
        }

        if (mobileUI == null)
        {
            mobileUI = FindAnyObjectByType<MobileUIController>();
        }
    }

    public void UpdateTurretButtonState()
    {
        if (turretButton == null) return;

        bool isEngineer = GameManager.Instance == null || GameManager.Instance.chosenClass == "engeneer";
        turretButton.gameObject.SetActive(isEngineer);
        turretButton.interactable = isEngineer && (currentTurretsCount < maxTurrets);
    }

    private bool IsMobileActive()
    {
        return Application.isMobilePlatform || (mobileUI != null && mobileUI.gameObject.activeInHierarchy);
    }

    void Update()
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;

        isGrounded = Physics.CheckSphere(groundCheck.position, groundCheckRadius, groundLayer);

        HandleCrouchInput();

        if (isGrounded)
        {
            if (!wasGroundedLastFrame)
            {
                if (speedBonus <= MinusSpeedBonusOnGrounded)
                {
                    speedBonus = 0f;
                }
                else
                {
                    speedBonus -= MinusSpeedBonusOnGrounded;
                }
                UpdateBoostUI();
            }

            if (speedBonus > 0f)
            {
                float decayAmount = groundDecayPerSecond * Time.deltaTime;

                if (speedBonus <= decayAmount || speedBonus < 0.5f)
                {
                    speedBonus = 0f;
                }
                else
                {
                    speedBonus -= decayAmount;
                }

                UpdateBoostUI();
            }
        }
        
        wasGroundedLastFrame = isGrounded;

        bool jumpInput = Input.GetKeyDown(KeyCode.Space) || mobileJumpPressed;

        if (jumpInput)
        {
            if (isGrounded)
            {
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
                PlayJumpSound();
            }
            
            mobileJumpPressed = false; 
        }

        if (!isGrounded && Input.GetKeyDown(KeyCode.E))
        {
            OnMobileEBoostPressed();
        }

        if (Input.GetKeyDown(KeyCode.T))
        {
            if (GameManager.Instance != null && GameManager.Instance.chosenClass == "engeneer")
            {
                TrySpawnTurret();
            }
        }
    }

    public void OnMobileEBoostPressed()
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;

        if (!isGrounded)
        {
            speedBonus += PlusSpeedBonus;
            speedBonus = Mathf.Min(speedBonus, maxSpeedBonus);
            UpdateBoostUI();
        }
    }

    void HandleCrouchInput()
    {
        if (!IsMobileActive())
        {
            isCrouching = Input.GetKey(crouchKey);
        }

        Vector3 targetScale = isCrouching ? crouchScale : originalScale;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * crouchTransitionSpeed);
    }

    void LateUpdate()
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;

        float currentSens = mouseSensitivity * currentSensitivityMultiplier;
        float mouseX = 0f;
        float mouseY = 0f;

        if (IsMobileActive())
        {
            Vector2 hudLookInput = Vector2.zero;
            if (PlayerHUD.LocalInstance != null)
            {
                hudLookInput = PlayerHUD.LocalInstance.GetLookInput();
            }

            if (hudLookInput != Vector2.zero)
            {
                mouseX = hudLookInput.x * currentSens * 0.02f * Time.deltaTime;
                mouseY = hudLookInput.y * currentSens * 0.02f * Time.deltaTime;
            }
            else
            {
                float rightZoneThreshold = Screen.width * 0.25f;

                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);

                    if (touch.phase == TouchPhase.Began)
                    {
                        if (touch.position.x < rightZoneThreshold) continue;

                        if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                        {
                            if (lookFingerId == -1) 
                            {
                                lookFingerId = touch.fingerId;
                            }
                        }
                    }

                    if (touch.fingerId == lookFingerId)
                    {
                        if (touch.phase == TouchPhase.Moved)
                        {
                            mouseX = touch.deltaPosition.x * currentSens * 0.02f * Time.deltaTime;
                            mouseY = touch.deltaPosition.y * currentSens * 0.02f * Time.deltaTime;
                        }
                        else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        {
                            lookFingerId = -1;
                        }
                    }
                }
            }
        }
        else
        {
            mouseX = Input.GetAxis("Mouse X") * currentSens * Time.deltaTime;
            mouseY = Input.GetAxis("Mouse Y") * currentSens * Time.deltaTime;
        }

        CheckStrafeBoost(mouseX);

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        if (playerCamera != null)
            playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        transform.Rotate(Vector3.up * mouseX);
    }

    private void CheckStrafeBoost(float deltaX)
    {
        if (Mathf.Abs(deltaX) < 0.001f) return;

        int currentDirection = deltaX > 0 ? 1 : -1;
        float degreesMoved = Mathf.Abs(deltaX);

        if (currentDirection == lastTurnDirection)
        {
            accumulatedAngleInCurrentDir += degreesMoved;
        }
        else
        {
            if (lastTurnDirection != 0)
            {
                if (Time.time - lastStrafeTime >= strafeCooldown && accumulatedAngleInCurrentDir >= minAngleThreshold)
                {
                    float angleFactor = Mathf.Clamp01(accumulatedAngleInCurrentDir / maxAngleForMaxBoost);
                    float turnSpeed = degreesMoved / Time.deltaTime;
                    float speedFactor = Mathf.Clamp01(turnSpeed / fastTurnSpeedThreshold);

                    float totalMultiplier = angleFactor * speedFactor;

                    float baseBonus = isGrounded ? maxGroundStrafeBonus : maxAirStrafeBonus;
                    float finalBonus = baseBonus * totalMultiplier;

                    if (finalBonus > 0f)
                    {
                        speedBonus += finalBonus;
                        speedBonus = Mathf.Min(speedBonus, maxSpeedBonus);
                        lastStrafeTime = Time.time;
                        UpdateBoostUI();
                    }
                }
            }

            lastTurnDirection = currentDirection;
            accumulatedAngleInCurrentDir = degreesMoved;
        }
    }

    public void ApplyRecoil(float recoilY, float recoilX)
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;

        xRotation -= recoilY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);
        transform.Rotate(Vector3.up * recoilX);
    }

    void FixedUpdate()
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;

        Vector2 moveInput = Vector2.zero;

        if (PlayerHUD.LocalInstance != null)
        {
            moveInput = PlayerHUD.LocalInstance.GetMoveInput();
        }

        if (moveInput == Vector2.zero)
        {
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        }

        float moveX = moveInput.x;
        float moveZ = moveInput.y;

        float baseSpeed = isCrouching ? moveSpeed * crouchSpeedMultiplier : moveSpeed;
        float currentTotalSpeed = baseSpeed + speedBonus;

        Vector3 targetDir = (transform.right * moveX + transform.forward * moveZ).normalized * currentTotalSpeed;

        if (targetDir.magnitude > 0.1f)
        {
            // Проверяем препятствия, исключая динамические объекты (если они на другом слое)
            bool blocked = Physics.CheckSphere(transform.position + targetDir.normalized * 0.4f, 0.3f, wallOnlyLayer);
            if (!blocked) rb.linearVelocity = new Vector3(targetDir.x, rb.linearVelocity.y, targetDir.z);
            else rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, rb.linearVelocity.z);
        }
        else
        {
            if (speedBonus > 0f)
            {
                speedBonus = 0f;
                UpdateBoostUI();
            }

            float stopSpeed = 25f;
            rb.linearVelocity = new Vector3(
                Mathf.Lerp(rb.linearVelocity.x, 0f, stopSpeed * Time.fixedDeltaTime),
                rb.linearVelocity.y,
                Mathf.Lerp(rb.linearVelocity.z, 0f, stopSpeed * Time.fixedDeltaTime)
            );
        }
    }

    public void OnMobileJumpPressed() 
    {
        if (NetUtil.IsOwnerOrOffline(this)) mobileJumpPressed = true;
    }

    public void OnMobileCrouchToggle() 
    {
        if (NetUtil.IsOwnerOrOffline(this)) isCrouching = !isCrouching;
    }

    public void SetSensitivityFromInput(string input)
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;

        if (float.TryParse(input, out float newSens))
        {
            mouseSensitivity = Mathf.Clamp(newSens, 1f, 2000f);
            PlayerPrefs.SetFloat("MouseSensitivity", mouseSensitivity);
            PlayerPrefs.Save();
        }
    }

    void UpdateBoostUI()
    {
        if (boostText != null) boostText.text = speedBonus.ToString("F2");
    }

    public void TrySpawnTurret()
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;

        if (NetUtil.IsOffline)
        {
            SpawnTurretLogic();
        }
        else
        {
            TrySpawnTurretServerRpc();
        }
    }

    [ServerRpc]
    private void TrySpawnTurretServerRpc()
    {
        SpawnTurretLogic();
    }

    private void SpawnTurretLogic()
    {
        if (currentTurretsCount >= maxTurrets || turretPrefab == null) return;

        Vector3 forwardDir = transform.forward;
        forwardDir.y = 0;
        forwardDir.Normalize();

        Vector3 spawnPosition = transform.position + forwardDir * 3f;
        Quaternion spawnRotation = Quaternion.LookRotation(forwardDir);

        GameObject turret = Instantiate(turretPrefab, spawnPosition, spawnRotation);

        Turret turretScript = turret.GetComponent<Turret>();
        if (turretScript != null)
        {
            turretScript.SetOwnerTeam(gameObject.tag);
        }

        if (!NetUtil.IsOffline)
        {
            NetworkObject netObj = turret.GetComponent<NetworkObject>();
            if (netObj != null)
            {
                netObj.Spawn();
            }
        }

        currentTurretsCount++;
        UpdateTurretButtonState();
    }

    public void MobileTurret()
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;

        if (GameManager.Instance == null || GameManager.Instance.chosenClass == "engeneer")
        {
            TrySpawnTurret();
        }
    }

    public bool AirJump(float customJumpForce = -1f)
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return false;
        if (isGrounded) return false; 

        float force = customJumpForce > 0 ? customJumpForce : jumpForce;
        
        Vector3 currentVel = rb.linearVelocity;
        if (currentVel.y < 0) currentVel.y = 0;
        rb.linearVelocity = currentVel;

        rb.AddForce(Vector3.up * force, ForceMode.Impulse);
        return true;
    }

    public void PlayJumpSound()
    {
        if (audioSource != null && JumpSoundClip != null)
            audioSource.PlayOneShot(JumpSoundClip);
    }

    void OnCollisionStay(Collision collision)
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;

        Rigidbody otherRb = collision.collider.attachedRigidbody;
        
        // Если у объекта есть Rigidbody и он не статический/кинематический
        if (otherRb != null && !otherRb.isKinematic)
        {
            // Толкаем его в направлении движения игрока
            Vector3 pushDir = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            otherRb.AddForce(pushDir * 5f, ForceMode.Force);
        }
    }
}