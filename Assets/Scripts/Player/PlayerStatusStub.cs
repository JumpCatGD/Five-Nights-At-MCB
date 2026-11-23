using UnityEngine;
using System.Collections.Generic;

// Контракт: что противникам нужно знать об игроке.
// Когда коллеги сделают настоящие системы, они реализуют этот интерфейс.
public interface IPlayerStatus
{
    bool IsTabletOpen { get; }
    bool IsFlashlightOn { get; }
    bool IsDoorLightOn { get; }
    bool IsChatOpen { get; }
    float SecondsSinceCameraViewed(LocationId camera);
}

// STUB: временная заглушка. Управление через галочки в Inspector во время Play.
public class PlayerStatusStub : MonoBehaviour, IPlayerStatus
{
    [Header("Ручное управление (только для теста)")]
    [SerializeField] private bool tabletOpen;
    [SerializeField] private bool flashlightOn;
    [SerializeField] private bool doorLightOn;
    [SerializeField] private bool chatOpen;
    [Tooltip("За какой камерой сейчас следит игрок, пока открыт планшет")]
    [SerializeField] private LocationId viewedCamera = LocationId.CycleRoom;

    private readonly Dictionary<LocationId, float> lastViewed = new();
    private float startTime;

    public bool IsTabletOpen => tabletOpen;
    public bool IsFlashlightOn => flashlightOn;
    public bool IsDoorLightOn => doorLightOn;
    public bool IsChatOpen => chatOpen;

    public void SetFlashlight(bool on)
    {
        flashlightOn = on;
    }

    public void SetDoorLight(bool on)
    {
        doorLightOn = on;
    }

    public void SetMonitor(bool open, LocationId camera)
    {
        tabletOpen = open;
        viewedCamera = camera;
        if (open)
            lastViewed[camera] = Time.time;
    }

    private void Start()
    {
        startTime = Time.time;
    }

    private void Update()
    {
        if (tabletOpen)
            lastViewed[viewedCamera] = Time.time;
    }

    public float SecondsSinceCameraViewed(LocationId camera)
    {
        // Если камеру ещё ни разу не открывали, считаем от начала игры
        float from = lastViewed.TryGetValue(camera, out float t) ? t : startTime;
        return Time.time - from;
    }
}
