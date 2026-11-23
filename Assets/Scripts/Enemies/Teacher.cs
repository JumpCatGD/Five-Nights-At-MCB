using System.Collections.Generic;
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

    [Header("Ссылки")]
    [SerializeField] private GameSettings settings;
    [SerializeField] private LocationGraph graph;
    [SerializeField] private ApproachController approaches;

    [Tooltip("Компонент, реализующий IPlayerStatus (сейчас PlayerStatusStub)")]
    [SerializeField] private MonoBehaviour playerSource;

    public string DisplayName => displayName;
    public TeacherState State { get; private set; } = TeacherState.Idle;
    public Location Current { get; private set; }

    // Камеры кабинета показывают только тех, кто стоит в открытой комнате.
    public void SetVisibleOnMonitor(bool visible)
    {
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        if (sprite == null) return;

        sprite.enabled = visible && State != TeacherState.Moving;
    }

    private IPlayerStatus player;
    private System.Random rng;
    private Location cameFrom;
    private Location target;
    private Vector3 fromPos;
    private float moveProgress;
    private float decisionTimer;
    private float doorTimer;

    private float TravelDuration() => isWatcher
    ? settings.travelTimePerRoom / settings.watcherSpeedMultiplier
    : settings.travelTimePerRoom;

    private void Awake()
    {
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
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
        decisionTimer = settings.moveDecisionInterval;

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
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        ApplySprite(loc.Id);
        AlignOverlay(loc);
        if (sprite != null) sprite.enabled = true;
    }

    private void AlignOverlay(Location loc)
    {
        if (sprite == null || sprite.sprite == null)
        {
            transform.position = loc.GetPresencePosition(spawnLetter);
            return;
        }

        var room = loc.GetComponent<SpriteRenderer>();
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
        sprite.sortingOrder = room.sortingOrder + 1;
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

    // Пока преподаватель идёт, он невидим
    private void Hide()
    {
        sprite.enabled = false;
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
                // Если стоим в проёме после неудачного отступления, снова ждём у двери
                if (Current.Id == LocationId.OfficeEntrance)
                {
                    StartWaitingAtDoor();
                    return;
                }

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
        decisionTimer = settings.moveDecisionInterval;

        // Бросок от 0 до 19: если выпало меньше агрессии, преподаватель идёт (FR-05)
        int aggression = settings.GetAggression(GameManager.Instance.NightNumber);
        if (rng.Next(0, 20) >= aggression) return;

        Location next = PickNext();
        if (next != null)
            StartMove(next);
    }

    private Location PickNext()
    {
        var options = new List<Location>();
        foreach (var n in Current.Neighbors)
        {
            if (n == cameFrom) continue;                                   // не возвращаться сразу
            if (n.Id == LocationId.PlayerOffice) continue;                 // в кабинет входят только через дверь
            if (n.Id == LocationId.Office413) continue;                    // 413 — территория Г
            options.Add(n);
        }

        if (options.Count == 0) return null;
        return options[rng.Next(options.Count)];
    }

    //кислюк

    private void ThinkWatcher()
    {
        // Сидит в кабинете 413, пока за его камерой следят
        if (player.SecondsSinceCameraViewed(LocationId.Office413) < settings.cameraNeglectSeconds)
            return;

        var path = graph.FindPath(Current, graph.Get(LocationId.PlayerOffice));
        if (path == null || path.Count < 2) return;

        // Бежит по одной локации, после прибытия путь пересчитывается
        StartMove(path[1]);
    }

    //Движение

    private bool StartMove(Location next)
    {
        // FR-08: подход резервируется сразу, чтобы второй преподаватель не пошёл туда же
        if (approaches.IsApproach(next) && !approaches.TryOccupy(next, this))
            return false;

        target = next;
        moveTimer = TravelDuration();
        Hide();                 // в пути спрайт не виден
        State = TeacherState.Moving;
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

        if (loc.Id == LocationId.OfficeEntrance)
            StartWaitingAtDoor();
    }

    //Дверь кабинета и поимка

    private void StartWaitingAtDoor()
    {
        State = TeacherState.AtDoor;
        doorTimer = settings.doorWaitSeconds;
    }

    private void ThinkAtDoor()
    {
        // Открытый ИИ-чат: поимка сразу (FR-18)
        if (player.IsChatOpen)
        {
            GameManager.Instance.TriggerJumpscare();
            return;
        }

        // Фонарик отгоняет преподавателя (FR-16)
        if (player.IsFlashlightOn)
        {
            Retreat();
            return;
        }

        doorTimer -= Time.deltaTime;
        if (doorTimer > 0f) return;

        // Открытый планшет без фонарика: игрока ловят (FR-13)
        if (player.IsTabletOpen)
            GameManager.Instance.TriggerJumpscare();
        else
            Retreat();
    }

    private void Retreat()
    {
        if (cameFrom == null || !StartMove(cameFrom))
            State = TeacherState.Idle;
    }
}
