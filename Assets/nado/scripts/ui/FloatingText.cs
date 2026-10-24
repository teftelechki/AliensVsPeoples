using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))]
public class FloatingText : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 100f;
    [SerializeField] private float fadeSpeed = 2f;
    [SerializeField] private float lifetime = 1f;

    private TextMeshProUGUI textMesh;
    private Color textColor;
    private bool isInitialized = false;

    private void Awake()
    {
        if (textMesh == null)
        {
            textMesh = GetComponent(typeof(TextMeshProUGUI)) as TextMeshProUGUI;
        }
    }

    public void Setup(string text)
    {
        if (textMesh == null)
        {
            textMesh = GetComponent(typeof(TextMeshProUGUI)) as TextMeshProUGUI;
        }

        textMesh.text = text;
        textColor = textMesh.color;
        isInitialized = true;

        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        if (!isInitialized || textMesh == null) return;

        // Двигаем вверх
        transform.position += Vector3.up * moveSpeed * Time.deltaTime;

        // Плавно растворяем с ограничением до 0
        textColor.a = Mathf.Max(0f, textColor.a - fadeSpeed * Time.deltaTime);
        textMesh.color = textColor;
    }
}