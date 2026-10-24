using UnityEngine;
using Unity.Netcode;

public class GrenadeItem : MonoBehaviour
{
    public enum ItemType { Grenade, Medkit, Wing }

    [Header("Item Settings")]
    public ItemType itemType = ItemType.Grenade;

    private void OnTriggerEnter(Collider other)
    {
        WeaponManager weaponManager = other.GetComponent<WeaponManager>();
        if (weaponManager != null)
        {
            NetworkObject playerNetObj = other.GetComponentInParent<NetworkObject>();

            // Если игра запущена по сети
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                // Подбирать может только локальный владелец персонажа
                if (playerNetObj != null && playerNetObj.IsOwner)
                {
                    // Отправляем запрос на сервер через собственный WeaponManager игрока
                    weaponManager.AddItemServerRpc((int)itemType);

                    // Удаляем предмет с экрана
                    Destroy(gameObject);
                }
            }
            else
            {
                // Офлайн режим
                if (itemType == ItemType.Grenade) weaponManager.AddGrenade();
                else if (itemType == ItemType.Medkit) weaponManager.AddMedkit();
                else if (itemType == ItemType.Wing) weaponManager.AddWing();

                Destroy(gameObject);
            }
        }
    }
}