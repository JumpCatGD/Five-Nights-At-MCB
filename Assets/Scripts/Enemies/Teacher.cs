using UnityEngine;

public enum TeacherState { Idle, Moving, AtDoor }

public class Teacher : MonoBehaviour
{
    [Header("Визуал")]
    [Tooltip("Спрайт преподавателя. Если пусто, берётся с этого же объекта.")]
    [SerializeField] private SpriteRenderer sprite;

    [Tooltip("Спрайты преподавателя по локациям")]
    [SerializeField] private TeacherAppearance appearance;

    private float moveTimer;   // сколько секунд осталось в пути

    [Header("Кто это")]
    [SerializeField] private string displayName = "Преподаватель А(Лейко)";
    [SerializeField] private SpawnLetter spawnLetter = SpawnLetter.Leiko;
    [SerializeField] private LocationId startLocation = LocationId.CycleRoom;

    [Tooltip("Включить для преподавателя Г (стартует в кабинете 413)")]
    [SerializeField] private bool isWatcher;
    [SerializeField, Min(0.1f)] private float watcherSecondsPerCamera = 7f;

    [Tooltip("Фиксированный маршрут. Преподаватель идёт по нему по порядку, без случайных соседей.")]
    [SerializeField] private LocationId[] route;

    [Tooltip("Крупный спрайт скримера этого преподавателя.")]
    [SerializeField] private Sprite jumpscare;

    [Tooltip("Личный звук скримера этого преподавателя.")]
    [SerializeField] private AudioClip jumpscareSound;

    [Tooltip("Лицо в дверном проёме офиса.")]
    [SerializeField] private Sprite doorPeek;

    [Header("Ссылки")]
    [SerializeField] private GameSettings settings;
    [SerializeField] private LocationGraph graph;
    [SerializeField] private ApproachController approaches;

    [Tooltip("Компонент, реализующий IPlayerStatus (сейчас PlayerStatusStub)")]
    [SerializeField] private MonoBehaviour playerSource;

    public string DisplayName => displayName;
    public TeacherState State { get; private set; } = TeacherState.Idle;
    public Location Current { get; private set; }
    public bool IsInDoor => State == TeacherState.AtDoor
        && Current != null
        && (Current.Id == LocationId.OfficeEntrance || Current.Id == LocationId.PlayerOffice);

    public bool IgnoresFlashlight => isWatcher;
    public Sprite Portrait => sprite != null ? sprite.sprite : null;
    public AudioClip JumpscareSound => jumpscareSound;
    Sprite loadedJumpscare;

    public Sprite JumpscareFace
    {
        get
        {
            if (loadedJumpscare != null)
                return loadedJumpscare;

            string file = spawnLetter switch
            {
                SpawnLetter.Leiko => "leiko",
                SpawnLetter.Shapovalov => "shapavalov",
                SpawnLetter.Prutkina => "prutkina",
                _ => "kisluk"
            };
            loadedJumpscare = LoadNamedSprite("Screamers", file);
            if (loadedJumpscare != null)
                return loadedJumpscare;

            return jumpscare;
        }
    }

    // Поза для двери офиса. На камере прохода остаётся обычный спрайт локации.
    public Sprite DoorSprite => appearance != null
        ? appearance.GetSprite(LocationId.PlayerOffice)
        : Portrait;

    Sprite loadedDoorPeek;

    // Лицо в дверном проёме офиса. В коридоре остаётся обычная поза.
    public Sprite DoorPeekSprite
    {
        get
        {
            if (doorPeek != null)
                return doorPeek;

            if (loadedDoorPeek == null)
            {
                string file = spawnLetter switch
                {
                    SpawnLetter.Leiko => "leiko_dver",
                    SpawnLetter.Shapovalov => "shap_dver",
                    SpawnLetter.Prutkina => "prutkina_dver",
                    _ => "kis_dver"
                };
                loadedDoorPeek = LoadNamedSprite("DoorPeeks", file);
            }

            return loadedDoorPeek;
        }
    }

    // Где в кадре стоит фигура: доля размера спрайта от центра. Дверь офиса справа.
    public Vector2 DoorAnchor => spawnLetter switch
    {
        SpawnLetter.Leiko => new Vector2(0.02f, -0.08f),
        SpawnLetter.Shapovalov => new Vector2(0.08f, 0.08f),
        SpawnLetter.Prutkina => new Vector2(-0.22f, -0.06f),
        _ => new Vector2(0.28f, -0.04f)
    };

