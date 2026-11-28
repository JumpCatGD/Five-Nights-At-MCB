using UnityEngine;

public static class AudioLevels
{
    private const string MusicKey = "MusicVolume";
    private const string EffectsKey = "EffectsVolume";

    public static float Music => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
    public static float Effects => Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 1f));

    public static void SetMusic(float value)
    {
        PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
    }

    public static void SetEffects(float value)
    {
        PlayerPrefs.SetFloat(EffectsKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
    }
}
