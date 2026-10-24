using UnityEngine;

public class HeadshotReceiver : MonoBehaviour
{
    [Header("Настройки урона в голову")]
    public float headshotDamage = 35f; // Фиксированный урон, который нанесется боссу

    private Health bossHealth;

    void Start()
    {
        // Ищем компонент Health на главном (родительском) объекте босса
        bossHealth = GetComponentInParent<Health>();

        if (bossHealth == null)
        {
            Debug.LogError("HeadshotReceiver не смог найти компонент Health на родителе!", gameObject);
        }
    }

    // Этот метод твоя пуля/оружие будет вызывать при попадании в коллайдер головы
    public void TakeDamage(float amount, float healOnKill = 1f)
    {
        if (bossHealth != null)
        {
            // Наносим фиксированное значение урона, игнорируя входящий amount от пули
            bossHealth.TakeDamage(headshotDamage, healOnKill);
        }
    }
}