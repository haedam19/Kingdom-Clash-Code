using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// AudioMixer의 채널별 볼륨 조절과 볼륨 설정 저장·불러오기를 담당하는 핸들러 컴포넌트입니다.
/// </summary>
public class AudioMixerHandler : MonoBehaviour
{
    private const float DefaultMasterVolume = 80f;
    private const float DefaultBGMVolume = 60f;
    private const float DefaultSFXVolume = 80f;
    private const float DefaultSystemVolume = 80f;
    private const float DefaultUIVolume = 80f;

    private const string MasterVolumeKey = "Audio_MasterVolume";
    private const string BGMVolumeKey = "Audio_BGMVolume";
    private const string SFXVolumeKey = "Audio_SFXVolume";
    private const string SystemVolumeKey = "Audio_SystemVolume";
    private const string UIVolumeKey = "Audio_UIVolume";

    private const string MasterMixerParam = "Master Volume";
    private const string BGMMixerParam = "BackgroundMusic Volume";
    private const string SFXMixerParam = "SFX Volume";
    private const string SystemMixerParam = "System Volume";
    private const string UIMixerParam = "UI Volume";

    [SerializeField] private AudioMixer _audioMixer;

    public float MasterVolume { get; private set; }
    public float BGMVolume { get; private set; }
    public float SFXVolume { get; private set; }
    public float SystemVolume { get; private set; }
    public float UIVolume { get; private set; }

    private bool hasStarted;

    private void Awake()
    {
        Load();
    }

    private void Start()
    {
        // Awake 시점의 AudioMixer.SetFloat 미동작 이슈 회피를 위해 Start에서 초기 반영
        hasStarted = true;
        ApplyVolumeToMixer();
    }

    private void OnApplicationQuit()
    {
        Save();
    }

    public void SetVolume(float masterVolume, float bgmVolume, float sfxVolume)
    {
        // 기존 호출에서는 새 채널의 사용자 설정을 유지합니다.
        SetVolume(masterVolume, bgmVolume, sfxVolume, SystemVolume, UIVolume);
    }

    public void SetVolume(float masterVolume, float bgmVolume, float sfxVolume, float systemVolume, float uiVolume)
    {
        SetVolumeValues(masterVolume, bgmVolume, sfxVolume, systemVolume, uiVolume);
        ApplyVolumeToMixer();
    }

    private void SetVolumeValues(float masterVolume, float bgmVolume, float sfxVolume, float systemVolume, float uiVolume)
    {
        MasterVolume = SanitizeVolume(masterVolume, DefaultMasterVolume);
        BGMVolume = SanitizeVolume(bgmVolume, DefaultBGMVolume);
        SFXVolume = SanitizeVolume(sfxVolume, DefaultSFXVolume);
        SystemVolume = SanitizeVolume(systemVolume, DefaultSystemVolume);
        UIVolume = SanitizeVolume(uiVolume, DefaultUIVolume);
    }

    private static float SanitizeVolume(float value, float defaultValue)
    {
        return float.IsNaN(value) || float.IsInfinity(value)
            ? defaultValue
            : Mathf.Clamp(value, 0f, 100f);
    }

    private void ApplyVolumeToMixer()
    {
        _audioMixer.SetFloat(MasterMixerParam, MasterVolume == 0f ? -80f : Mathf.Lerp(-20f, 10f, MasterVolume / 100f));
        _audioMixer.SetFloat(BGMMixerParam, BGMVolume == 0f ? -80f : Mathf.Lerp(-30f, 0f, BGMVolume / 100f));
        _audioMixer.SetFloat(SFXMixerParam, SFXVolume == 0f ? -80f : Mathf.Lerp(-20f, 10f, SFXVolume / 100f));
        _audioMixer.SetFloat(SystemMixerParam, SystemVolume == 0f ? -80f : Mathf.Lerp(-20f, 10f, SystemVolume / 100f));
        _audioMixer.SetFloat(UIMixerParam, UIVolume == 0f ? -80f : Mathf.Lerp(-20f, 10f, UIVolume / 100f));
    }

    public void Load()
    {
        SetVolumeValues(
            LoadVolume(MasterVolumeKey, DefaultMasterVolume),
            LoadVolume(BGMVolumeKey, DefaultBGMVolume),
            LoadVolume(SFXVolumeKey, DefaultSFXVolume),
            LoadVolume(SystemVolumeKey, DefaultSystemVolume),
            LoadVolume(UIVolumeKey, DefaultUIVolume)
        );

        if (hasStarted)
            ApplyVolumeToMixer();
    }

    private static float LoadVolume(string key, float defaultValue)
    {
        if (!PlayerPrefs.HasKey(key))
            return defaultValue;

        // float로 읽을 수 없는 타입과 유효하지 않은 수치는 해당 항목만 복구합니다.
        float value = PlayerPrefs.GetFloat(key, float.NaN);
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f || value > 100f)
            return defaultValue;

        return value;
    }

    public void Save()
    {
        PlayerPrefs.SetFloat(MasterVolumeKey, MasterVolume);
        PlayerPrefs.SetFloat(BGMVolumeKey, BGMVolume);
        PlayerPrefs.SetFloat(SFXVolumeKey, SFXVolume);
        PlayerPrefs.SetFloat(SystemVolumeKey, SystemVolume);
        PlayerPrefs.SetFloat(UIVolumeKey, UIVolume);
        PlayerPrefs.Save();
    }
}
