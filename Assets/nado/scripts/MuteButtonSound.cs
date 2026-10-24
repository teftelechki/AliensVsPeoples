using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class MuteButtonSound : MonoBehaviour
{
    public enum SoundType
    {
        None, // Без звука
        Buy   // Звук покупки
    }

    [Header("Audio Customization")]
    public SoundType soundType = SoundType.None;

    private void Start()
    {
        ApplySoundOverride();
    }

    public void ApplySoundOverride()
    {
        Button btn = GetComponent<   Button   >();
        if (AudioManager.Instance == null || btn == null) return;

        // Снимаем дефолтный звук клика, если AudioManager успел его повесить
        btn.onClick.RemoveListener(AudioManager.Instance.PlayButtonClick);
        btn.onClick.RemoveListener(AudioManager.Instance.PlayBuyClick);

        // Вешаем нужный вариант в зависимости от выбора в инспекторе
        switch (soundType)
        {
            case SoundType.None:
                // Ничего не вешаем — кнопка молчит
                break;

            case SoundType.Buy:
                btn.onClick.AddListener(AudioManager.Instance.PlayBuyClick);
                break;
        }
    }
}