    // Камеры кабинета показывают только тех, кто стоит в открытой комнате.
    public void SetVisibleOnMonitor(bool visible)
    {
        if (sprite == null) sprite = GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
        if (sprite == null) return;

        sprite.enabled = visible;
    }

    private IPlayerStatus player;
    private System.Random rng;
    private Location cameFrom;
    private Location target;
    private Vector3 fromPos;
    private float moveProgress;
    private float decisionTimer;
    private float doorTimer;
    private int lightHits;
    private int flashesNeeded;
    private bool lightWasOn;

    private float TravelDuration() => isWatcher
    ? settings.travelTimePerRoom / settings.watcherSpeedMultiplier
    : settings.travelTimePerRoom;

    // Сколько секунд стоять на локации. Ночь 1 долгая, к шестой пауза короче, но не мгновенная.
    private float StaySeconds()
    {
        int night = 1;
        if (GameManager.Instance != null)
            night = Mathf.Max(1, GameManager.Instance.NightNumber);

        int aggression = settings != null ? settings.GetAggression(night) : 3;
        float t = Mathf.Clamp01((aggression - 3) / 15f);
        float stay = Mathf.Lerp(40f, 12f, t);
        if (isWatcher)
            stay /= Mathf.Max(1f, settings.watcherSpeedMultiplier);
        return stay;
    }

    private float NightPressure()
    {
        int night = 1;
        if (GameManager.Instance != null)
            night = Mathf.Max(1, GameManager.Instance.NightNumber);

        int aggression = settings != null ? settings.GetAggression(night) : 3;
        return Mathf.Clamp01((aggression - 3) / 15f);
    }

    // Своя пауза у каждого: двое на одной локации не уходят в один момент.
    private float PersonalWait(float baseSeconds)
    {
        float roll = rng != null ? (float)rng.NextDouble() : 0.5f;
        float spread = baseSeconds * (0.55f + roll * 0.7f);
        float apart = (int)spawnLetter * 2.5f;
        return Mathf.Max(3f, spread + apart);
    }

    private Transform homeParent;

    private void Awake()
    {
        if (sprite == null) sprite = GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
        homeParent = transform.parent;
        if (sprite != null && NightCameraFeed.Instance != null)
            sprite.enabled = false;
    }

    // Лицо из кадра «в двери» совмещается с картинкой офиса: оно нарисовано у правого края.
    public void ShowInOfficeDoor(SpriteRenderer office, int slot)
    {
        if (sprite == null) sprite = GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
        if (sprite == null || office == null || office.sprite == null)
            return;

        Sprite face = DoorPeekSprite;
        if (face != null)
            sprite.sprite = face;
        if (sprite.sprite == null)
            return;

        transform.SetParent(office.transform, false);
        transform.localRotation = Quaternion.identity;
        transform.localPosition = Vector3.zero;
        sprite.enabled = true;
        sprite.color = Color.white;
        sprite.sortingLayerID = office.sortingLayerID;
        sprite.sortingOrder = office.sortingOrder + 20 + slot;

        Vector2 officeSize = office.sprite.bounds.size;
        Vector2 own = sprite.sprite.bounds.size;
        transform.localScale = new Vector3(
            officeSize.x / Mathf.Max(own.x, 0.0001f),
            officeSize.y / Mathf.Max(own.y, 0.0001f),
            1f);
    }

    private void Start()
    {
        player = playerSource as IPlayerStatus;
        if (player == null)
            Debug.LogError($"{displayName}: playerSource не реализует IPlayerStatus", this);

        var gm = GameManager.Instance;
        if (gm == null)
        {
            Debug.LogError("В сцене нет GameManager", this);
            enabled = false;
            return;
        }

        gm.NightStarted += ResetForNight;

        // На случай, если GameManager уже начал ночь до нашего Start
        if (gm.State == GameState.Playing)
            ResetForNight(gm.NightNumber);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.NightStarted -= ResetForNight;
    }

    private void ResetForNight(int night)
    {
        approaches.ReleaseAllOf(this);

        int baseSeed = settings.randomSeed == 0 ? System.Environment.TickCount : settings.randomSeed;
        rng = new System.Random(baseSeed + night * 100 + (int)spawnLetter);

        cameFrom = null;
        target = null;
        decisionTimer = isWatcher ? watcherSecondsPerCamera : PersonalWait(StaySeconds());

        Place(graph.Get(startLocation));
        State = TeacherState.Idle;
    }

    // Показать спрайт этой локации поверх кадра комнаты.
    // Рисунок уже стоит на своём месте внутри холста 1920×1080, поэтому
    // спрайт совмещается с кадром локации, а не с точкой на полу.
    private void Place(Location loc)
    {
        SnapToLocation(loc);
    }

