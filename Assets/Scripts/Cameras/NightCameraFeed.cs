using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Подгружает сцену Night и показывает её живые камеры вместе с преподавателями.
public class NightCameraFeed : MonoBehaviour
{
    const float MoveStaticSeconds = 0.28f;
    const float MoveStaticFadeSeconds = 0.1f;

    public static NightCameraFeed Instance { get; private set; }

    // Кнопки Cam 1..11. Комнаты и позы не переставлять: номер камеры — только этот порядок.
    static readonly LocationId[] Cameras =
    {
        LocationId.CycleRoom,      // 1 компьютерный класс
        LocationId.Office413,      // 2 кабинет
        LocationId.Elevator4,      // 3 лифт
        LocationId.PassageRight,   // 4 коридор
        LocationId.PassageLeft,    // 5 коридор
        LocationId.Stairs1,        // 6 лестница
        LocationId.Stairs2,        // 7 лестница
        LocationId.Stairs3,        // 8 лестница
        LocationId.Corridor4F,     // 9 холл
        LocationId.Corridor2F,     // 10 холл у щитка
        LocationId.OfficeEntrance, // 11 проём у лифта
    };

    readonly Dictionary<LocationId, Location> locations = new();
    readonly List<Teacher> teachers = new();
    readonly Dictionary<Teacher, LocationId> teacherLocations = new();
    readonly Dictionary<LocationId, float> moveStaticUntil = new();

    struct RoomPose
    {
        public Transform Transform;
        public Vector3 LocalPosition;
        public Quaternion LocalRotation;
        public Vector3 LocalScale;
        public bool Saved;
    }

    int index;
    bool open;
    bool ready;
    RoomPose shifted;
    CameraStaticOverlay staticOverlay;
    EdgeCameraPan officePan;
    readonly HashSet<Teacher> seenOnCamera = new();

    public bool IsReady => ready;
    public int CurrentIndex => index;
    public LocationId CurrentLocation => Cameras[index];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RegisterOfficeScene()
    {
        SceneManager.sceneLoaded -= OnOfficeSceneLoaded;
        SceneManager.sceneLoaded += OnOfficeSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartWithOffice()
    {
        if (SceneManager.GetActiveScene().name == "MainGame")
            Ensure();
    }

    static void OnOfficeSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainGame")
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
        staticOverlay = gameObject.AddComponent<CameraStaticOverlay>();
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

        if (officePan == null)
            officePan = FindAnyObjectByType<EdgeCameraPan>();

        LocationId viewed = Cameras[index];
        SpriteRenderer office = null;
        int doorSlot = 0;
        foreach (Teacher teacher in teachers)
        {
            if (teacher == null) continue;

            if (teacher.Current != null)
            {
                LocationId current = teacher.Current.Id;
                if (teacherLocations.TryGetValue(teacher, out LocationId previous)
                    && previous != current)
                    MarkMove(previous, current);
                teacherLocations[teacher] = current;
            }

            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            {
                teacher.SetVisibleOnMonitor(false);
                continue;
            }

            if (!open && teacher.IsInDoor)
            {
                if (office == null)
                {
                    GameObject officeObject = GameObject.Find("main_office");
                    office = officeObject != null ? officeObject.GetComponent<SpriteRenderer>() : null;
                }

                if (office != null && office.enabled && officePan != null
                    && officePan.IsDoorLightOn
                    && (BatteryEnergy.Instance == null || BatteryEnergy.Instance.HasPower))
                {
                    teacher.ShowInOfficeDoor(office, doorSlot);
                    doorSlot++;
                    continue;
                }
            }

            bool here = open && IsWatching(teacher, viewed);
            if (here && !seenOnCamera.Contains(teacher))
            {
                seenOnCamera.Add(teacher);
                if (staticOverlay != null)
                    staticOverlay.Burst(0.14f);
            }
            else if (!here)
            {
                seenOnCamera.Remove(teacher);
            }

            teacher.SetVisibleOnMonitor(here);
        }

        if (staticOverlay != null)
        {
            bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
            float moveStatic = 0f;
            if (moveStaticUntil.TryGetValue(viewed, out float until))
                moveStatic = Mathf.Clamp01((until - Time.unscaledTime) / MoveStaticFadeSeconds);
            staticOverlay.Present(open && playing, moveStatic);
        }
    }

    void MarkMove(LocationId from, LocationId to)
    {
        float until = Time.unscaledTime + MoveStaticSeconds;
        foreach (LocationId camera in Cameras)
        {
            if (camera != from && camera != to)
                continue;
            moveStaticUntil[camera] = until;
        }
    }

