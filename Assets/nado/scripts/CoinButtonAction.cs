using UnityEngine;
using UnityEngine.UI;

public class CoinButtonAction : MonoBehaviour
{
    [Header("Сколько монет добавлять по клику")]
    [SerializeField] private int coinsToAdd = 10;

    private Button myButton;

    private void Start()
    {
        myButton = GetComponent <   Button   > ();
        
        if (myButton != null)
        {
            myButton.onClick.AddListener(OnButtonClicked);
        }
        else
        {
            Debug.LogError("Эй, гений, повесь этот скрипт на объект с компонентом Button!", this);
        }
    }

    private void OnButtonClicked()
    {
        if (CoinManager.Instance != null)
        {
            CoinManager.Instance.AddCoins(coinsToAdd);
        }
        else
        {
            Debug.LogWarning("CoinManager не найден на сцене! Ты его вообще создал?");
        }
    }

    private void OnDestroy()
    {
        if (myButton != null)
        {
            myButton.onClick.RemoveListener(OnButtonClicked);
        }
    }
}