using System;
using System.Collections.Generic;
using UnityEngine;

// Управляет подходами к кабинету (FR-08, FR-09).
// Работает с логическими локациями, а не с координатами: спрайты не двигаются между точками.
public class ApproachController : MonoBehaviour
{
    [Tooltip("Подходы к кабинету: PassageLeft, PassageRight, OfficeEntrance")]
    [SerializeField] private List<Location> approaches = new();

    // Какой преподаватель сейчас занимает (или резервирует) подход
    private readonly Dictionary<Location, Teacher> occupied = new();

    //Преподаватель перешёл в локацию рядом с подходом или в сам подход.
    public event Action<Teacher, Location> TeacherNearApproach;

    public bool IsApproach(Location loc) => loc != null && approaches.Contains(loc);

    public bool IsOccupied(Location loc) => loc != null && occupied.ContainsKey(loc);

    //Занять подход. Возвращает false, если его уже занял другой преподаватель
    public bool TryOccupy(Location loc, Teacher teacher)
    {
        if (!IsApproach(loc)) return true;

        if (occupied.TryGetValue(loc, out var holder) && holder != teacher)
            return false;

        occupied[loc] = teacher;
        return true;
    }

    //Освободить подход, если он принадлежит этому преподавателю
    public void Release(Location loc, Teacher teacher)
    {
        if (loc != null && occupied.TryGetValue(loc, out var holder) && holder == teacher)
            occupied.Remove(loc);
    }

    //Освободить все подходы этого преподавателя (например, при новой ночи)
    public void ReleaseAllOf(Teacher teacher)
    {
        var mine = new List<Location>();
        foreach (var pair in occupied)
        {
            if (pair.Value == teacher) mine.Add(pair.Key);
        }

        foreach (var loc in mine)
            occupied.Remove(loc);
    }

    //Вызывается, когда преподаватель появился в локации
    public void NotifyStep(Teacher teacher, Location loc)
    {
        if (IsApproach(loc) || IsNextToApproach(loc))
            TeacherNearApproach?.Invoke(teacher, loc);
    }

    private bool IsNextToApproach(Location loc)
    {
        foreach (var n in loc.Neighbors)
        {
            if (IsApproach(n)) return true;
        }

        return false;
    }
}