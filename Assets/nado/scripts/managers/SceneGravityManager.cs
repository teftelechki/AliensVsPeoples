using UnityEngine;

public class SceneGravityManager : MonoBehaviour
{
    [Tooltip("Значение гравитации для этой сцены (для Луны обычно около -1.62)")]
    [SerializeField] private Vector3 sceneGravity = new Vector3(0, -1.62f, 0);

    void Awake()
    {
        // Устанавливаем гравитацию при загрузке этой сцены
        Physics.gravity = sceneGravity;
    }
}