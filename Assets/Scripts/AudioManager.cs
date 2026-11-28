using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Clips")]
    public AudioClip backgroundMusic;

    private const string PREF_MASTER = "MasterVol";
    private const string PREF_MUSIC = "MusicVol";
    private const string PREF_SFX = "SFXVol";

    public float MasterVolume { get; private set; } = 1.0f;
    public float MusicVolume { get; private set; } = 0.8f;
    public float SFXVolume { get; private set; } = 1.0f;

    private AudioClip clickClip;
    private AudioClip chimeClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeAudio();
        LoadSettings();
    }

    private void InitializeAudio()
    {
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f; // 2D Stereo
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f; // 2D Stereo
        }

        // Try load bg music if not assigned
        if (backgroundMusic == null)
        {
            backgroundMusic = Resources.Load<AudioClip>("Sound/bg");
            if (backgroundMusic == null)
            {
                // Try searching in Assets/Sound/bg
#if UNITY_EDITOR
                backgroundMusic = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sound/bg.mp3");
#endif
            }
        }

        // Generate synthetic UI audio clips if needed
        clickClip = CreateClickClip();
        chimeClip = CreateChimeClip();

        if (backgroundMusic != null)
        {
            musicSource.clip = backgroundMusic;
            if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }
    }

    private void LoadSettings()
    {
        MasterVolume = PlayerPrefs.GetFloat(PREF_MASTER, 1.0f);
        MusicVolume = PlayerPrefs.GetFloat(PREF_MUSIC, 0.8f);
        SFXVolume = PlayerPrefs.GetFloat(PREF_SFX, 1.0f);

        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        if (musicSource != null)
        {
            musicSource.volume = MasterVolume * MusicVolume;
        }
        if (sfxSource != null)
        {
            sfxSource.volume = MasterVolume * SFXVolume;
        }
    }

    public void SetMasterVolume(float val)
    {
        MasterVolume = Mathf.Clamp01(val);
        PlayerPrefs.SetFloat(PREF_MASTER, MasterVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetMusicVolume(float val)
    {
        MusicVolume = Mathf.Clamp01(val);
        PlayerPrefs.SetFloat(PREF_MUSIC, MusicVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetSFXVolume(float val)
    {
        SFXVolume = Mathf.Clamp01(val);
        PlayerPrefs.SetFloat(PREF_SFX, SFXVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void PlayClickSound()
    {
        if (sfxSource != null && clickClip != null)
        {
            sfxSource.PlayOneShot(clickClip, MasterVolume * SFXVolume);
        }
    }

    public void PlayChimeSound()
    {
        if (sfxSource != null && chimeClip != null)
        {
            sfxSource.PlayOneShot(chimeClip, MasterVolume * SFXVolume * 0.8f);
        }
    }

    // Procedurally generated high quality UI click sound
    private AudioClip CreateClickClip()
    {
        int sampleRate = 44100;
        int samples = (int)(sampleRate * 0.05f); // 50ms
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Exp(-t * 80f);
            data[i] = Mathf.Sin(2f * Mathf.PI * 1200f * t) * env * 0.6f;
        }
        AudioClip clip = AudioClip.Create("UIClick", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Procedurally generated pleasant cosmic chime for planet selection
    private AudioClip CreateChimeClip()
    {
        int sampleRate = 44100;
        int samples = (int)(sampleRate * 0.35f); // 350ms
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Exp(-t * 9f);
            float s1 = Mathf.Sin(2f * Mathf.PI * 587.33f * t); // D5
            float s2 = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.5f; // A5
            float s3 = Mathf.Sin(2f * Mathf.PI * 1174.66f * t) * 0.25f; // D6
            data[i] = (s1 + s2 + s3) * env * 0.5f;
        }
        AudioClip clip = AudioClip.Create("UIChime", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