    public void SnapToLocation(Location loc)
    {
        if (loc == null) return;

        Current = loc;
        if (sprite == null) sprite = GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
        ApplySprite(loc.Id);
        AlignOverlay(loc);
        if (sprite != null && NightCameraFeed.Instance == null)
            sprite.enabled = true;
    }

    private void AlignOverlay(Location loc)
    {
        if (homeParent != null && transform.parent != homeParent)
            transform.SetParent(homeParent, false);

        if (sprite == null || sprite.sprite == null)
        {
            transform.position = loc.GetPresencePosition(spawnLetter);
            return;
        }

        var room = loc.GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
        if (room == null || room.sprite == null)
        {
            transform.position = loc.GetPresencePosition(spawnLetter);
            return;
        }

        transform.SetPositionAndRotation(room.transform.position, room.transform.rotation);

        Vector3 roomScale = room.transform.lossyScale;
        Vector2 roomSize = room.sprite.bounds.size;
        roomSize.x *= Mathf.Abs(roomScale.x);
        roomSize.y *= Mathf.Abs(roomScale.y);

        Vector2 own = sprite.sprite.bounds.size;
        Vector3 parent = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        float px = Mathf.Abs(parent.x) < 0.0001f ? 1f : parent.x;
        float py = Mathf.Abs(parent.y) < 0.0001f ? 1f : parent.y;

        transform.localScale = new Vector3(
            roomSize.x / Mathf.Max(own.x, 0.0001f) / px,
            roomSize.y / Mathf.Max(own.y, 0.0001f) / py,
            1f);
        sprite.sortingLayerID = room.sortingLayerID;
        sprite.sortingOrder = room.sortingOrder + 1 + (int)spawnLetter;
    }
    // Кадр комнаты на мониторе временно сдвигается. Спрайт преподавателя нужно совместить заново,
    // не меняя комнату, в которой он стоит.
    public void MatchOverlay()
    {
        if (Current == null) return;
        if (sprite == null) sprite = GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
        bool visible = sprite != null && sprite.enabled;
        AlignOverlay(Current);
        if (sprite != null) sprite.enabled = visible;
    }
    private void ApplySprite(LocationId id)
    {
        if (appearance == null)
        {
            Debug.LogWarning($"{displayName}: не назначен TeacherAppearance", this);
            return;
        }
        Sprite s = appearance.GetSprite(id);
        if (s == null)
        {
            Debug.LogWarning($"{displayName}: нет спрайта для локации {id}", this);
            return;
        }
        sprite.sprite = s;
    }
    private void Update()
    {
        // Пауза, скример и Game Over: преподаватели стоят
        if (GameManager.Instance.State != GameState.Playing) return;
        switch (State)
        {
            case TeacherState.Moving:
                MoveStep();
                break;
            case TeacherState.AtDoor:
                ThinkAtDoor();
                break;
            default:
                if (isWatcher) ThinkWatcher();
                else ThinkPatrol();
                break;
        }
    }
    //не кислюк
    private void ThinkPatrol()
    {
        decisionTimer -= Time.deltaTime;
        if (decisionTimer > 0f) return;
        decisionTimer = PersonalWait(Current != null && Current.Id == LocationId.OfficeEntrance
        ? DoorApproachSeconds()
        : StaySeconds());
        TryAdvance();
    }
    static Sprite LoadNamedSprite(string folder, string file)
    {
        Sprite direct = Resources.Load(folder + "/" + file, typeof(Sprite)) as Sprite;
        if (direct != null)
            return direct;
        UnityEngine.Object[] all = Resources.LoadAll(folder, typeof(Sprite));
        for (int i = 0; i < all.Length; i++)
        {
            Sprite s = all[i] as Sprite;
            if (s != null && s.name.StartsWith(file))
                return s;
        }
        Texture2D texture = Resources.Load(folder + "/" + file, typeof(Texture2D)) as Texture2D;
        if (texture == null)
            return null;
        return Sprite.Create(
        texture,
        new Rect(0f, 0f, texture.width, texture.height),
        new Vector2(0.5f, 0.5f),
        100f);
    }
    // Следующая точка заданного маршрута. В дверь кабинета заходят только из прохода.
    private Location NextOnRoute()
    {
        if (route == null || route.Length == 0 || Current == null || graph == null)
            return null;
        int index = -1;
        for (int i = 0; i < route.Length; i++)
        {
            if (route[i] == Current.Id)
            {
                index = i;
                break;
            }
        }
        if (index < 0 || index >= route.Length - 1)
            return null;
        Location next = graph.Get(route[index + 1]);
        if (next == null || next.Id == LocationId.PlayerOffice)
            return null;
        return next;
    }
    //кислюк
    private void ThinkWatcher()
    {
        // Преподаватель Г двигается только при полной шкале подозрения.
        if (LaptopCoding.Instance == null || !LaptopCoding.Instance.IsFullySuspicious)
            return;
        decisionTimer -= Time.deltaTime;
        if (decisionTimer > 0f) return;
        decisionTimer = watcherSecondsPerCamera;
        TryAdvance();
    }
    // Из прохода у кабинета скримера нет. Скример только после шага в саму дверь.
    private void TryAdvance()
    {
        if (Current != null && Current.Id == LocationId.OfficeEntrance)
        {
            Location door = graph.Get(LocationId.PlayerOffice);
            if (door != null)
                StartMove(door);
            return;
        }
        Location next = NextOnRoute();
        if (next != null)
            StartMove(next);
    }
    //Движение
    private bool StartMove(Location next)
    {
        // На подходе могут стоять двое. Третий ждёт, пока кто-то уйдёт.
        if (approaches.IsApproach(next) && !approaches.TryOccupy(next, this))
            return false;
        // В новой комнате спрайт виден в тот же момент, без пустой паузы «в пути».
        ArriveAt(next);
        return true;
    }
    private void MoveStep()
    {
        moveTimer -= Time.deltaTime;
        if (moveTimer > 0f) return;
        ArriveAt(target);
    }
    private void ArriveAt(Location loc)
    {
        // Покидаем старую локацию: если это был подход, освобождаем его
        if (approaches.IsApproach(Current))
            approaches.Release(Current, this);
        cameFrom = Current;
        Place(loc);
        State = TeacherState.Idle;
        approaches.NotifyStep(this, loc);   // подсказки шагами и тенью (FR-09)
                                            // В коридоре у кабинета ещё стоят. В дверь заходят следующим шагом.
        if (loc.Id != LocationId.PlayerOffice)
            decisionTimer = isWatcher ? watcherSecondsPerCamera : PersonalWait(
                loc.Id == LocationId.OfficeEntrance ? DoorApproachSeconds() : StaySeconds());
        if (loc.Id == LocationId.PlayerOffice)
        {
            StartWaitingAtDoor();
            if (sprite != null)
                sprite.enabled = false;
        }
    }
    // Сколько постоять в коридоре у кабинета, прежде чем зайти в проём.
    private float DoorApproachSeconds()
    {
        return Mathf.Max(4f, StaySeconds() * 0.35f);
    }
    //Дверь кабинета и поимка
    private void StartWaitingAtDoor()
    {
        State = TeacherState.AtDoor;
        float roll = rng != null ? (float)rng.NextDouble() : 0.5f;
        float pressure = NightPressure();
        doorTimer = Mathf.Lerp(12f, 8f, pressure) + roll * Mathf.Lerp(4f, 3f, pressure);
        lightHits = 0;
        lightWasOn = false;
        flashesNeeded = 3 + (int)spawnLetter % 3;
    }
    private void ThinkAtDoor()
    {
        if (player != null && player.IsChatOpen)
        {
            Catch();
            return;
        }
        // Каждое новое включение фонарика в проём считается отдельно.
        // После 3–5 раз преподаватель уходит в цикловую. На Кислюк свет не действует.
        bool lit = player != null && !IgnoresFlashlight && player.IsDoorLightOn;
        if (lit && !lightWasOn)
        {
            lightHits++;
            if (lightHits >= flashesNeeded)
            {
                SendHome();
                return;
            }
        }
        lightWasOn = lit;
        doorTimer -= Time.deltaTime;
        if (doorTimer > 0f) return;
        Catch();
    }
    private void Catch()
    {
        GameManager.Instance.TriggerJumpscare(JumpscareFace, jumpscareSound);
    }
    // После света в проёме преподаватель возвращается в цикловую и идёт маршрут заново.
    private void SendHome()
    {
        Location home = graph.Get(LocationId.CycleRoom);
        if (home == null)
        {
            Retreat();
            return;
        }
        approaches.ReleaseAllOf(this);
        cameFrom = Current;
        Place(home);
        State = TeacherState.Idle;
        decisionTimer = PersonalWait(StaySeconds());
        lightHits = 0;
        lightWasOn = false;
        approaches.NotifyStep(this, home);
    }
    private void Retreat()
    {
        if (cameFrom == null || !StartMove(cameFrom))
            State = TeacherState.Idle;
    }
}
