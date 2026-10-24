using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using Unity.Netcode;

[RequireComponent(typeof(AudioSource))]
public class Health : NetworkBehaviour
{
    public bool TD = false;

    [Header("Режим Rush")]
    public bool rush = false;
    private int killsThresholdForRushHeal = 100;

    [Header("Настройки головы босса")]
    public Collider headCollider;          
    public float headshotDamage = 35f;      

    public float maxHealth = 100f;

    public NetworkVariable<float> netCurrentHealth = new NetworkVariable<float>(100f);

    public float currentHealth 
    {
        get => netCurrentHealth.Value;
        set => netCurrentHealth.Value = value;
    }

    [Header("Настройки роли")]
    public bool isPlayer = false;   
    public bool isEnemy = false;    
    public bool isTeammate = false;   
    public bool isBoss = false;      
    public bool isBossEnemy = false; 
    public bool isNeutral = false;   
    public bool isWoodBox = false;    
    public bool isConcreteBox = false;

    [Header("Награда в монетах")]
    public int coinReward = 10;      

    [Header("Звуковые эффекты (Audio)")]
    public AudioClip damageSound;      
    public AudioClip deathSound;       
    [Space(5)]
    public AudioClip bossDamageSound;  
    public AudioClip bossDeathSound;   
    [Space(5)]
    public AudioClip woodBoxDamageSound;   
    public AudioClip woodBoxDeathSound;    
    [Space(5)]
    public AudioClip concreteBoxDamageSound; 
    public AudioClip concreteBoxDeathSound;  

    [Header("Ссылки")]
    public Health playerHealth;  

    [Header("UI (Только для игрока)")]
    public TextMeshProUGUI healthText; 
    public TextMeshProUGUI killsText;  

    [Header("UI (Только для босса)")]
    public TextMeshProUGUI bossHealthText; 
    public string bossName = "Trump";

    private float pendingHealOnDeath = 1f;
    private AudioSource audioSource;

    public static int totalKills = 0;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        FindReferences();

        netCurrentHealth.OnValueChanged += OnHealthChanged;

        if (IsServer)
        {
            netCurrentHealth.Value = maxHealth;
        }

