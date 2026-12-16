using Newtonsoft.Json.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using TMPro;

public delegate IEnumerator WaveSpawnActionDelegate(int waveId);

public class WaveEventOrchestrator : MonoBehaviour
{
    [System.Serializable]
    public class WaveEvent
    {
        public string uiBannerText;
        public string audioStinger;
        public string vfxPrelude;
        public Vector2 focusTarget2D;
        public float cameraHoldDuration;

        [System.Serializable]
        public class CameraMove
        {
            public Vector2 focusTarget2D;
            public float cameraHoldDuration;
            public Vector3 FocusTarget3D => new Vector3(focusTarget2D.x, focusTarget2D.y, -10f);
        }

        public CameraMove cameraMove; // null�̸� ī�޶� �̵� ����
    }

    private const string SpawnEventSoundPath = "Sound/SFX/SpawnEvent";

    [System.Serializable]
    private class EventSound
    {
        public string key;
        public AudioClip clip;
        public AudioChannel channel = AudioChannel.System;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [SerializeField] private List<EventSound> eventSounds = new List<EventSound>();

    private static WaveEventOrchestrator instance;
    public static WaveEventOrchestrator Instance { get { return instance; } }

    internal static void ResetSessionState()
    {
        instance = null;
    }
    public bool IsCameraEventActive { get; private set; }
    public bool IsWaveEventActive { get; private set; }
    private bool eventCancelled;
    private BannerPresenter activePresenter;
    private BannerHandle activeBanner;
    private UnitDirectory waitingDirectory;
    private CameraFollow eventCamera;


    public enum State { WAITING, IN_EVENT, SPAWN_PERMISSION, RESUME_GAME }
    public State currentState = State.WAITING;
    public Dictionary<int, WaveEvent> eventDict = new Dictionary<int, WaveEvent>(); // Key: wave id, Value: event details 

    public string eventDataFile = "spawn_event_data.json";
    [SerializeField, Min(0f)] private float minimumBannerDuration = 3f;

    public void SpawnSysInit()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        LoadEventData();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void LoadEventData()
    {
        string resourcePath = $"Json/{Path.ChangeExtension(eventDataFile, null)}";
        TextAsset jsonAsset = Resources.Load<TextAsset>(resourcePath);
        if (jsonAsset == null)
        {
            Debug.LogError($"Wave event JSON not found: {resourcePath}");
            return;
        }
        ParseEventJson(jsonAsset.text);
    }

    void ParseEventJson(string json)
    {
        eventDict.Clear();

        var root = JObject.Parse(json);
        var events = (JArray)root["events"];
        foreach (var entry in events)
        {
            int waveId = entry["waveId"].Value<int>();
            var ev = entry["event"];

            var waveEvent = new WaveEvent
            {
                uiBannerText = ev["uiBannerText"]?.Value<string>(),
                audioStinger = ev["audioStinger"]?.Type == JTokenType.Null ? null : ev["audioStinger"]?.Value<string>(),
                vfxPrelude = ev["vfxPrelude"]?.Type == JTokenType.Null ? null : ev["vfxPrelude"]?.Value<string>(),
                cameraMove = null
            };

            var cam = ev["cameraMove"];
            if (cam != null && cam.Type != JTokenType.Null)
            {
                // cameraMove�� ������ ���� �Ľ�
                var focus = cam["focusTarget"];
                var hold = cam["cameraHoldDuration"];
                if (focus != null && focus.Type != JTokenType.Null)
                {
                    waveEvent.cameraMove = new WaveEvent.CameraMove
                    {
                        focusTarget2D = new Vector2(
                            focus["x"].Value<float>(),
                            focus["y"].Value<float>()),
                        cameraHoldDuration = (hold?.Value<float>()) ?? 0f
                    };
                }
                else
                {
                    Debug.LogWarning($"cameraMove present but focusTarget missing for waveId {waveId}. Ignoring cameraMove block.");
                }
            }

            if (eventDict.ContainsKey(waveId))
            {
                Debug.LogWarning($"Duplicate waveId {waveId} in event data. Overwriting previous value.");
            }
            eventDict[waveId] = waveEvent;
        }

        Debug.Log($"[WaveEventOrchestrator] Parsed {eventDict.Count} events from JSON.");
    }

    public bool HasWaveEvent(int waveId)
    {
        return eventDict.ContainsKey(waveId);
    }

    // 호출자가 이벤트 종료까지 기다려 다른 웨이브와의 중복 실행을 막습니다.
    public IEnumerator SpawnWaveWithEvent(int waveId, WaveSpawnActionDelegate spawnWave)
    {
        if (IsGameEnded) yield break;
        if (eventDict.TryGetValue(waveId, out WaveEvent waveEvent))
            yield return PlayWaveSpawnEvent(waveId, waveEvent, spawnWave);
        else
            yield return spawnWave(waveId);
    }

