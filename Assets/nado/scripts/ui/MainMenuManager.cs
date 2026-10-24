using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuManager : MonoBehaviour
{
    [Header("UI Классов")]
    public TMP_Dropdown classDropdown; // Сюда перетащите ваш Dropdown из инспектора

    private void CheckGameManager()
    {
        if (GameManager.Instance == null)
        {
            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();
        }
    }

    public void ChoosePeople()
    {
        CheckGameManager();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.chosenTeam = "people";
            SaveSelectedClass();
        }
    }

    public void ChooseAlien()
    {
        CheckGameManager();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.chosenTeam = "alien";
            SaveSelectedClass();
        }
    }

    public void ChooseRandom()
    {
        CheckGameManager();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.chosenTeam = UnityEngine.Random.value > 0.5f ? "alien" : "people";
            SaveSelectedClass();
        }
    }

    // Метод считывает текущий выбор из Dropdown и передает в GameManager
    public void SaveSelectedClass()
    {
        CheckGameManager();
        if (classDropdown != null && GameManager.Instance != null)
        {
            string selectedOption = classDropdown.options[classDropdown.value].text.ToLower();
            GameManager.Instance.chosenClass = selectedOption;
        }
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}