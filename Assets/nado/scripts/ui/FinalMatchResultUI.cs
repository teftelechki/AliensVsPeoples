using UnityEngine;
using TMPro;

public class FinalMatchResultUI : MonoBehaviour
{
    [Header("UI Текст результата")]
    public TextMeshProUGUI loseWinText;

    private void Start()
    {
        UpdateMatchResultText();
    }

    private void UpdateMatchResultText()
    {
        if (loseWinText == null)
        {
            Debug.LogWarning("[FinalMatchResultUI] loseWinText не назначен в инспекторе!");
            return;
        }

        // Получаем счет из BattleManager
        int blueScore = 0;
        int redScore = 0;

        if (BattleManager.Instance != null)
        {
            blueScore = BattleManager.Instance.blueScore.Value;
            redScore = BattleManager.Instance.redScore.Value;
        }

        // Определяем, какая команда победила в матче ("blue" или "red")
        string winningTeam = blueScore > redScore ? "blue" : "red";

        // Определяем, за какую команду играл локальный игрок
        string myTeam = "red";
        if (GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.chosenBattleTeam))
        {
            myTeam = GameManager.Instance.chosenBattleTeam.ToLower().Trim();
        }

        // Сравниваем команду игрока с победившей командой
        if (myTeam == winningTeam)
        {
            loseWinText.text = "Victory";
            loseWinText.color = Color.green; // Зеленый цвет при победе
        }
        else
        {
            loseWinText.text = "Defeat";
            loseWinText.color = Color.red;   // Красный цвет при поражении
        }
    }
}