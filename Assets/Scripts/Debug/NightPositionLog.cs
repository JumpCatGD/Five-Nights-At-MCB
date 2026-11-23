using System.Collections.Generic;
using UnityEngine;

// Временный лог ночи: где стоит каждый преподаватель и может ли это закончиться поимкой.
// Сам включается при запуске игры. Строки смотреть в окне Console.
public class NightPositionLog : MonoBehaviour
{
    struct Snapshot
    {
        public LocationId Location;
        public TeacherState State;
        public bool Known;
    }

    readonly Dictionary<Teacher, Snapshot> last = new();

    GameState lastGameState = GameState.Menu;
    int lastNight = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartLog()
    {
        var host = new GameObject("NightPositionLog");
        DontDestroyOnLoad(host);
        host.AddComponent<NightPositionLog>();
    }

    void Update()
    {
        GameManager game = GameManager.Instance;
        if (game == null)
            return;

        if (game.NightNumber != lastNight && game.State == GameState.Playing)
        {
            lastNight = game.NightNumber;
            last.Clear();
            Debug.Log($"Ночь {game.NightNumber} началась. Дальше в консоли — кто куда перешёл.");
        }

        if (game.State != lastGameState)
        {
            if (game.State == GameState.NightComplete || game.State == GameState.GameWon)
                Debug.Log($"Ночь {game.NightNumber} дожита, поимки не было.");

            lastGameState = game.State;
        }

        if (game.State != GameState.Playing)
            return;

        IPlayerStatus player = FindAnyObjectByType<PlayerStatusStub>();
        foreach (Teacher teacher in FindObjectsByType<Teacher>(FindObjectsSortMode.None))
        {
            if (teacher == null)
                continue;

            LocationId location = teacher.Current != null ? teacher.Current.Id : LocationId.CycleRoom;
            bool known = teacher.Current != null;
            if (last.TryGetValue(teacher, out Snapshot previous) &&
                previous.Known == known &&
                previous.Location == location &&
                previous.State == teacher.State)
                continue;

            last[teacher] = new Snapshot { Location = location, State = teacher.State, Known = known };
            Debug.Log(Line(game, teacher, player));
        }
    }

    static string PlaceName(Location location)
    {
        // В сцене этот холл назван «Коридор 4 эт.», по плану это центр 2-го этажа.
        if (location.Id == LocationId.Corridor4F)
            return "Центр 2";

        return location.DisplayName;
    }

    static string Line(GameManager game, Teacher teacher, IPlayerStatus player)
    {
        string where = teacher.Current == null ? "ещё не на месте" : PlaceName(teacher.Current);
        string state = teacher.State switch
        {
            TeacherState.Moving => "в пути, на камере не виден",
            TeacherState.AtDoor => "зашёл в дверь офиса, на камере коридора его нет",
            _ => teacher.Current != null && teacher.Current.Id == LocationId.OfficeEntrance
                ? "стоит в коридоре у кабинета, в дверь ещё не зашёл"
                : "стоит"
        };

        string line = $"Ночь {game.NightNumber}, {game.GetClockText()}: {teacher.DisplayName} — {where}, {state}.";

        if (!teacher.IsInDoor)
            return line;

        if (player == null)
            return line + " Поимка возможна, статус игрока не найден.";

        if (player.IsChatOpen)
            return line + " Чат открыт: поимка сразу.";

        if (teacher.IgnoresFlashlight)
            return line + " Фонарик на Кислюк не действует: если спрайт останется в проёме 10–15 секунд, будет скример.";

        if (player.IsDoorLightOn)
            return line + " Фонарик светит в проём: после нескольких включений преподаватель уйдёт в цикловую.";

        return line + " Если лицо в двери офиса не прогнать, через 10–15 секунд будет скример.";
    }
}
