using UnityEngine;
using System;
using System.Collections.Generic;

public enum LocationId
{
    CycleRoom,        // Цикловая (старт А, Б, В)
    Corridor4F,       // Коридор 4 этажа (центральный)
    Corridor2F,       // Коридор 2 этажа (центральный)
    Stairs1,          // Лестница 1 
    Stairs2,          // Лестница 2
    Stairs3,          // Лестница 3
    PassageLeft,      // Левый боковой проход (путь А)
    PassageRight,     // Правый боковой проход (путь Б)
    OfficeEntrance,   // Проём у кабинета игрока (единственный вход)
    PlayerOffice,     // Кабинет игрока
    Office413,        // Кабинет 413 (старт Г)
    Elevator4         // лифт на 4 этаже
}

// A - Лейко (Leiko), Б - Шаповалов (Shapovalov), В - Пруткина (Prutkina), Г - Кислюк (Kisluk)
public enum SpawnLetter
{
    Leiko,
    Shapovalov,
    Prutkina,
    Kisluk
}

[Serializable]
public class SpawnPoint
{
    public SpawnLetter Letter;
    public Transform Point;
}

public class Location : MonoBehaviour
{
    [SerializeField] private LocationId id;
    [SerializeField] private string displayName;
    [SerializeField] private List<Location> neighbors = new();
    [SerializeField] private List<SpawnPoint> spawnPoints = new();

    [Header("Появление преподавателя")]
    [Tooltip("Точка на полу, где появляется спрайт преподавателя. Если пусто, берётся центр объекта.")]
    [SerializeField] private Transform presenceAnchor;

    public Transform PresenceAnchor => presenceAnchor != null ? presenceAnchor : transform;
    public LocationId Id => id;
    public string DisplayName => displayName;
    public IReadOnlyList<Location> Neighbors => neighbors;

    public bool IsConnectedTo(Location other) => neighbors.Contains(other);

    public Transform GetSpawn(SpawnLetter letter)
    {
        foreach (var spawn in spawnPoints)
        {
            if (spawn.Letter == letter && spawn.Point != null)
                return spawn.Point;
        }

        Debug.LogWarning($"В локации {name} нет спавн-точки {letter}", this);
        return null;
    }

    // Линии между соседями видны в сцене (Scene View), это удобно для проверки графа
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        foreach (var n in neighbors)
        {
            if (n != null)
                Gizmos.DrawLine(transform.position, n.transform.position);
        }

        Gizmos.color = Color.cyan;
        foreach (var s in spawnPoints)
        {
            if (s.Point != null)
                Gizmos.DrawWireSphere(s.Point.position, 0.2f);
        }
    }

    //Где показать преподавателя: на спавн-точке, если она есть, иначе в точке появления.
    public Vector3 GetPresencePosition(SpawnLetter letter)
    {
        foreach (var s in spawnPoints)
        {
            if (s.Letter == letter && s.Point != null)
                return s.Point.position;
        }

        return PresenceAnchor.position;
    }
}