    private void PlayAudioStinger(string clipName)
    {
        if (string.IsNullOrWhiteSpace(clipName))
            return;

        foreach (EventSound sound in eventSounds)
        {
            if (sound.key != clipName)
                continue;

            if (sound.clip != null && AudioManager.Instance != null)
                AudioManager.Instance.Play(sound.channel, sound.clip, sound.volume);
            return;
        }

        // Resources 기준 상대 경로에는 파일 확장자를 포함하지 않습니다.
        string resourcePath = $"{SpawnEventSoundPath}/{clipName}";
        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        if (clip == null)
        {
            Debug.LogWarning($"[WaveEventOrchestrator] 스폰 이벤트 사운드를 찾을 수 없습니다: {resourcePath} (확장자 제외)");
            return;
        }

        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("[WaveEventOrchestrator] AudioManager가 없어 스폰 이벤트 사운드를 재생하지 못했습니다.");
            return;
        }

        // 추적 대상을 전달하지 않아 거리 감쇠 없는 2D 사운드로 재생합니다.
        AudioManager.Instance.Play(AudioChannel.SFX, clip, 0.35f);
    }

    private static bool IsGameEnded => GamePhaseManager.Instance != null &&
        GamePhaseManager.Instance.CurrentPhase == GamePhaseManager.Phase.Ended;

    private bool IsEventCancelled => eventCancelled || IsGameEnded;

    private IEnumerator WaitForEventSeconds(float duration)
    {
        float endTime = Time.time + Mathf.Max(0f, duration);
        while (Time.time < endTime && !IsEventCancelled)
            yield return null;
    }

    IEnumerator PlayWaveSpawnEvent(int waveId, WaveEvent ev, WaveSpawnActionDelegate spawn)
    {
        eventCancelled = false;
        IsWaveEventActive = true;
        currentState = State.IN_EVENT;
        try
        {
            if (IsEventCancelled) yield break;
            if (ev.cameraMove != null)
            {
                IsCameraEventActive = true;
                waitingDirectory = UnitDirectory.Instance;
                waitingDirectory.EnterWaitingAll();
                eventCamera = Camera.main.GetComponent<CameraFollow>();
                IEnumerator cameraMove = Managers.Instance.EventCameraMove(Camera.main.transform.position, ev.cameraMove.FocusTarget3D);
                try
                {
                    while (!IsEventCancelled && cameraMove.MoveNext())
                        yield return cameraMove.Current;
                }
                finally
                {
                    (cameraMove as System.IDisposable)?.Dispose();
                }
            }
            if (IsEventCancelled) yield break;

            PlayAudioStinger(ev.audioStinger);
            activePresenter = BannerPresenter.Instance;
            float bannerVisibleAt = Time.time;
            if (!string.IsNullOrEmpty(ev.uiBannerText))
            {
                if (activePresenter == null)
                    Debug.LogError("[WaveEventOrchestrator] BannerPresenter가 없습니다.");
                else
                {
                    activeBanner = activePresenter.Request(ev.uiBannerText, BannerPriority.Wave);
                    while (activeBanner != null && !activeBanner.IsVisible && !activeBanner.IsClosed)
                    {
                        if (IsEventCancelled) yield break;
                        yield return null;
                    }
                    bannerVisibleAt = Time.time;
                }
            }
            if (IsEventCancelled) yield break;

            currentState = State.SPAWN_PERMISSION;
            yield return spawn(waveId);
            if (IsEventCancelled) yield break;
            if (activeBanner != null && activePresenter != null)
            {
                yield return WaitForEventSeconds(minimumBannerDuration - (Time.time - bannerVisibleAt));
                if (IsEventCancelled) yield break;
                activePresenter.Close(activeBanner);
                // 닫기 요청뿐 아니라 실제 페이드아웃 완료까지 스폰 시간에 포함합니다.
                while (activeBanner != null && !activeBanner.IsClosed)
                {
                    if (IsEventCancelled) yield break;
                    yield return null;
                }
            }

            currentState = State.RESUME_GAME;
            if (ev.cameraMove != null)
                yield return WaitForEventSeconds(ev.cameraMove.cameraHoldDuration);
        }
        finally
        {
            ReleaseEventState();
        }
    }

    private void ReleaseEventState()
    {
        if (activePresenter != null && activeBanner != null)
            activePresenter.Close(activeBanner);
        activePresenter = null;
        activeBanner = null;

        if (IsCameraEventActive)
        {
            if (waitingDirectory != null)
                waitingDirectory.ExitWaitingAll();
            if (eventCamera != null)
            {
                PlayerController player = FindAnyObjectByType<PlayerController>();
                if (player != null)
                    eventCamera.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
                eventCamera.inCameraEvent = false;
            }
        }
        waitingDirectory = null;
        eventCamera = null;
        IsCameraEventActive = false;
        IsWaveEventActive = false;
        currentState = State.WAITING;
    }

    private void OnDisable()
    {
        eventCancelled = true;
        ReleaseEventState();
    }
}
