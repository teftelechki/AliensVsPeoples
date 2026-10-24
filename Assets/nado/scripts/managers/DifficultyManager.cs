using UnityEngine;

public class DifficultyManager : MonoBehaviour
{
    public static DifficultyManager Instance { get; private set; }

    public GameDifficulty currentDifficulty = GameDifficulty.Normal;

    [Header("Цвета сложностей")]
    public Color[] difficultyColors = new Color[]
    {
        new Color(0f, 0.63f, 1f),    // Easy
        new Color(0f, 0.8f, 0.2f),   // Normal
        new Color(1f, 0.2f, 0f),     // Hard
        new Color(0.7f, 0f, 0f),     // Extreme
        new Color(0.3f, 0f, 0f)      // Impossible
    };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SetDifficulty(int index)
    {
        currentDifficulty = (GameDifficulty)index;
        Debug.Log("Выбрана сложность: " + currentDifficulty);
    }
}