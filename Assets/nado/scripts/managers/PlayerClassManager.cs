using UnityEngine;
using System.Collections;

public class PlayerClassManager : MonoBehaviour
{
    public string playerClass = "none";

    private RigidbodyPlayer moveScript;
    private WeaponManager weaponScript;
    private Health healthScript; 

    void Awake()
    {
        moveScript = GetComponent<        RigidbodyPlayer        >();
        weaponScript = GetComponent<        WeaponManager        >();
        healthScript = GetComponent<        Health        >();

        if (GameManager.Instance != null)
        {
            playerClass = GameManager.Instance.chosenClass.ToLower();
        }
    }

    void Start()
    {
        ApplyClassStats();

        if (playerClass == "medic")
        {
            StartCoroutine(MedicRoutine());
        }
    }

    void ApplyClassStats()
    {
        switch (playerClass)
        {
            case "medic":
                break;

            case "engeneer": 
                break;

            case "speedrunner":
                if (moveScript != null)
                {
                    moveScript.moveSpeed += 5f; 
                    moveScript.maxSpeedBonus *= 2f;
                }
                if (healthScript != null)
                {
                    healthScript.ModifyMaxHealth(-10f);
                }
                break;

            case "rock":
                if (moveScript != null)
                {
                    moveScript.moveSpeed -= 3f; 
                    if (moveScript.moveSpeed < 1f) moveScript.moveSpeed = 1f; 
                }
                if (healthScript != null)
                {
                    healthScript.ModifyMaxHealth(10f); 
                }
                break;

            case "summoner":
                break;

            case "none":
            default:
                break;
        }

        Debug.Log("Применен класс: " + playerClass);
    }

    IEnumerator MedicRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(20f);

            if (weaponScript != null)
            {
                weaponScript.AddMedkit(); 
                Debug.Log("Медик получил +1 аптечку!");
            }
        }
    }
}