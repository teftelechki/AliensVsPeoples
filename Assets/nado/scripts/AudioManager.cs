using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Clips")]
    public AudioSource audioSource;
    public AudioClip buttonClickSound; // Обычный клик
    public AudioClip buyClickSound;    // Звук покупки

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (audioSource == null)
            audioSource = GetComponent<   AudioSource   >();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RegisterAllButtons();
    }

    public void RegisterAllButtons()
{
    Button[] allButtons = FindObjectsByType<   Button   >(FindObjectsInactive.Include, FindObjectsSortMode.None);

    foreach (Button btn in allButtons)
    {
        btn.onClick.RemoveListener(PlayButtonClick);
        btn.onClick.RemoveListener(PlayBuyClick);

        // 1. Проверяем, не висит ли глушилка на самом Canvas (или родителе)
        if (btn.GetComponentInParent<   MuteCanvas   >() != null)
        {
            continue; // Пропускаем всю кнопку, так как её Canvas "замучен"
        }

        // 2. Проверяем индивидуальную глушилку на самой кнопке
        MuteButtonSound customSound = btn.GetComponent<   MuteButtonSound   >();
        if (customSound != null)
        {
            customSound.ApplySoundOverride();
            continue;
        }

        // Если глушилок нет — вешаем дефолтный звук
        btn.onClick.AddListener(PlayButtonClick);
    }
}

    public void PlayButtonClick()
    {
        if (audioSource != null && buttonClickSound != null)
        {
            audioSource.PlayOneShot(buttonClickSound);
        }
    }

    public void PlayBuyClick()
    {
        if (audioSource != null && buyClickSound != null)
        {
            audioSource.PlayOneShot(buyClickSound);
        }
    }
}