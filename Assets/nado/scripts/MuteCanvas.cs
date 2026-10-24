using UnityEngine;
using UnityEngine.UI;

public class MuteCanvas : MonoBehaviour
{
    private void Start()
    {
        MuteAllChildButtons();
    }

    public void MuteAllChildButtons()
    {
        if (AudioManager.Instance == null) return;

        // Находит ВСЕ кнопки внутри этого Canvas/Панели (включая дочерние объекты)
        Button[] childButtons = GetComponentsInChildren<   Button   >(true);

        foreach (Button btn in childButtons)
        {
            btn.onClick.RemoveListener(AudioManager.Instance.PlayButtonClick);
            btn.onClick.RemoveListener(AudioManager.Instance.PlayBuyClick);
        }
    }
}