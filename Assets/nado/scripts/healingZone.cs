using UnityEngine;
using System.Collections;
using Unity.Netcode;

public class HealingZone : NetworkBehaviour
{
    [Header("Настройки")]
    public bool isDamage = false;        
    public float healAmount = 1f;        
    public float healInterval = 2f;      

    // Вместо List используем ArrayList — ему скобки НЕ НУЖНЫ
    private ArrayList targetsInside = new ArrayList();

    void Start()
    {
        StartCoroutine(HealingRoutine());
    }

    IEnumerator HealingRoutine()
    {
        WaitForSeconds wait = new WaitForSeconds(healInterval);

        while (true)
        {
            yield return wait;

            // Используем стандартную проверку IsServer (так как это NetworkBehaviour) или проверяем через NetworkManager
            if (!IsServer && NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsServer) 
            {
                continue;
            }

            for (int i = targetsInside.Count - 1; i >= 0; i--)
            {
                // Используем правильный синтаксис <        T        >
                Health hp = targetsInside[i] as Health;

                if (hp != null)
                {
                    if (isDamage)
                    {
                        hp.TakeDamage(healAmount);
                    }
                    else
                    {
                        hp.Heal(healAmount);
                    }
                }
                else
                {
                    targetsInside.RemoveAt(i);
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Используем синтаксис <        T        > вместо typeof()
        Health healthComponent = other.GetComponent<        Health        >();
        if (healthComponent == null)
        {
            healthComponent = other.GetComponentInParent<        Health        >();
        }

        if (healthComponent != null)
        {
            if (!targetsInside.Contains(healthComponent))
            {
                targetsInside.Add(healthComponent);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Используем синтаксис <        T        > вместо typeof()
        Health healthComponent = other.GetComponent<        Health        >();
        if (healthComponent == null)
        {
            healthComponent = other.GetComponentInParent<        Health        >();
        }

        if (healthComponent != null)
        {
            if (targetsInside.Contains(healthComponent))
            {
                targetsInside.Remove(healthComponent);
            }
        }
    }
}