using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Подгружает сцену Night и показывает её живые камеры вместе с преподавателями.
public class NightCameraFeed : MonoBehaviour
{
    public static NightCameraFeed Instance { get; private set; }

    static readonly LocationId[] Cameras =
    {
        LocationId.CycleRoom,
        LocationId.PassageRight,
        LocationId.PassageLeft,
        LocationId.Elevator4,
        LocationId.Corridor2F,
        LocationId.Corridor4F,
        LocationId.OfficeEntrance,
        LocationId.Office413,
        LocationId.Stairs2,
        LocationId.Stairs1,
        LocationId.Stairs3
    };

    readonly Dictionary<LocationId, Location> locations = new();
    readonly List<Teacher> teachers = new();

    int index;
    bool open;
    bool ready;

    public bool IsReady => ready;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartWithOffice()
    {
        if (SceneManager.GetActiveScene().name != "MainGame")
            return;

        Ensure();
    }

    public static NightCameraFeed Ensure()
    {
        if (Instance != null) return Instance;

        var host = new GameObject("NightCameraFeed");
        return host.AddComponent<NightCameraFeed>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;

        Scene night = SceneManager.GetSceneByName("Night");
        if (night.isLoaded)
            Bind(night);
        else
            SceneManager.LoadScene("Night", LoadSceneMode.Additive);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Night")
            Bind(scene);
    }

    void LateUpdate()
    {
        if (!ready) return;

        LocationId viewed = Cameras[index];
        foreach (Teacher teacher in teachers)
        {
            if (teacher == null) continue;
            bool here = open && teacher.Current != null && teacher.Current.Id == viewed;
            teacher.SetVisibleOnMonitor(here);
        }
    }

    public void Open()
    {
        open = true;
        if (!ready) return;

        HideStaticMonitor();
        ShowCurrent();
    }

    public void Close()
    {
        open = false;
        if (!ready) return;

        foreach (Location location in locations.Values)
            SetRoomVisible(location, false);

        var player = FindAnyObjectByType<PlayerStatusStub>();
        if (player != null)
            player.SetMonitor(false, Cameras[index]);
    }

    public void Step(int delta)
    {
        index = (index + delta) % Cameras.Length;
        if (index < 0) index += Cameras.Length;
        if (open && ready)
            ShowCurrent();
    }

    void Bind(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.CompareTag("MainCamera") || root.name == "Darkness")
                root.SetActive(false);
        }

        locations.Clear();
        foreach (Location location in FindObjectsByType<Location>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            locations[location.Id] = location;
            SetRoomVisible(location, false);
        }

        teachers.Clear();
        teachers.AddRange(FindObjectsByType<Teacher>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
        ready = locations.Count > 0;

        if (open)
            Open();
    }

    void ShowCurrent()
    {
        LocationId id = Cameras[index];
        foreach (var pair in locations)
            SetRoomVisible(pair.Value, pair.Key == id);

        if (!locations.TryGetValue(id, out Location room))
            return;

        Frame(room);

        var player = FindAnyObjectByType<PlayerStatusStub>();
        if (player != null)
            player.SetMonitor(true, id);
    }

    static void SetRoomVisible(Location location, bool visible)
    {
        SpriteRenderer renderer = location.GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.enabled = visible;
    }

    static void HideStaticMonitor()
    {
        CameraViewSwitcher switcher = FindAnyObjectByType<CameraViewSwitcher>();
        if (switcher == null) return;

        SpriteRenderer renderer = switcher.GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.enabled = false;
    }

    static void Frame(Location room)
    {
        Camera camera = Camera.main;
        SpriteRenderer renderer = room.GetComponent<SpriteRenderer>();
        if (camera == null || !camera.orthographic || renderer == null || renderer.sprite == null)
            return;

        Bounds bounds = renderer.bounds;
        Vector3 position = camera.transform.position;
        position.x = bounds.center.x;
        position.y = bounds.center.y;
        camera.transform.position = position;
        camera.orthographicSize = Mathf.Min(
            bounds.extents.y,
            bounds.extents.x / Mathf.Max(camera.aspect, 0.01f)) * 0.99f;
    }
}
