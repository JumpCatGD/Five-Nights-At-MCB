using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class LocationGraph : MonoBehaviour
{
    [SerializeField] private List<Location> locations = new();

    public IReadOnlyList<Location> Locations => locations;

    public Location Get(LocationId id) => locations.FirstOrDefault(l => l.Id == id);

    //ратчайший путь между локациями (поиск в ширину).
    public List<Location> FindPath(Location from, Location to)
    {
        if (from == null || to == null) return null;

        var previous = new Dictionary<Location, Location>();
        var visited = new HashSet<Location> { from };
        var queue = new Queue<Location>();
        queue.Enqueue(from);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == to) break;

            foreach (var next in current.Neighbors)
            {
                if (visited.Add(next))
                {
                    previous[next] = current;
                    queue.Enqueue(next);
                }
            }
        }

        if (!visited.Contains(to)) return null;

        var path = new List<Location>();
        for (var step = to; ; step = previous[step])
        {
            path.Add(step);
            if (step == from) break;
        }

        path.Reverse();
        return path;
    }

    [ContextMenu("Проверить симметрию связей")]
    public void ValidateSymmetry()
    {
        bool ok = true;

        foreach (var a in locations)
        {
            foreach (var b in a.Neighbors)
            {
                if (!b.IsConnectedTo(a))
                {
                    ok = false;
                    Debug.LogWarning($"{a.name} → {b.name} есть, а обратной связи нет", a);
                }
            }
        }

        if (ok) Debug.Log("Граф локаций: все связи двусторонние");
    }

    [ContextMenu("Проверить полноту графа")]
    public void ValidateCoverage()
    {
        foreach (LocationId id in System.Enum.GetValues(typeof(LocationId)))
        {
            int count = locations.Count(l => l.Id == id);
            if (count != 1)
                Debug.LogError($"LocationId.{id}: найдено {count} локаций, должна быть ровно 1", this);
        }

        Debug.Log("Проверка полноты графа завершена");
    }

    [ContextMenu("Тест: путь Цикловая → Кабинет игрока")]
    private void TestPath()
    {
        var path = FindPath(Get(LocationId.CycleRoom), Get(LocationId.PlayerOffice));

        Debug.Log(path == null
            ? "Путь не найден"
            : "Путь: " + string.Join(" → ", path.Select(l => l.DisplayName)));
    }
}
