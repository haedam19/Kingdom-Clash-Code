using System;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// 기존 호출부와의 하위 호환을 위해 AudioManager로 요청을 중계하는 어댑터 클래스입니다.
/// </summary>
[Obsolete("SoundManager는 AudioManager로 연결되는 하위 호환용 어댑터입니다. 신규/수정 코드에서는 AudioManager를 직접 사용하세요.")]
public class SoundManager : MonoBehaviour
{
    private const string PrefabPath = "Prefabs/SubSystem/@SoundManager";

    private static SoundManager instance;
    private static bool isQuitting;

    [Obsolete("SoundManager.Instance는 어댑터 진입점입니다. AudioManager.Instance를 직접 사용하세요.")]
    public static SoundManager Instance
    {
        get
        {
            if (instance != null)
            {
                return instance;
            }

            if (isQuitting)
            {
                return null;
            }

            instance = FindObjectOfType<SoundManager>();
            if (instance == null)
            {
                instance = Create();
            }

            return instance;
        }
    }

    [Obsolete("하위 호환용 필드입니다. 신규 구조에서는 AudioGroup을 통해 믹서 그룹을 할당하세요.")]
    public AudioMixer audioMixer = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        isQuitting = false;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        instance.gameObject.name = "@SoundManager";
        DontDestroyOnLoad(gameObject);

        if (audioMixer == null)
        {
            audioMixer = ResourceLoadHelper.Load<AudioMixer>("Sound/MainAudioMixer");
        }
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    [Obsolete("SoundManager 어댑터 생성용 메서드입니다. AudioManager를 직접 사용하세요.")]
    public static SoundManager Create()
    {
        GameObject soundManagerPrefab = ResourceLoadHelper.Load<GameObject>(PrefabPath);
        if (soundManagerPrefab != null)
        {
            GameObject soundManagerObject = Instantiate(soundManagerPrefab);
            return soundManagerObject.GetComponent<SoundManager>();
        }

        GameObject fallbackObject = new GameObject("@SoundManager");
        return fallbackObject.AddComponent<SoundManager>();
    }

    [Obsolete("AudioManager로 중계하는 어댑터 메서드입니다. AudioManager.Instance.Play(AudioChannel.BGM, clip, loop: true)를 직접 사용하세요.")]
    public void Initialize(string backgroundMusicName, float volume = 1.0f)
    {
        SetBackgroundMusic(backgroundMusicName, volume);
    }

    #region Volume & Settings Adapter

    [Obsolete("AudioManager.Instance.MasterVolume으로 중계하는 어댑터 메서드입니다. AudioManager를 직접 사용하세요.")]
    public float getMasterVolume() => AudioManager.Instance.MasterVolume;

    [Obsolete("AudioManager.Instance.BGMVolume으로 중계하는 어댑터 메서드입니다. AudioManager를 직접 사용하세요.")]
    public float getBGMVolume() => AudioManager.Instance.BGMVolume;

    [Obsolete("AudioManager.Instance.SFXVolume으로 중계하는 어댑터 메서드입니다. AudioManager를 직접 사용하세요.")]
    public float getSFXVolume() => AudioManager.Instance.SFXVolume;

    [Obsolete("AudioManager.Instance.SetVolume()으로 중계하는 어댑터 메서드입니다. AudioManager를 직접 사용하세요.")]
    public void SetVolume(float MasterVolume, float BGMVolume, float SFXVolume)
    {
        AudioManager.Instance.SetVolume(MasterVolume, BGMVolume, SFXVolume);
    }

    [Obsolete("AudioManager.Instance.Save()로 중계하는 어댑터 메서드입니다. AudioManager를 직접 사용하세요.")]
    public void Save()
    {
        AudioManager.Instance.Save();
    }

    #endregion

    #region Playback Adapter

    [Obsolete("AudioManager로 중계하는 어댑터 메서드입니다. AudioManager.Instance.Play(AudioChannel.BGM, clip, loop: true)를 직접 사용하세요.")]
    public void SetBackgroundMusic(string musicName, float volume = 1.0f)
    {
        AudioClip clip = ResourceLoadHelper.LoadBGM(musicName);
        AudioManager.Instance.Play(AudioChannel.BGM, clip, volume: volume, loop: true);
    }

    [Obsolete("AudioManager로 중계하는 어댑터 메서드입니다. AudioManager.Instance.Play(AudioChannel.System, clip)을 직접 사용하세요.")]
    public void PlayCameraSystemSound(string musicName)
    {
        AudioClip clip = ResourceLoadHelper.LoadSystemSound(musicName);
        AudioManager.Instance.Play(AudioChannel.System, clip);
    }

    [Obsolete("AudioManager로 중계하는 어댑터 메서드입니다. AudioManager.Instance.Play(AudioChannel.System, clip)을 직접 사용하세요.")]
    public void PlaySourceSystemSound(string musicName, AudioSource audioSource)
    {
        AudioClip clip = ResourceLoadHelper.LoadSystemSound(musicName);
        AudioManager.Instance.Play(AudioChannel.System, clip);
    }

    [Obsolete("하위 호환용 어댑터 메서드입니다. AudioClip.length를 직접 참조하세요.")]
    public float GetSystemSoundClipLength(string musicName)
    {
        AudioClip clip = ResourceLoadHelper.LoadSystemSound(musicName);
        return clip.length;
    }

    [Obsolete("AudioManager로 중계하는 어댑터 메서드입니다. AudioManager.Instance.Play(AudioChannel.SFX, clip)을 직접 사용하세요.")]
    public void PlayEffectSound(string musicName, AudioSource audioSource)
    {
        AudioClip clip = ResourceLoadHelper.LoadSFX(musicName);
        AudioManager.Instance.Play(AudioChannel.SFX, clip);
    }

    #endregion
}
