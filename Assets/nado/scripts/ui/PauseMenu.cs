using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class PauseMenu : MonoBehaviour
{
    [Header("UI Panel")]
    [SerializeField] private GameObject pauseMenuUI;

    [Header("Mobile UI (Optional)")]
    [SerializeField] private GameObject pauseButtonUI; 

    [Header("Scene Settings")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    public static bool IsPaused { get; private set; }

    private void Start()
    {
        if (PlayerHUD.LocalInstance != null)
        {
            PlayerHUD.LocalInstance.BindPauseButton(this);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        if (IsPaused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    public void Resume()
    {
        pauseMenuUI.SetActive(false);
        
        if (pauseButtonUI != null)
        {
            pauseButtonUI.SetActive(true);
        }

        bool isMultiplayer = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        if (!isMultiplayer)
        {
            Time.timeScale = 1f;
        }

        IsPaused = false;

#if !UNITY_ANDROID && !UNITY_IOS
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
#endif
    }

    public void Pause()
    {
        pauseMenuUI.SetActive(true);

        if (pauseButtonUI != null)
        {
            pauseButtonUI.SetActive(false);
        }

        bool isMultiplayer = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        if (!isMultiplayer)
        {
            Time.timeScale = 0f;
        }

        IsPaused = true;

#if !UNITY_ANDROID && !UNITY_IOS
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
#endif
    }

    public void LoadMainMenu()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.chosenTeam = ""; 
        }

        if (GameSettings.Instance != null)
        {
            GameSettings.Instance.DisableVignette();
        }

        Time.timeScale = 1f;
        IsPaused = false;
        
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }
}