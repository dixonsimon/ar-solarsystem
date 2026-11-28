using UnityEngine;

public class GameSettings : MonoBehaviour
{
    public static GameSettings Instance { get; private set; }

    private const string PREF_QUALITY = "QualityLevel";
    private const string PREF_FPS = "TargetFPS";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        ApplyInitialSettings();
    }

    private void ApplyInitialSettings()
    {
        int quality = PlayerPrefs.GetInt(PREF_QUALITY, QualitySettings.GetQualityLevel());
        SetQuality(quality);

        int fps = PlayerPrefs.GetInt(PREF_FPS, 60);
        SetTargetFPS(fps);
    }

    public void SetQuality(int index)
    {
        if (index >= 0 && index < QualitySettings.names.Length)
        {
            QualitySettings.SetQualityLevel(index, true);
            PlayerPrefs.SetInt(PREF_QUALITY, index);
            PlayerPrefs.Save();
        }
    }

    public void SetTargetFPS(int fps)
    {
        Application.targetFrameRate = fps;
        PlayerPrefs.SetInt(PREF_FPS, fps);
        PlayerPrefs.Save();
    }

    public int GetCurrentQuality()
    {
        return QualitySettings.GetQualityLevel();
    }
}