        UpdateHealthUI();
    }

    public override void OnNetworkDespawn()
    {
        netCurrentHealth.OnValueChanged -= OnHealthChanged;
        base.OnNetworkDespawn();
    }

    private void OnHealthChanged(float previousValue, float newValue)
    {
        UpdateHealthUI();
    }

    void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    void Start()
    {
        // Если игрок выбрал класс контент-мейкера, устанавливаем 999 ХП
        if (isPlayer && GameManager.Instance != null && GameManager.Instance.chosenClass.ToLower() == "contentmaker")
        {
            maxHealth = 999f;
            currentHealth = maxHealth;
        }
        
        if (!IsSpawned || IsServer)
        {
            currentHealth = maxHealth;
        }

        FindReferences();

        if (isPlayer)
        {
            totalKills = 0;
            killsThresholdForRushHeal = 100;
            UpdateKillsUI();
        }

        UpdateHealthUI();

        if ((isEnemy || isBoss || isBossEnemy || isNeutral) && playerHealth == null && (!IsSpawned || IsServer))
        {
            Health[] allHealths = FindObjectsByType<Health>(FindObjectsSortMode.None);
            foreach (var h in allHealths)
            {
                if (h.isPlayer && (h.IsOwner || !h.IsSpawned))
                {
                    playerHealth = h;
                    break;
                }
            }
            if (playerHealth == null && allHealths.Length > 0)
            {
                foreach (var h in allHealths)
                {
                    if (h.isPlayer) { playerHealth = h; break; }
                }
            }
        }
    }

    void FindReferences()
    {
        if (PlayerHUD.LocalInstance != null)
        {
            if (isPlayer && (IsOwner || !IsSpawned))
            {
                if (healthText == null) healthText = PlayerHUD.LocalInstance.healthText;
                if (killsText == null) killsText = PlayerHUD.LocalInstance.killsText;
            }
            else if (isBoss)
            {
                if (bossHealthText == null) bossHealthText = PlayerHUD.LocalInstance.bossHealthText;
            }
        }
    }

    public bool CheckAndApplyHeadshot(Collider hitCollider, float incomingDamage)
    {
        if (IsSpawned && !IsServer) return false;

        if (isBoss && headCollider != null && hitCollider == headCollider)
        {
            float totalHeadshotDamage = headshotDamage + incomingDamage;
            TakeDamage(totalHeadshotDamage);
            return true;
        }
        return false;
    }

   [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void TakeDamageServerRpc(float amount, float healOnKill = 1f)
    {
        TakeDamage(amount, healOnKill);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void TakeHeadshotServerRpc(float damageAmount, float healOnKill = 1f)
    {
        if (!isBoss) return;
        TakeDamage(damageAmount, healOnKill);
    }

    public void TakeDamage(float amount, float healOnKill = 1f)
    {
        if (IsSpawned && !IsServer) return;

        currentHealth -= amount;
        currentHealth = Mathf.Max(currentHealth, 0f);

        pendingHealOnDeath = healOnKill;

        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            if (IsSpawned)
            {
                PlayDamageSoundClientRpc();
            }
            else
            {
                PlayDamageSound();
            }
        }
    }

    [ClientRpc]
    private void PlayDamageSoundClientRpc()
    {
        PlayDamageSound();
    }

    private void PlayDamageSound()
    {
        AudioClip clipToPlay = damageSound;

        if (isBoss) clipToPlay = bossDamageSound;
        else if (isWoodBox) clipToPlay = woodBoxDamageSound;
        else if (isConcreteBox) clipToPlay = concreteBoxDamageSound;

        if (clipToPlay == null) return;

        if (isPlayer && (IsOwner || !IsSpawned))
        {
            if (audioSource != null) audioSource.PlayOneShot(clipToPlay);
        }
        else if (!isPlayer)
        {
            AudioSource.PlayClipAtPoint(clipToPlay, transform.position, 1f);
        }
    }

    public void TakeHeadshot(float headshotDamage, float healOnKill = 1f)
    {
        if (IsSpawned && !IsServer) return;
        if (!isBoss) return;
        TakeDamage(headshotDamage, healOnKill);
    }

    public void UpdateHealthUI()
    {
        if (isPlayer && healthText == null) FindReferences();
        if (isBoss && bossHealthText == null) FindReferences();

        if (isPlayer && (IsOwner || !IsSpawned) && healthText != null)
        {
            healthText.text = Mathf.CeilToInt(currentHealth).ToString();
        }

        if (isBoss && bossHealthText != null)
        {
            bossHealthText.text = $"{bossName}'s HP: {Mathf.CeilToInt(currentHealth)}/{Mathf.CeilToInt(maxHealth)}";
        }

        if (isPlayer && (IsOwner || !IsSpawned) && GameSettings.Instance != null)
        {
            GameSettings.Instance.UpdatePlayerHealthVignette(currentHealth, maxHealth);
        }
    }

    public void UpdateKillsUI()
    {
        if (IsSpawned && !IsOwner) return;

        if (killsText == null) FindReferences();

        if (killsText != null)
        {
            killsText.text = "Kills: " + totalKills + (!TD ? "/100" : "/400");
        }
    }

    private void CheckTeamWipeOnDeath()
    {
        if (!IsServer) return;

        string myTeam = "";

        // 1. Получаем команду погибшего игрока из TeamAssigner или GameManager
        TeamAssigner myTeamAssigner = GetComponent<TeamAssigner>();
        if (myTeamAssigner != null && myTeamAssigner.currentBattleTeam.Value != default)
        {
            myTeam = myTeamAssigner.currentBattleTeam.Value.ToString();
        }
        
        if (string.IsNullOrEmpty(myTeam) || myTeam == "none")
        {
            if (GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.chosenBattleTeam))
            {
                myTeam = GameManager.Instance.chosenBattleTeam;
            }
        }

        myTeam = myTeam.ToLower().Trim();
        
        // Если по какой-то причине это не red и не blue — прерываем проверку (мы на обычной сцене или раунд не командный)
        if (myTeam != "red" && myTeam != "blue") return;

        bool teamHasAliveMembers = false;
        Health[] allHealths = FindObjectsByType<Health>(FindObjectsSortMode.None);

        // 2. Проверяем, остался ли хоть один живой игрок с ТАКОЙ ЖЕ командой
        foreach (var h in allHealths)
        {
            if (h == this || !h.isPlayer || h.currentHealth <= 0) continue;

            string otherTeam = "";
            TeamAssigner tAssigner = h.GetComponent<TeamAssigner>();
            if (tAssigner != null && tAssigner.currentBattleTeam.Value != default)
            {
                otherTeam = tAssigner.currentBattleTeam.Value.ToString();
            }

            otherTeam = otherTeam.ToLower().Trim();

            if (otherTeam == myTeam)
            {
                teamHasAliveMembers = true;
                break;
            }
        }

        // 3. Если живых членов этой команды не осталось — засчитываем победу противоположной
        if (!teamHasAliveMembers && BattleManager.Instance != null)
        {
            Debug.Log($"[TeamWipe] Команда {myTeam} полностью уничтожена! Передаем очко противникам.");
            BattleManager.Instance.NotifyTeamWiped(myTeam);
        }
    }

    void Die()
    {
        if (IsSpawned && !IsServer) return;

        if (IsSpawned)
        {
            PlayDeathSoundClientRpc();
        }
        else
        {
            PlayDeathSoundLocal();
        }

        if (isPlayer)
        {
            if (GameSettings.Instance != null) 
            {
                GameSettings.Instance.DisableVignette();
            }

            CheckTeamWipeOnDeath();

            // Если это не мультиплеер (объект не заспавнен в сети или нет активной сети), сразу кидаем в меню / на 0 сцену
            if (!IsSpawned || NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                MainMenuLoad();
                return;
            }

            // Логика смерти для локального игрока в мультиплеере (спектатор, таймер, ожидание респавна)
            if (IsOwner)
            {
                Camera playerCam = GetComponentInChildren<Camera>();
                if (PlayerDeathSpectatorManager.Instance != null)
                {
                    PlayerDeathSpectatorManager.Instance.OnLocalPlayerDeath(gameObject, playerCam);
                }
            }
            else
            {
                // Для других игроков на клиентах скрываем объект на время смерти
                gameObject.SetActive(false);
            }
            return;
        }
        else 
        {
            EnemyAI enemyAI = GetComponent<EnemyAI>();
            if (enemyAI != null)
            {
                enemyAI.OnEnemyDeath();
            }

            if (coinReward > 0 && CoinManager.Instance != null)
            {
                CoinManager.Instance.AddCoins(coinReward);
            }

            if (isBoss)
            {
                BossAI bossScript = GetComponent<BossAI>();
                if (bossScript != null) bossScript.DisableBoss();
            }
            else
            {
                if (isEnemy || isBossEnemy)
                {
                    totalKills++;
                    if (playerHealth != null)
                    {
                        playerHealth.UpdateKillsUI();
                        playerHealth.CheckRushHeal();
                    }
                }

                if ((isEnemy || isBossEnemy || isNeutral) && playerHealth != null)
                {
                    playerHealth.Heal(pendingHealOnDeath);
                }

                NetworkObject netObj = GetComponent<NetworkObject>();
                if (netObj != null && netObj.IsSpawned)
                {
                    netObj.Despawn(true);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }
    }

    [ClientRpc]
    private void PlayDeathSoundClientRpc()
    {
        PlayDeathSoundLocal();
    }

    private void PlayDeathSoundLocal()
    {
        AudioClip clipToPlay = deathSound;

        if (isBoss) clipToPlay = bossDeathSound;
        else if (isWoodBox) clipToPlay = woodBoxDamageSound;
        else if (isConcreteBox) clipToPlay = concreteBoxDamageSound;

        if (clipToPlay != null)
        {
            AudioSource.PlayClipAtPoint(clipToPlay, transform.position, 1f);
        }
    }

    [ClientRpc]
    private void MainMenuLoadClientRpc()
    {
        if (IsOwner)
        {
            MainMenuLoad();
        }
    }

    public void CheckRushHeal()
    {
        if (!rush || !isPlayer) return;
        if (IsSpawned && !IsServer) return;

        if (totalKills >= killsThresholdForRushHeal)
        {
            Heal(250f);
            killsThresholdForRushHeal += 100;
        }
    }

    public void MainMenuLoad()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.chosenTeam = ""; 
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene("menu");

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
    
    public bool Heal(float amount)
    {
        if (IsSpawned && !IsServer) return false;

        if (currentHealth >= maxHealth)
        {
            UpdateHealthUI();
            return false;
        }

        currentHealth += amount;
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        UpdateHealthUI();
        return true;
    }
    
    public void ModifyMaxHealth(float healthChange)
    {
        if (IsSpawned && !IsServer) return;

        maxHealth += healthChange;
        if (maxHealth < 1f) maxHealth = 1f;

        currentHealth += healthChange;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        UpdateHealthUI();
    }
}