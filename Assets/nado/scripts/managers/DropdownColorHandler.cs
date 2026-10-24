using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class DropdownColorHandler : MonoBehaviour, IPointerClickHandler
{
    [Header("Компонент изображения плашки")]
    public Image targetImage;

    [Header("Свои цвета для пунктов (если пусто, берутся из DifficultyManager)")]
    public Color[] customItemColors;

    [Header("Настройки прозрачности")]
    [Range(0f, 1f)]
    public float itemAlpha = 1f;

    private TMP_Dropdown tmpDropdown;
    private Dropdown legacyDropdown;

    private void Awake()
    {
        tmpDropdown = GetComponent<TMP_Dropdown>();
        legacyDropdown = GetComponent<Dropdown>();

        if (targetImage == null)
        {
            targetImage = GetComponent<Image>();
        }
    }

    private void Start()
    {
        // Переподписываем слушатель OnValueChanged на актуальный Instance
        if (tmpDropdown != null)
        {
            tmpDropdown.onValueChanged.RemoveAllListeners();
            tmpDropdown.onValueChanged.AddListener(OnDropdownValueChanged);

            // Синхронизируем состояние Dropdown с сохраненной сложностью
            if (DifficultyManager.Instance != null)
            {
                tmpDropdown.SetValueWithoutNotify((int)DifficultyManager.Instance.currentDifficulty);
            }
            UpdateColor(tmpDropdown.value);
        }
        else if (legacyDropdown != null)
        {
            legacyDropdown.onValueChanged.RemoveAllListeners();
            legacyDropdown.onValueChanged.AddListener(OnDropdownValueChanged);

            if (DifficultyManager.Instance != null)
            {
                legacyDropdown.SetValueWithoutNotify((int)DifficultyManager.Instance.currentDifficulty);
            }
            UpdateColor(legacyDropdown.value);
        }
    }

    public void OnDropdownValueChanged(int index)
    {
        if (DifficultyManager.Instance != null)
        {
            DifficultyManager.Instance.SetDifficulty(index);
        }
        UpdateColor(index);
    }

    private void UpdateColor(int index)
    {
        Color[] colors = GetColors();
        if (colors != null && targetImage != null && index >= 0 && index < colors.Length)
        {
            Color c = colors[index];
            c.a = 1f;
            targetImage.color = c;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        CancelInvoke(nameof(ColorizeItems));
        Invoke(nameof(ColorizeItems), 0.02f);
    }

    private void ColorizeItems()
    {
        Transform dropdownList = transform.Find("Dropdown List");
        if (dropdownList == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                dropdownList = canvas.transform.Find("Dropdown List");
            }
        }

        if (dropdownList == null) return;

        Transform content = dropdownList.Find("Viewport/Content");
        if (content == null) return;

        Color[] colors = GetColors();
        if (colors == null || colors.Length == 0) return;

        int itemIndex = 0;

        for (int i = 0; i < content.childCount; i++)
        {
            Transform item = content.GetChild(i);

            if (!item.gameObject.activeSelf || item.name == "Item") continue;

            Image[] itemImages = item.GetComponentsInChildren<Image>(true);

            if (itemIndex < colors.Length)
            {
                Color c = colors[itemIndex];
                c.a = itemAlpha;

                foreach (Image img in itemImages)
                {
                    if (img.gameObject.name.Contains("Checkmark")) continue;
                    img.color = c;
                }
            }

            itemIndex++;
        }
    }

    private Color[] GetColors()
    {
        if (customItemColors != null && customItemColors.Length > 0)
        {
            return customItemColors;
        }
        if (DifficultyManager.Instance != null)
        {
            return DifficultyManager.Instance.difficultyColors;
        }
        return null;
    }
}