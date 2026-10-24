using UnityEngine;
using TMPro;
using System.Collections.Generic;
using Unity.Netcode;

public class ClassSelector : NetworkBehaviour
{
    public TMP_Dropdown dropdown;

    private void OnEnable()
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;
        UpdateDropdownOptions();
    }

    private void Start()
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;

        if (dropdown != null)
        {
            dropdown.onValueChanged.RemoveAllListeners();
            dropdown.onValueChanged.AddListener(OnDropdownValueChanged);
            UpdateDropdownOptions();
        }
    }

    public void UpdateDropdownOptions()
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;
        if (dropdown == null || GameManager.Instance == null) return;

        dropdown.ClearOptions();

        List<string> options = new List<string>();
        int selectedIndex = 0;

        for (int i = 0; i < GameManager.Instance.unlockedClasses.Count; i++)
        {
            string cls = GameManager.Instance.unlockedClasses[i];
            
            // Превращаем "medic" в "Medic" для красивого отображения в UI
            string displayName = Capitalize(cls);
            options.Add(displayName);

            if (cls.ToLower() == GameManager.Instance.chosenClass.ToLower())
            {
                selectedIndex = i;
            }
        }

        dropdown.AddOptions(options);
        dropdown.value = selectedIndex;
        dropdown.RefreshShownValue();

        SetClass(dropdown.value);
    }

    void OnDropdownValueChanged(int index)
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;
        SetClass(index);
    }

    void SetClass(int index)
    {
        if (!NetUtil.IsOwnerOrOffline(this)) return;
        if (dropdown == null || dropdown.options.Count == 0) return;

        string selectedClass = dropdown.options[index].text.ToLower();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.chosenClass = selectedClass;
            Debug.Log("Выбран класс: " + selectedClass);
        }
    }

    // Вспомогательный метод для перевода первой буквы в верхний регистр
    private string Capitalize(string str)
    {
        if (string.IsNullOrEmpty(str)) return str;
        if (str.Length == 1) return str.ToUpper();
        return char.ToUpper(str[0]) + str.Substring(1).ToLower();
    }
}