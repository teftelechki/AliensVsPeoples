using UnityEngine;

public class PlatformInputManager : MonoBehaviour
{
    [Header("UI Containers")]
    [Tooltip("Перетащите сюда GameObject с панелью, где лежат все мобильные кнопки")]
    public GameObject mobileUIContainer;

    [Header("Editor Testing")]
    [Tooltip("Включите, чтобы мобильный UI работал в симуляторе Unity Editor")]
    public bool forceMobileUIInEditor = true;

    void Awake()
    {
        bool isMobile = Application.isMobilePlatform;

        #if UNITY_EDITOR
        if (forceMobileUIInEditor)
        {
            isMobile = true;
        }
        #endif

        if (mobileUIContainer != null)
        {
            mobileUIContainer.SetActive(isMobile);
        }

        if (!isMobile)
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
    }
}