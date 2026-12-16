using System;
using UnityEngine;

/// <summary>플레이어의 사운드 설정과 재생 요청을 담당합니다.</summary>
[DisallowMultipleComponent]
public class PlayerAudio : MonoBehaviour
{
    [Serializable]
    private sealed class Sound
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("리스폰")]
    [SerializeField] private Sound respawn = new Sound();

    private Transform soundOrigin;

    private void Awake()
    {
        PlayerController controller = GetComponentInParent<PlayerController>();
        soundOrigin = controller != null ? controller.transform : transform;
    }

    public void PlayRespawn()
    {
        if (respawn == null || respawn.clip == null || AudioManager.Instance == null)
            return;

        Transform target = soundOrigin != null ? soundOrigin : transform;
        AudioManager.Instance.Play(AudioChannel.SFX, respawn.clip, respawn.volume, followTarget: target);
    }
}
