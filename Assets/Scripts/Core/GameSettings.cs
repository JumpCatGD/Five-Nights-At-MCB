using UnityEngine;

[CreateAssetMenu(fileName = "GameSettings", menuName = "Scriptable Objects/GameSettings")]
public class GameSettings : ScriptableObject
{
    [Header("НОЧИ (6 ночей)")]
    [Min(1)] public int totalNights = 6;
    [Min(1)] public int startingNight = 1;

    [Header("Время")]
    [Tooltip("Реальных секунд на один игровой час. По ТЗ: 60–90. Для быстрой отладки можно временно поставить 5, но перед сборкой вернуть.")]
    [Min(1f)] public float secondsPerGameHour = 60f;

    [Tooltip("Игровых часов в ночи: 00:00 -> 06:00 = 6")]
    [Min(1)] public int hoursPerNight = 6;

    [Header("Случайность")]
    [Tooltip("0 = каждый запуск случайный. Любое другое число даёт воспроизводимое поведение противников для тестов баланса.")]
    public int randomSeed = 0;

    [Header("Сцены")]
    public string menuSceneName = "Menu";
    public string nightSceneName = "Night";

    private void OnValidate()
    {
        if (secondsPerGameHour < 60f || secondsPerGameHour > 90f)
            Debug.LogWarning("secondsPerGameHour вне диапазона ТЗ (60–90 сек). Перед сборкой верните значение.", this);
    }
}
