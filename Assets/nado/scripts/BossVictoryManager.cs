using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class BossVictoryManager : MonoBehaviour
{
    [Header("Ссылки")]
    public BossAI bossAI;
    public GameObject transitionTriggerObject; // Тот самый объект, который активируется после 1-й катсцены
    public GameObject player; // Ссылка на игрока (чтобы забрать/вернуть управление)

    [Header("Настройки 1-й катсцены (Улет босса)")]
    public Animator bossAnimator; // Аниматор босса, где проиграется анимация улета
    public string flyAwayAnimationName = "BossFlyAway"; 
    public float flyAwayDuration = 4f; // Сколько длится анимация улета

    [Header("Настройки 2-й катсцены и финала")]
    public GameObject secondCutsceneCamera; // Камера для 2-й катсцены (если нужна)
    public float finalSceneDelay = 3f; // Задержка перед загрузкой финальной сцены
    public string nextSceneName = "WinScene";

    private bool isVictorySequenceStarted = false;

    void Update()
    {
        // Проверяем, побежден ли босс (например, здоровье <= 0)
        if (!isVictorySequenceStarted && bossAI != null)
        {
            Health hp = bossAI.GetComponent<Health>();
            if (hp != null && hp.currentHealth <= 0)
            {
                StartCoroutine(StartFirstCutscene());
                isVictorySequenceStarted = true;
            }
        }
    }

    // --- 1. ПЕРВАЯ КАТСЦЕНА: Босс улетает ---
    IEnumerator StartFirstCutscene()
    {
        // 1. Отключаем боевой ИИ босса
        bossAI.DisableBoss();

        // 2. Забираем управление у игрока (выключаем скрипты движения/оружия)
        SetPlayerControl(false);

        // 3. Запускаем анимацию улета через Animator
        if (bossAnimator != null)
        {
            bossAnimator.SetTrigger("FlyAway"); // Или Play(flyAwayAnimationName);
        }

        // Ждем, пока босс "улетает"
        yield return new WaitForSeconds(flyAwayDuration);

        // Полностью прячем босса
        bossAI.gameObject.SetActive(false);

        // 4. Возвращаем управление игроку
        SetPlayerControl(true);

        // 5. Активируем отдельный объект на сцене, который должен коснуться игрок
        if (transitionTriggerObject != null)
        {
            transitionTriggerObject.SetActive(true);
        }
    }

    // --- 2. ВТОРАЯ КАТСЦЕНА: Игрок коснулся объекта ---
    public void TriggerSecondCutsceneAndEnd()
    {
        StartCoroutine(SecondCutsceneRoutine());
    }

    IEnumerator SecondCutsceneRoutine()
    {
        // Снова забираем управление на время финальной катсцены
        SetPlayerControl(false);

        // Включаем специальную камеру катсцены, если она есть
        if (secondCutsceneCamera != null)
        {
            secondCutsceneCamera.SetActive(true);
        }

        // Здесь можно запустить анимацию, диалог или просто подождать
        yield return new WaitForSeconds(finalSceneDelay);

        // Загружаем финальную сцену
        SceneManager.LoadScene(nextSceneName);
    }

    void SetPlayerControl(bool isEnabled)
    {
        if (player == null) return;

        // Отключаем/включаем скрипты управления игроком (например, RigidbodyPlayer, шутинг и т.д.)
        // Пример для стандартных компонентов:
        var scripts = player.GetComponents<MonoBehaviour>();
        foreach (var script in scripts)
        {
            if (script != this) // Не отключаем этот менеджер
            {
                script.enabled = isEnabled;
            }
        }

        // Если у игрока есть CharacterController или Rigidbody, можно занулить скорость
        if (player.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.linearVelocity = Vector3.zero;
        }
    }
}