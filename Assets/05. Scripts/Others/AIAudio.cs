using System;
using UnityEngine;

/// <summary>AI 유닛의 공통 사운드 설정과 재생 요청을 담당합니다.</summary>
[DisallowMultipleComponent]
public class AIAudio : MonoBehaviour
{
    [Serializable]
    protected sealed class Sound
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        public bool spatialPlayback = true;
    }

    [Header("스폰")]
    [SerializeField] private Sound spawn = new Sound();

    [Header("기본 공격")]
    [SerializeField] private Sound basicAttack = new Sound();

    [Header("피격 및 사망")]
    [SerializeField] private Sound hit = new Sound();
    [SerializeField] private Sound death = new Sound();

    private Transform soundOrigin;

    protected virtual void Awake()
    {
        AIController controller = GetComponentInParent<AIController>();
        soundOrigin = controller != null ? controller.transform : transform;
    }

    public void PlaySpawn()
    {
        Play(spawn);
    }

    public void PlayBasicAttack()
    {
        Play(basicAttack);
    }

    public void PlayHit()
    {
        Play(hit);
    }

    public void PlayDeath()
    {
        Play(death);
    }

    protected void Play(Sound sound)
    {
        if (sound == null || sound.clip == null || AudioManager.Instance == null)
            return;

        Transform target = soundOrigin != null ? soundOrigin : transform;
        AudioManager.Instance.Play(AudioChannel.SFX,
            sound.clip, sound.volume,
            followTarget: sound.spatialPlayback ? target : null);
    }
}
