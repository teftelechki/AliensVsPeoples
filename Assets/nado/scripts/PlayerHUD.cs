using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class PlayerHUD : MonoBehaviour
{
    public static PlayerHUD LocalInstance;

    [Header("Weapon HUD")]
    public TextMeshProUGUI ammoText;
    public RectTransform crosshairUI;

    [Header("Player HUD")]
    public TextMeshProUGUI boostText;
    public TMP_InputField sensitivityInputField;
    public Button turretButton; // Кнопка турели инженера

    [Header("Health & Stats HUD")]
    public TextMeshProUGUI healthText;
    public TextMeshProUGUI killsText;
    public TextMeshProUGUI bossHealthText;

    [Header("Weapon Manager HUD")]
    public TextMeshProUGUI grenadeText;
    public TextMeshProUGUI medkitText;
    public TextMeshProUGUI wingText;

    [Header("Mobile Controls - Joystick & Look")]
    public WASDCONTROLLER movementJoystick;
    public MobileUIController mobileUI;

    [Header("Mobile Controls - Action Buttons")]
    public Button jumpButton;
    public Button crouchButton;
    public Button eBoostButton;
    public Button pauseButton;

    [Header("Mobile Controls - Weapon & Slots")]
    public Button fireButton;
    public Button reloadButton;
    public Button adsButton;
    public Button slot1Button; // Оружие
    public Button slot2Button; // Граната
    public Button slot3Button; // Аптечка
    public Button slot4Button; // Крыло

    [Header("Список всех оружий игрока")]
    public Shooting[] allWeapons; // Автоматически заполнится всеми объектами с Shooting

    void Awake()
    {
        LocalInstance = this;
    }

    void Start()
    {
        // Автоматически находим все пушки и привязываем кнопки
        FindAndBindAllWeapons();
    }

    /// Поиск всех Shooting компонентов на сцене (включая выключенные объекты)
    public void FindAndBindAllWeapons()
    {
#if UNITY_2023_1_OR_NEWER
        allWeapons = FindObjectsByType<Shooting>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
        allWeapons = Resources.FindObjectsOfTypeAll<Shooting>();
#endif
        BindAllWeaponsArray();
    }

    /// Публичный метод для обновления списка оружий при спавне нового игрока/пушек в сети
    public void RefreshWeapons()
    {
        FindAndBindAllWeapons();
    }

    /// Автоматическая привязка кнопок движения, буста, прыжка и ТУРЕЛИ к локальному игроку
    public void BindPlayerButtons(RigidbodyPlayer player)
    {
        if (player == null) return;

        if (jumpButton != null)
        {
            jumpButton.onClick.RemoveAllListeners();
            jumpButton.onClick.AddListener(player.OnMobileJumpPressed);
        }

        if (crouchButton != null)
        {
            crouchButton.onClick.RemoveAllListeners();
            crouchButton.onClick.AddListener(player.OnMobileCrouchToggle);
        }

        if (eBoostButton != null)
        {
            eBoostButton.onClick.RemoveAllListeners();
            eBoostButton.onClick.AddListener(player.OnMobileEBoostPressed);
        }

        if (turretButton != null)
        {
            turretButton.onClick.RemoveAllListeners();
            turretButton.onClick.AddListener(player.MobileTurret);
        }
    }

    /// Привязывает весь массив оружий к кнопкам стрельбы, перезарядки и прицеливания
    public void BindAllWeaponsArray()
    {
        if (allWeapons == null || allWeapons.Length == 0) return;

        // 1. Стрельба через PointerDown / PointerUp (зажатие кнопки)
        if (fireButton != null)
        {
            EventTrigger trigger = fireButton.gameObject.GetComponent<EventTrigger>();
            if (trigger == null) trigger = fireButton.gameObject.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            // Нажали на кнопку — начинаем стрельбу для всех актуальных пушек
            EventTrigger.Entry entryDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            entryDown.callback.AddListener((data) =>
            {
                foreach (var gun in allWeapons)
                {
                    if (gun != null) gun.SetMobileFiring(true);
                }
            });
            trigger.triggers.Add(entryDown);

            // Отпустили кнопку — прекращаем стрельбу
            EventTrigger.Entry entryUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            entryUp.callback.AddListener((data) =>
            {
                foreach (var gun in allWeapons)
                {
                    if (gun != null) gun.SetMobileFiring(false);
                }
            });
            trigger.triggers.Add(entryUp);
        }

        // 2. Перезарядка (Клик)
        if (reloadButton != null)
        {
            reloadButton.onClick.RemoveAllListeners();
            reloadButton.onClick.AddListener(() =>
            {
                foreach (var gun in allWeapons)
                {
                    if (gun != null && gun.gameObject.activeInHierarchy)
                    {
                        gun.StartReloadFromButton();
                    }
                }
            });
        }

        // 3. Прицеливание / ADS (Клик)
        if (adsButton != null)
        {
            adsButton.onClick.RemoveAllListeners();
            adsButton.onClick.AddListener(() =>
            {
                foreach (var gun in allWeapons)
                {
                    if (gun != null && gun.gameObject.activeInHierarchy)
                    {
                        gun.ToggleMobileADS();
                    }
                }
            });
        }
    }

    /// Автоматическая привязка слотов и использования предметов (гранаты/аптечки)
    public void BindWeaponManagerButtons(WeaponManager weaponManager)
    {
        if (weaponManager == null) return;

        if (slot1Button != null)
        {
            slot1Button.onClick.RemoveAllListeners();
            slot1Button.onClick.AddListener(() => weaponManager.SelectSlot(1));
        }

        if (slot2Button != null)
        {
            slot2Button.onClick.RemoveAllListeners();
            slot2Button.onClick.AddListener(() => weaponManager.SelectSlot(2));
        }

        if (slot3Button != null)
        {
            slot3Button.onClick.RemoveAllListeners();
            slot3Button.onClick.AddListener(() => weaponManager.SelectSlot(3));
        }

        if (slot4Button != null)
        {
            slot4Button.onClick.RemoveAllListeners();
            slot4Button.onClick.AddListener(() => weaponManager.SelectSlot(4));
        }

        if (fireButton != null)
        {
            // На клик также навешиваем вызов использования предметов (слоты 2, 3, 4)
            fireButton.onClick.RemoveAllListeners();
            fireButton.onClick.AddListener(weaponManager.UseActiveItem);
        }
    }

    /// Одиночная привязка конкретной пушки (если спавнится динамически)
    public void BindShootingButtons(Shooting shooting)
    {
        if (shooting == null) return;

        if (fireButton != null)
        {
            EventTrigger trigger = fireButton.gameObject.GetComponent<EventTrigger>();
            if (trigger == null) trigger = fireButton.gameObject.AddComponent<EventTrigger>();

            EventTrigger.Entry entryDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            entryDown.callback.AddListener((data) => shooting.SetMobileFiring(true));
            trigger.triggers.Add(entryDown);

            EventTrigger.Entry entryUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            entryUp.callback.AddListener((data) => shooting.SetMobileFiring(false));
            trigger.triggers.Add(entryUp);
        }

        if (reloadButton != null)
        {
            reloadButton.onClick.RemoveAllListeners();
            reloadButton.onClick.AddListener(shooting.StartReloadFromButton);
        }

        if (adsButton != null)
        {
            adsButton.onClick.RemoveAllListeners();
            adsButton.onClick.AddListener(shooting.ToggleMobileADS);
        }
    }

    /// Автоматическая привязка кнопки паузы
    public void BindPauseButton(PauseMenu pauseMenu)
    {
        if (pauseMenu == null || pauseButton == null) return;

        pauseButton.onClick.RemoveAllListeners();
        pauseButton.onClick.AddListener(pauseMenu.TogglePause);
    }

    public Vector2 GetMoveInput()
    {
        if (movementJoystick != null) return movementJoystick.inputVector;
        if (mobileUI != null) return mobileUI.moveInput;
        return Vector2.zero;
    }

    public Vector2 GetLookInput()
    {
        if (mobileUI != null) return mobileUI.lookInput;
        return Vector2.zero;
    }
}