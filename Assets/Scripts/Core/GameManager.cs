using UnityEngine;
using System;
public enum GameState
{
    Menu,
    Playing,
    Paused,
    Jumpscare,
    NightComplete,
    GameOver,
    GameWon
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameSettings settings;

    // События, на которые подписываются другие системы
    public event Action<GameState> StateChanged;
    public event Action<int> HourChanged;   // 0..6
    public event Action<int> NightStarted;  // номер ночи

    public GameState State { get; private set; } = GameState.Menu;
    public int NightNumber { get; private set; }
    public int CurrentHour { get; private set; }

    // Генератор случайных чисел текущей ночи (NFR-03)
    public System.Random Rng { get; private set; }

    private float timer;   // реальные секунды с начала ночи
    private float TotalNightSeconds => settings.hoursPerNight * settings.secondsPerGameHour;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (settings == null)
        {
            Debug.LogError("GameSettings не назначен в GameManager", this);
            enabled = false;
        }
    }

    private void Start()
    {
        StartNight(settings.startingNight);
    }

    private void Update()
    {
        if (State != GameState.Playing) return;

        timer += Time.deltaTime;

        int hour = Mathf.Min(
            Mathf.FloorToInt(timer / settings.secondsPerGameHour),
            settings.hoursPerNight);

        if (hour != CurrentHour)
        {
            CurrentHour = hour;
            HourChanged?.Invoke(CurrentHour);
        }

        if (timer >= TotalNightSeconds)
        {
            timer = TotalNightSeconds;
            SetState(GameState.NightComplete);
        }
    }

    public void StartNight(int number)
    {
        NightNumber = Mathf.Clamp(number, 1, settings.totalNights);
        timer = 0f;
        CurrentHour = 0;

        // Отдельный генератор на каждую ночь.
        // При одинаковом seed поведение противников повторяется, что нужно для баланса.
        Rng = settings.randomSeed == 0
            ? new System.Random()
            : new System.Random(settings.randomSeed + NightNumber);

        SetState(GameState.Playing);
        NightStarted?.Invoke(NightNumber);
        HourChanged?.Invoke(CurrentHour);
    }

    public void NextNight()
    {
        if (NightNumber >= settings.totalNights)
        {
            SetState(GameState.GameWon);
            return;
        }

        StartNight(NightNumber + 1);
    }

    public void RetryNight()
    {
        // Повтор той же ночи с тем же номером (FR-04)
        StartNight(NightNumber);
    }

    public void TriggerJumpscare()
    {
        if (State == GameState.Playing)
            SetState(GameState.Jumpscare);
    }

    public void OnJumpscareFinished()
    {
        SetState(GameState.GameOver);
    }

    public void TogglePause()
    {
        if (State == GameState.Playing) SetState(GameState.Paused);
        else if (State == GameState.Paused) SetState(GameState.Playing);
    }

    //Текст часов в формате 00:00 … 06:00.
    public string GetClockText()
    {
        float hourFloat = timer / settings.secondsPerGameHour;
        int hour = Mathf.Min(Mathf.FloorToInt(hourFloat), settings.hoursPerNight);
        int minute = hour >= settings.hoursPerNight
            ? 0
            : Mathf.FloorToInt((hourFloat - hour) * 60f);

        return $"{hour:00}:{minute:00}";
    }

    private void SetState(GameState newState)
    {
        if (State == newState) return;

        State = newState;
        StateChanged?.Invoke(newState);
    }
}
