using System.Collections.Generic;
using UnityEngine;

public class OfficeAudio : MonoBehaviour
{
    [SerializeField] private GameObject cameraView;
    [SerializeField] private CameraViewSwitcher cameraSwitcher;
    [SerializeField] private CameraFlashlightHold cameraFlashlight;
    [SerializeField] private EdgeCameraPan officePan;
    [SerializeField] private AudioClip cameraToggle;
    [SerializeField] private AudioClip flashlightClick;
    [SerializeField] private AudioClip keyboardTapping;
    [SerializeField] private AudioClip stepsOnCams;
    [SerializeField] private AudioClip stepsNearTheOffice;

    private AudioSource effects;
    private AudioSource keyboard;
    private int lastCameraIndex = -1;
    private bool lightWasOn;
    private Teacher[] teachers;
    private readonly Dictionary<Teacher, LocationId> teacherLocations = new();

    private void Awake()
    {
        Preload(cameraToggle);
        Preload(flashlightClick);
        Preload(keyboardTapping);
        Preload(stepsOnCams);
        Preload(stepsNearTheOffice);

        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        effects.spatialBlend = 0f;
        effects.volume = AudioLevels.Effects;

        keyboard = gameObject.AddComponent<AudioSource>();
        keyboard.playOnAwake = false;
        keyboard.spatialBlend = 0f;
        keyboard.loop = true;
        keyboard.volume = 0.5f * AudioLevels.Effects;
        keyboard.clip = keyboardTapping;

        lightWasOn = IsLightOn(cameraView != null && cameraView.activeInHierarchy);
    }

    private static void Preload(AudioClip clip)
    {
        if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
            clip.LoadAudioData();
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
        {
            if (keyboard.isPlaying)
                keyboard.Stop();
            return;
        }

        bool camerasOpen = cameraView != null && cameraView.activeInHierarchy;
        CheckCameraSelection(camerasOpen);

        bool lightOn = IsLightOn(camerasOpen);
        if (lightOn && !lightWasOn)
            Play(flashlightClick);
        lightWasOn = lightOn;

        bool typing = LaptopCoding.Instance != null && LaptopCoding.Instance.IsWriting;
        if (typing && keyboardTapping != null && !keyboard.isPlaying)
            keyboard.Play();
        else if (!typing && keyboard.isPlaying)
            keyboard.Stop();

        CheckTeacherSteps(camerasOpen);
    }

    private void CheckCameraSelection(bool camerasOpen)
    {
        if (!camerasOpen)
        {
            lastCameraIndex = -1;
            return;
        }

        NightCameraFeed feed = NightCameraFeed.Instance;
        int index = feed != null && feed.IsReady
            ? feed.CurrentIndex
            : cameraSwitcher != null ? cameraSwitcher.CurrentIndex : -1;
        if (index < 0)
            return;

        if (lastCameraIndex >= 0 && index != lastCameraIndex)
            Play(cameraToggle,0.4f);
        lastCameraIndex = index;
    }

    private bool IsLightOn(bool camerasOpen)
    {
        return camerasOpen
            ? cameraFlashlight != null && cameraFlashlight.IsIlluminating
            : officePan != null && officePan.IsDoorLightOn;
    }

    private void CheckTeacherSteps(bool camerasOpen)
    {
        if (teachers == null || teachers.Length == 0)
            teachers = FindObjectsByType<Teacher>(FindObjectsSortMode.None);

        foreach (Teacher teacher in teachers)
        {
            if (teacher == null || teacher.Current == null)
                continue;

            LocationId location = teacher.Current.Id;
            if (!teacherLocations.TryGetValue(teacher, out LocationId previous))
            {
                teacherLocations[teacher] = location;
                continue;
            }
            if (location == previous)
                continue;

            teacherLocations[teacher] = location;
            if (location == LocationId.OfficeEntrance || location == LocationId.PlayerOffice)
                Play(stepsNearTheOffice);
            else if (camerasOpen && NightCameraFeed.Instance != null
                && NightCameraFeed.Instance.CurrentLocation == location)
                Play(stepsOnCams);
        }
    }

    private void Play(AudioClip clip, float volumeScale=1f)
    {
        if (clip != null && effects !=null)
            effects.PlayOneShot(clip, volumeScale);
    }

    private void OnDisable()
    {
        if (keyboard != null)
            keyboard.Stop();
    }
}
