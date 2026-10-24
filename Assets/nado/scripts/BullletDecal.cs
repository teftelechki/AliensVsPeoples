using UnityEngine;
using System.Collections;

public class BulletDecal : MonoBehaviour
{
    [Header("Timings")]
    public float lifetime = 60f;      // Сколько секунд декаль висит полностью видимой (1 минута)
    public float fadeDuration = 1f;   // За сколько секунд она плавно исчезает (1 секунда)

    private Renderer decalRenderer;
    private Material decalMaterial;
    private Color originalColor;

    // Переменные для следования за объектом
    private Transform targetTransform;
    private Vector3 localPositionOffset;
    private Quaternion localRotationOffset;

    public void Initialize(Transform target)
    {
        targetTransform = target;
        if (targetTransform != null)
        {
            // Сохраняем позицию и поворот относительно объекта без учета его масштаба
            localPositionOffset = targetTransform.InverseTransformPoint(transform.position);
            localRotationOffset = Quaternion.Inverse(targetTransform.rotation) * transform.rotation;
        }
    }

    void Start()
    {
        decalRenderer = GetComponent<Renderer>();

        if (decalRenderer != null)
        {
            // Создаем копию материала, чтобы не менять альфу у всего префайба глобально
            decalMaterial = decalRenderer.material;
            originalColor = decalMaterial.color;
        }

        StartCoroutine(FadeAndDestroy());
    }

    private void LateUpdate()
    {
        // Если объект пропал (уничтожен) или выключен, мгновенно стираем декаль без анимаций
        if (targetTransform == null || !targetTransform.gameObject.activeInHierarchy)
        {
            Destroy(gameObject);
            return;
        }

        // Обновляем позицию с учетом движения/вращения цели
        transform.position = targetTransform.TransformPoint(localPositionOffset);
        transform.rotation = targetTransform.rotation * localRotationOffset;
    }

    IEnumerator FadeAndDestroy()
    {
        // 1. Ждем заданное время (lifetime)
        yield return new WaitForSeconds(lifetime);

        if (decalMaterial != null)
        {
            float timer = 0f;

            // 2. Плавно снижаем альфу с исходного значения до 0
            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                float progress = timer / fadeDuration;

                Color newColor = originalColor;
                newColor.a = Mathf.Lerp(originalColor.a, 0f, progress);
                decalMaterial.color = newColor;

                yield return null;
            }
        }

        // 3. Полностью удаляем объект по истечении времени таймера
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        // Очищаем созданный материал из памяти, чтобы не было утечек
        if (decalMaterial != null)
        {
            Destroy(decalMaterial);
        }
    }
}