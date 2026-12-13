using UnityEngine;

// Only preferences persist; chapter progress intentionally resets on restart.
public static class GamePreferences
{
    const string VolumeKey="Horror.MasterVolume";
    const string SensitivityKey="Horror.MouseSensitivity";
    public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, .8f));
    public static float Sensitivity => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey,1f),.25f,2f);
    public static void Apply(){AudioListener.volume=Volume;}
    public static void SetVolume(float value){PlayerPrefs.SetFloat(VolumeKey,Mathf.Clamp01(value));Apply();}
    public static void SetSensitivity(float value){PlayerPrefs.SetFloat(SensitivityKey,Mathf.Clamp(value,.25f,2f));}
    public static void Reset(){SetVolume(.8f);SetSensitivity(1f);Save();}
    public static void Save(){PlayerPrefs.Save();}
}