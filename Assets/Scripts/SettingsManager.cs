using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    [Header("Audio")]
    public AudioMixer audioMixer;
    public string masterVolumeParam = "MasterVolume";

    [Header("PostProcessing (optional)")]
    public Volume globalVolume;
    public float brightGain = 10f;
    public float brigthOffset = -5;
    private ColorAdjustments colorAdjustments = null;


    private float volume = 1f;
    private float postExposure = 0.5f;

    private const string PREF_VOLUME = "masterVolume";
    private const string PREF_BRIGHTNESS = "brightness";

    [SerializeField]
    private int stage = 0;
    private bool isPlayerAlive = true;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (globalVolume != null && globalVolume.profile != null)
        {
            globalVolume.profile.TryGet<ColorAdjustments>(out colorAdjustments);
        }

        Load();
        ApplyAll();
    }

    private void Load()
    {
        volume = PlayerPrefs.GetFloat(PREF_VOLUME, 1f);
        postExposure = PlayerPrefs.GetFloat(PREF_BRIGHTNESS, 0f);
    }

    private void SaveVolume() => PlayerPrefs.SetFloat(PREF_VOLUME, volume);
    private void SaveBrightness() => PlayerPrefs.SetFloat(PREF_BRIGHTNESS, postExposure);

    public void SetVolume(float volumeLinear)
    {
        volume = Mathf.Clamp01(volumeLinear);
        float dB = (volume <= 0.0001f) ? -80f : Mathf.Log10(volume) * 20f;

        if (audioMixer != null)
        {
            audioMixer.SetFloat(masterVolumeParam, dB);
        }
        else
        {
            Debug.LogWarning("[SettingsManager] AudioMixer não atribuído.");
        }

        SaveVolume();
    }

    public void SetBrightness(float exposureValue)
    {   
        Debug.Log($"[Settings Manager] Setting Brightness -> {exposureValue}");
        postExposure = Mathf.Clamp(exposureValue, 0, 1);
        if (colorAdjustments != null)
        {
            colorAdjustments.postExposure.value = brigthOffset + postExposure * brightGain;
            Debug.Log($"[SettingManager] Changing post exposure -> {colorAdjustments.postExposure.value}");
        }
        else
        {
            Debug.LogWarning("[SettingsManager] ColorAdjustments não encontrado no Volume (ou globalVolume não definido).");
        }

        SaveBrightness();
    }

    public float GetVolume() => volume;
    public float GetBrightness() => postExposure;

    public void ApplyAll()
    {
        SetVolume(volume);
        SetBrightness(postExposure);
    }

    public void NextStage() { stage++; }

    public int GetStage() => stage;

    public void ResetStage()
    {
        stage = 0;
        isPlayerAlive = true;
    }

    public void SetPlayerDead()
    {
        isPlayerAlive = false;
    }

    public bool IsPlayerAlive() => isPlayerAlive;
}
