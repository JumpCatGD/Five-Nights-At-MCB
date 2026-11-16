using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LocationSprite
{
    public LocationId Location;
    public Sprite Sprite;
}

[CreateAssetMenu(fileName = "TeacherAppearance", menuName = "Game/Teacher Appearance")]
public class TeacherAppearance : ScriptableObject
{
    [Tooltip("—прайт, если дл€ локации не назначен свой")]
    public Sprite defaultSprite;

    [Tooltip("—прайт преподавател€ дл€ каждой локации")]
    public List<LocationSprite> sprites = new();

    // —ловарь строитс€ во врем€ игры из списка, в файл он не сохран€етс€
    private Dictionary<LocationId, Sprite> map;

    public Sprite GetSprite(LocationId location)
    {
        if (map == null) Build();

        if (map.TryGetValue(location, out var sprite) && sprite != null)
            return sprite;

        return defaultSprite;
    }

    private void Build()
    {
        map = new Dictionary<LocationId, Sprite>();

        foreach (var entry in sprites)
        {
            if (entry.Sprite == null) continue;

            if (map.ContainsKey(entry.Location))
                Debug.LogWarning($"{name}: локаци€ {entry.Location} указана дважды, берЄтс€ последний спрайт", this);

            map[entry.Location] = entry.Sprite;
        }
    }

    private void OnValidate()
    {
        // ѕосле изменени€ в Inspector словарь нужно перестроить
        map = null;
    }
}