using UnityEngine;

[CreateAssetMenu(fileName = "GameSettings", menuName = "Game/Game Settings")]
public class GameSettings : ScriptableObject
{
    [Header("Ночи (FR-03)")]
    [Min(1)] public int totalNights = 5;
    [Min(1)] public int startingNight = 1;

    [Header("Время (FR-01)")]
    [Min(1f)] public float secondsPerGameHour = 60f;
    [Min(1)] public int hoursPerNight = 6;

    [Header("Случайность (NFR-03)")]
    public int randomSeed = 0;

    [Header("Противники: агрессия (FR-05)")]
    [Tooltip("Индекс 0 = ночь 1. Значения от 0 до 20. Баланс временный.")]
    public int[] aggressionByNight = { 3, 6, 9, 12, 15, 18 };

    [Tooltip("Реальных секунд между решениями о ходе")]
    [Min(0.1f)] public float moveDecisionInterval = 5f;

    [Tooltip("Реальных секунд на переход в соседнюю локацию")]
    [Min(0.1f)] public float travelTimePerRoom = 2f;

    [Tooltip("Сколько секунд преподаватель стоит у двери перед атакой")]
    [Min(0f)] public float doorWaitSeconds = 3f;

    [Header("Преподаватель Г (FR-10)")]
    [Tooltip("Сколько секунд без просмотра камеры 413 до начала побега")]
    [Min(1f)] public float cameraNeglectSeconds = 30f;

    [Tooltip("Во сколько раз Г бегает быстрее обычного шага")]
    [Min(1f)] public float watcherSpeedMultiplier = 2f;

    [Header("Сцены")]
    public string menuSceneName = "Menu";
    public string nightSceneName = "Night";

    //Агрессия для номера ночи, в диапазоне 0–20.
    public int GetAggression(int nightNumber)
    {
        if (aggressionByNight == null || aggressionByNight.Length == 0) return 0;

        int index = Mathf.Clamp(nightNumber - 1, 0, aggressionByNight.Length - 1);
        return Mathf.Clamp(aggressionByNight[index], 0, 20);
    }

    private void OnValidate()
    {
        if (secondsPerGameHour < 60f || secondsPerGameHour > 90f)
            Debug.LogWarning("secondsPerGameHour вне диапазона ТЗ (60–90 сек). Перед сборкой верните значение.", this);
    }
}