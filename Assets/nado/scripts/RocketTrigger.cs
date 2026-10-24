using UnityEngine;

public class RocketTrigger : MonoBehaviour
{
    public BossVictoryManager victoryManager;

    private void OnTriggerEnter(Collider other)
    {
        // Проверяем, что это именно игрок
        Health hp = other.GetComponent<Health>();
        if (hp != null && hp.isPlayer)
        {
            // Отключаем этот триггер, чтобы не сработало дважды
            gameObject.SetActive(false);

            if (victoryManager != null)
            {
                victoryManager.TriggerSecondCutsceneAndEnd();
            }
        }
    }
}