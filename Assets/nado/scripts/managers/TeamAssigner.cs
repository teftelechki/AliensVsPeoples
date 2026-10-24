using UnityEngine;
using Unity.Netcode;
using Unity.Collections;

public class TeamAssigner : NetworkBehaviour
{
    [System.Serializable]
    public struct WeaponSkin
    {
        public string skinId;        
        public GameObject gunObject;   
    }

    [Header("Оружие для Людей")]
    public WeaponSkin[] humanSkins;

    [Header("Оружие для Инопланетян")]
    public WeaponSkin[] alienSkins;

    [Header("Сетевые Переменные")]
    public NetworkVariable<FixedString32Bytes> currentTeam = new NetworkVariable<FixedString32Bytes>(
        (FixedString32Bytes)"people",
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
    );

    public NetworkVariable<FixedString32Bytes> currentSkin = new NetworkVariable<FixedString32Bytes>(
        (FixedString32Bytes)"default",
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
    );

    // Боевая команда (red / blue / none) в мультиплеере
    public NetworkVariable<FixedString32Bytes> currentBattleTeam = new NetworkVariable<FixedString32Bytes>(
        (FixedString32Bytes)"none",
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
    );

    private void Start()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
        {
            ApplyTeamAndSkin();
        }
    }

    public override void OnNetworkSpawn()
    {
        if (NetUtil.IsOwnerOrOffline(this))
        {
            string team = "people";
            string activeSkin = "default";
            string battleTeam = "none";

            if (GameManager.Instance != null)
            {
                team = GameManager.Instance.chosenTeam;
                activeSkin = GameManager.Instance.selectedSkin;
                
                // Проверяем, является ли текущая сцена боевой
                if (LobbyManager.IsCurrentSceneBattleStatic())
                {
                    battleTeam = GameManager.Instance.chosenBattleTeam;
                }
                else
                {
                    battleTeam = "none";
                }
            }

            if (IsOwner)
            {
                currentTeam.Value = (FixedString32Bytes)team;
                currentSkin.Value = (FixedString32Bytes)activeSkin;
                currentBattleTeam.Value = (FixedString32Bytes)battleTeam;
            }
        }

        currentTeam.OnValueChanged += OnTeamOrSkinChanged;
        currentSkin.OnValueChanged += OnTeamOrSkinChanged;
        currentBattleTeam.OnValueChanged += OnTeamOrSkinChanged;

        ApplyTeamAndSkin();
    }

    public override void OnNetworkDespawn()
    {
        currentTeam.OnValueChanged -= OnTeamOrSkinChanged;
        currentSkin.OnValueChanged -= OnTeamOrSkinChanged;
        currentBattleTeam.OnValueChanged -= OnTeamOrSkinChanged;
    }

    private void OnTeamOrSkinChanged(FixedString32Bytes oldValue, FixedString32Bytes newValue)
    {
        ApplyTeamAndSkin();
    }

    private void ApplyTeamAndSkin()
    {
        string team = currentTeam.Value.ToString();
        string activeSkin = currentSkin.Value.ToString();

        if (!IsSpawned && GameManager.Instance != null)
        {
            if (!string.IsNullOrEmpty(GameManager.Instance.chosenTeam))
                team = GameManager.Instance.chosenTeam;
            if (!string.IsNullOrEmpty(GameManager.Instance.selectedSkin))
                activeSkin = GameManager.Instance.selectedSkin;
        }

        DisableAllSkins(humanSkins);
        DisableAllSkins(alienSkins);

        GameObject chosenGun = null;

        if (team == "people")
        {
            gameObject.tag = "people";
            chosenGun = ActivateSkinAndGet(humanSkins, activeSkin);
        }
        else if (team == "alien")
        {
            gameObject.tag = "alien";
            chosenGun = ActivateSkinAndGet(alienSkins, activeSkin);
        }

        WeaponManager weaponManager = GetComponent(typeof(WeaponManager)) as WeaponManager;
        if (weaponManager != null)
        {
            weaponManager.InitGun(chosenGun);
        }
    }

    void DisableAllSkins(WeaponSkin[] skins)
    {
        foreach (var skin in skins)
        {
            if (skin.gunObject != null)
            {
                skin.gunObject.SetActive(false);

                var shooting = skin.gunObject.GetComponent<Shooting>();
                if (shooting != null) shooting.enabled = false;
            }
        }
    }

    GameObject ActivateSkinAndGet(WeaponSkin[] skins, string skinId)
    {
        GameObject targetGun = null;

        foreach (var skin in skins)
        {
            if (skin.skinId == skinId && skin.gunObject != null)
            {
                targetGun = skin.gunObject;
                break;
            }
        }

        if (targetGun == null && skins.Length > 0)
        {
            targetGun = skins[0].gunObject;
        }

        if (targetGun != null)
        {
            targetGun.SetActive(true);

            var shooting = targetGun.GetComponent<Shooting>();
            if (shooting != null) shooting.enabled = true;
        }

        return targetGun;
    }
}