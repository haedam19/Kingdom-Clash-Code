using System;
using System.Collections.Generic;
using UnityEngine;

public enum AudioChannel
{
    BGM,
    SFX,
    System,
    UI
}

/// <summary>
/// 채널별 AudioGroup을 매핑하여 관리하고 재생 요청을 위임하는 핸들러 컴포넌트입니다.
/// </summary>
public class AudioGroupHandler : MonoBehaviour
{
    [Serializable]
    public struct GroupEntry
    {
        public AudioChannel Channel;
        public AudioGroup Group;
    }

    [SerializeField] private List<GroupEntry> _groupEntries = new List<GroupEntry>();

    private readonly Dictionary<AudioChannel, AudioGroup> _groupMap = new Dictionary<AudioChannel, AudioGroup>();

    private void Awake()
    {
        InitializeGroupMap();
    }

    private void InitializeGroupMap()
    {
        _groupMap.Clear();

        for (int i = 0; i < _groupEntries.Count; i++)
        {
            GroupEntry entry = _groupEntries[i];
            _groupMap[entry.Channel] = entry.Group;
        }
    }

    public AudioSource Play(AudioChannel channel, AudioClip clip, float volume = 1f, float pitch = 1f, bool loop = false, float startTime = 0f, Transform followTarget = null)
    {
        return _groupMap[channel].PlayAudio(clip, volume, pitch, loop, startTime, followTarget);
    }
}