    bool IsWatching(Teacher teacher, LocationId viewed)
    {
        return teacher != null
            && !teacher.IsInDoor
            && teacher.Current != null
            && teacher.Current.Id == viewed;
    }

    void RememberOccupants()
    {
        seenOnCamera.Clear();
        LocationId viewed = Cameras[index];
        foreach (Teacher teacher in teachers)
        {
            if (IsWatching(teacher, viewed))
                seenOnCamera.Add(teacher);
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

        RestoreRoom();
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

    public void Select(int cameraIndex)
    {
        if (cameraIndex < 0 || cameraIndex >= Cameras.Length)
            return;

        index = cameraIndex;
        if (open && ready)
            ShowCurrent();
    }

    void Bind(Scene scene)
    {
        ready = false;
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
        teacherLocations.Clear();
        moveStaticUntil.Clear();
        teachers.AddRange(FindObjectsByType<Teacher>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
        foreach (Teacher teacher in teachers)
        {
            if (teacher != null)
                teacher.SetVisibleOnMonitor(false);
        }
        StartCoroutine(PrepareCameraTextures());
    }

    IEnumerator PrepareCameraTextures()
    {
        var textures = new HashSet<Texture>();
        foreach (Location location in locations.Values)
        {
            SpriteRenderer renderer = location.GetComponent<SpriteRenderer>();
            if (renderer != null && renderer.sprite != null)
                textures.Add(renderer.sprite.texture);
        }
        foreach (Teacher teacher in teachers)
        {
            if (teacher != null && teacher.Portrait != null)
                textures.Add(teacher.Portrait.texture);
        }

        int warmedThisFrame = 0;
        foreach (Texture texture in textures)
        {
            if (texture == null)
                continue;
            RenderTexture target = RenderTexture.GetTemporary(4, 4);
            Graphics.Blit(texture, target);
            RenderTexture.ReleaseTemporary(target);
            if (++warmedThisFrame < 2)
                continue;
            warmedThisFrame = 0;
            yield return null;
        }
        yield return new WaitForEndOfFrame();
        ready = locations.Count > 0;
        if (open && ready)
            Open();
    }

    void ShowCurrent()
    {
        RestoreRoom();

        LocationId id = Cameras[index];
        foreach (var pair in locations)
            SetRoomVisible(pair.Value, pair.Key == id);

        if (!locations.TryGetValue(id, out Location room))
            return;

        FitToOldMonitor(room);
        Frame(room);
        MatchTeachers();
        RememberOccupants();
        if (staticOverlay != null)
            staticOverlay.Burst();

        var player = FindAnyObjectByType<PlayerStatusStub>();
        if (player != null)
            player.SetMonitor(true, id);
    }

    // Старый экран камер был уменьшенным спрайтом на CameraView.
    // Кадр ночи ставится в тот же прямоугольник, чтобы масштаб экрана не разъезжался.
    void FitToOldMonitor(Location room)
    {
        CameraViewSwitcher monitor = FindAnyObjectByType<CameraViewSwitcher>();
        if (monitor == null)
            return;

        Transform roomTransform = room.transform;
        shifted = new RoomPose
        {
            Transform = roomTransform,
            LocalPosition = roomTransform.localPosition,
            LocalRotation = roomTransform.localRotation,
            LocalScale = roomTransform.localScale,
            Saved = true
        };

        Transform view = monitor.transform;
        roomTransform.SetPositionAndRotation(view.position, view.rotation);

        Vector3 parentScale = roomTransform.parent != null ? roomTransform.parent.lossyScale : Vector3.one;
        Vector3 viewScale = view.lossyScale;
        roomTransform.localScale = new Vector3(
            viewScale.x / (Mathf.Abs(parentScale.x) < 0.0001f ? 1f : parentScale.x),
            viewScale.y / (Mathf.Abs(parentScale.y) < 0.0001f ? 1f : parentScale.y),
            viewScale.z / (Mathf.Abs(parentScale.z) < 0.0001f ? 1f : parentScale.z));
    }

    void RestoreRoom()
    {
        if (!shifted.Saved || shifted.Transform == null)
            return;

        shifted.Transform.localPosition = shifted.LocalPosition;
        shifted.Transform.localRotation = shifted.LocalRotation;
        shifted.Transform.localScale = shifted.LocalScale;
        shifted.Saved = false;
        MatchTeachers();
    }

    void MatchTeachers()
    {
        foreach (Teacher teacher in teachers)
        {
            if (teacher != null)
                teacher.MatchOverlay();
        }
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
