using System;
using System.Collections.Generic;
using UnityEngine;

// Управляет подходами к кабинету (FR-08, FR-09).
// Работает с логическими локациями, а не с координатами: спрайты не двигаются между точками.
public class ApproachController : MonoBehaviour
{
    [Tooltip("Подходы к кабинету: PassageLeft, PassageRight, OfficeEntrance")]
    [SerializeField] private List<Location> approaches = new();

    const int MaxTeachersOnLocation = 2;

    // Кто сейчас занимает подход. На одной локации могут стоять двое.
    private readonly Dictionary<Location, List<Teacher>> occupied = new();

    //Преподаватель перешёл в локацию рядом с подходом или в сам подход.
    public event Action<Teacher, Location> TeacherNearApproach;

    public bool IsApproach(Location loc) => loc != null && approaches.Contains(loc);

    public bool IsOccupied(Location loc) => loc != null && occupied.ContainsKey(loc);

    //Занять подход. На одной локации помещаются двое, третий ждёт.
    public bool TryOccupy(Location loc, Teacher teacher)
    {
        if (!IsApproach(loc)) return true;

        if (!occupied.TryGetValue(loc, out List<Teacher> holders))
        {
            holders = new List<Teacher>();
            occupied[loc] = holders;
        }

        holders.RemoveAll(item => item == null);
        if (holders.Contains(teacher)) return true;
        if (holders.Count >= MaxTeachersOnLocation) return false;

        holders.Add(teacher);
        return true;
    }

    //Освободить подход, если он принадлежит этому преподавателю
    public void Release(Location loc, Teacher teacher)
    {
        if (loc == null || !occupied.TryGetValue(loc, out List<Teacher> holders))
            return;

        holders.Remove(teacher);
        if (holders.Count == 0)
            occupied.Remove(loc);
    }

    //Освободить все подходы этого преподавателя (например, при новой ночи)
    public void ReleaseAllOf(Teacher teacher)
    {
        var mine = new List<Location>();
        foreach (var pair in occupied)
        {
            if (pair.Value.Contains(teacher)) mine.Add(pair.Key);
        }

        foreach (var loc in mine)
            Release(loc, teacher);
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