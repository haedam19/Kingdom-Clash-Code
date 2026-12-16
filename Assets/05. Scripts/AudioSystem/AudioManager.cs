using UnityEngine;

/// <summary>
/// AudioGroupHandler와 AudioMixerHandler를 감싸서 중앙 단일 진입점을 제공하는 파사드 매니저입니다.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioGroupHandler _groupHandler;
    [SerializeField] private AudioMixerHandler _mixerHandler;

    public float MasterVolume => _mixerHandler.MasterVolume;
    public float BGMVolume => _mixerHandler.BGMVolume;
    public float SFXVolume => _mixerHandler.SFXVolume;
    public float SystemVolume => _mixerHandler.SystemVolume;
    public float UIVolume => _mixerHandler.UIVolume;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public AudioSource Play(AudioChannel channel, AudioClip clip, float volume = 1f, float pitch = 1f, bool loop = false, float startTime = 0f, Transform followTarget = null)
    {
        return _groupHandler.Play(channel, clip, volume, pitch, loop, startTime, followTarget);
    }

    public void SetVolume(float masterVolume, float bgmVolume, float sfxVolume)
    {
        _mixerHandler.SetVolume(masterVolume, bgmVolume, sfxVolume);
    }

    public void SetVolume(float masterVolume, float bgmVolume, float sfxVolume, float systemVolume, float uiVolume)
    {
        _mixerHandler.SetVolume(masterVolume, bgmVolume, sfxVolume, systemVolume, uiVolume);
    }

    public void Load()
    {
        _mixerHandler.Load();
    }

    public void Save()
    {
        _mixerHandler.Save();
    }
}
