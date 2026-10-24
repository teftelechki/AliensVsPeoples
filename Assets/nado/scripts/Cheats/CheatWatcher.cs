using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class CheatWatcher : MonoBehaviour
{
    public static CheatWatcher Instance { get; private set; }

    [Header("UI Ссылка")]
    [SerializeField] private TextMeshProUGUI contentMakerTextUI;

    private const string ContentMakerCheat = "rtyrtyImAContentMakerOOOlllLL!@#$%Gfgfgf;';'555ttyurtyrty";
    private const string ContentMakerClassId = "contentmaker";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Чтобы не пропадал между сценами
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        FindTextReference();
        HideTextInitial();
    }

    private void Start()
    {
        if (CheatManager.Instance != null)
        {
            CheatManager.Instance.OnCheatToggled += HandleCheatToggled;
        }
        
        SceneManager.sceneLoaded += OnSceneLoaded;
        UpdateState();
    }

    private void OnDestroy()
    {
        if (CheatManager.Instance != null)
        {
            CheatManager.Instance.OnCheatToggled -= HandleCheatToggled;
        }
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Когда загружается новая сцена, UI-объекты старой сцены уничтожаются, 
    // поэтому ищем текстовый компонент на новой сцене заново по имени
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FindTextReference();
        UpdateState();
    }

    private void FindTextReference()
    {
        if (contentMakerTextUI == null)
        {
            GameObject textObj = GameObject.Find("ContentmakerText");
            if (textObj != null)
            {
                contentMakerTextUI = textObj.GetComponent<TextMeshProUGUI>();
            }
        }
    }

    private void HideTextInitial()
    {
        if (contentMakerTextUI != null)
        {
            contentMakerTextUI.gameObject.SetActive(false);
        }
    }

    private void HandleCheatToggled(string cheatName, bool isActive)
    {
        if (cheatName == ContentMakerCheat)
        {
            ApplyState(isActive);
        }
    }

    private void UpdateState()
    {
        if (CheatManager.Instance == null) return;

        bool isActive = CheatManager.Instance.IsCheatActive(ContentMakerCheat);
        ApplyState(isActive);
    }

    private void ApplyState(bool isActive)
    {
        if (contentMakerTextUI == null)
        {
            FindTextReference();
        }

        if (contentMakerTextUI != null)
        {
            contentMakerTextUI.gameObject.SetActive(isActive);
        }

        if (isActive && GameManager.Instance != null)
        {
            if (!GameManager.Instance.IsClassUnlocked(ContentMakerClassId))
            {
                GameManager.Instance.UnlockClass(ContentMakerClassId);
            }
        }
    }
}