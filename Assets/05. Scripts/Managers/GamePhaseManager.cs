using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>확정된 보스 예약과 실제 전장 상태를 기준으로 페이즈를 관리합니다.</summary>
[DisallowMultipleComponent]
public class GamePhaseManager : MonoBehaviour
{
    public static GamePhaseManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    internal static void ResetSessionState()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Managers와 같은 오브젝트에 있으므로 중복 컴포넌트만 제거합니다.
            Destroy(this);
            return;
        }
        Instance = this;
    }

    public enum Phase { Normal, Boss, Final, Ended }

    [Header("페이즈 BGM")]
    [SerializeField] private AudioClip normalBgm;
    [FormerlySerializedAs("bgmVolume")]
    [SerializeField, Range(0f, 1f)] private float normalBgmVolume = 1f;
    [SerializeField] private AudioClip bossBgm;
    [SerializeField, Range(0f, 1f)] private float bossBgmVolume = 1f;
    [SerializeField] private AudioClip finalBgm;
    [SerializeField, Range(0f, 1f)] private float finalBgmVolume = 1f;
    [Header("보스 퇴각")]
    [SerializeField, Min(0f)] private float retreatLeadTime = 10f;

    private readonly List<float> bossSpawnTimes = new List<float>();
    private AIController boss;
    private int nextBossIndex;
    private int activeBossIndex = -1;
    private int phaseBossIndex = -1;
    private AudioSource bgmSource;
    private AudioClip playingBgm;
    private bool musicStarted;

    public Phase CurrentPhase { get; private set; } = Phase.Normal;
    public int ScheduledBossCount => bossSpawnTimes.Count;
    public int NextBossReservation => nextBossIndex;
    public AIController ActiveBoss => boss;
    public float? BossRetreatTime => boss != null && activeBossIndex + 1 < bossSpawnTimes.Count
        ? bossSpawnTimes[activeBossIndex + 1] - retreatLeadTime : (float?)null;
    public event Action<Phase> PhaseChanged;

    /// <summary>무작위 선택이 끝난 예약을 시간순으로, 등장 한 번당 하나씩 받습니다.</summary>
    public void Initialize(IEnumerable<float> scheduledBossTimes)
    {
        ReleaseBoss();
        bossSpawnTimes.Clear();
        bossSpawnTimes.AddRange(scheduledBossTimes);
        nextBossIndex = 0;
        activeBossIndex = -1;
        phaseBossIndex = -1;
        ChangePhase(Phase.Normal);
    }

    /// <summary>보스 개체 생성 전, 해당 웨이브의 스폰 처리가 시작될 때 호출합니다.</summary>
    public void BeginBossWave(int reservationIndex)
    {
        if (CurrentPhase == Phase.Ended || reservationIndex < nextBossIndex ||
            reservationIndex < phaseBossIndex || reservationIndex >= bossSpawnTimes.Count)
            return;

        phaseBossIndex = reservationIndex;
        ChangePhase(reservationIndex == bossSpawnTimes.Count - 1 ? Phase.Final : Phase.Boss);
    }

    private void Start()
    {
        musicStarted = true;
        PlayPhaseBgm();
    }

    private void Update()
    {
        if (CurrentPhase == Phase.Ended || !Managers.HasInstance || !Managers.Instance.play)
            return;

        EvaluateBossTimeout(Managers.timeManager.GameTime);
    }

    private void EvaluateBossTimeout(float gameTime)
    {
        if (boss == null)
        {
            ReleaseBoss();
            LeaveBossPhase();
            return;
        }

        if (boss.isAlive && BossRetreatTime.HasValue && gameTime >= BossRetreatTime.Value)
            boss.Retreat();
    }

    /// <summary>동시 생성을 막고 앞선 예약과 퇴장 애니메이션의 완료를 기다립니다.</summary>
    public IEnumerator WaitForBossSlot(int reservationIndex)
    {
        while (CurrentPhase != Phase.Ended && reservationIndex >= nextBossIndex)
        {
            if (reservationIndex == nextBossIndex)
            {
                if (boss == null)
                    yield break;
                if (boss.isAlive)
                    boss.Retreat();
            }
            yield return null;
        }
    }

    public bool CanSpawnBoss(int reservationIndex)
    {
        return CurrentPhase != Phase.Ended && boss == null &&
            reservationIndex == nextBossIndex && reservationIndex < bossSpawnTimes.Count;
    }

    public void RegisterBoss(int reservationIndex, AIController spawnedBoss)
    {
        if (spawnedBoss == null || spawnedBoss.type != UnitController.UnitType.Boss ||
            !spawnedBoss.isAlive || !CanSpawnBoss(reservationIndex))
            throw new InvalidOperationException("보스는 예약 순서대로 한 기씩 등록해야 합니다.");

        BeginBossWave(reservationIndex);
        ReleaseBoss();
        boss = spawnedBoss;
        activeBossIndex = reservationIndex;
        nextBossIndex++;
        boss.OnDied += LeaveBossPhase;
        boss.OnRetreatStarted += LeaveBossPhase;
    }

    private void LeaveBossPhase()
    {
        // 최종 페이즈는 마지막 보스의 생존 여부와 관계없이 게임 종료까지 유지합니다.
        // 다음 웨이브가 이미 시작됐다면 이전 보스의 종료 알림으로 되돌리지 않습니다.
        if (CurrentPhase == Phase.Boss && activeBossIndex == phaseBossIndex)
            ChangePhase(Phase.Normal);
    }

    public void EndGame()
    {
        ChangePhase(Phase.Ended);
        ReleaseBoss();
    }

    private void ChangePhase(Phase phase)
    {
        if (CurrentPhase == phase)
            return;
        CurrentPhase = phase;
        if (musicStarted)
            PlayPhaseBgm();
        PhaseChanged?.Invoke(phase);
    }

    private void PlayPhaseBgm()
    {
        if (CurrentPhase == Phase.Ended)
        {
            return;
        }

        if (normalBgm == null)
            normalBgm = Resources.Load<AudioClip>("Sound/BGM/BGM_Game");
        AudioClip clip = CurrentPhase == Phase.Final ? finalBgm :
            CurrentPhase == Phase.Boss ? bossBgm : normalBgm;
        float volume = CurrentPhase == Phase.Final ? finalBgmVolume :
            CurrentPhase == Phase.Boss ? bossBgmVolume : normalBgmVolume;
        if (clip == null)
        {
            clip = normalBgm;
            volume = normalBgmVolume;
        }
        if (clip == null || AudioManager.Instance == null)
            return;
        if (playingBgm == clip && bgmSource != null && bgmSource.isPlaying)
        {
            bgmSource.volume = volume;
            return;
        }

        StopBgm();
        bgmSource = AudioManager.Instance.Play(AudioChannel.BGM, clip, volume, loop: true);
        playingBgm = clip;
    }

    private void StopBgm()
    {
        if (bgmSource != null && bgmSource.clip == playingBgm)
            bgmSource.Stop();
        bgmSource = null;
        playingBgm = null;
    }

    private void ReleaseBoss()
    {
        if (boss != null)
        {
            boss.OnDied -= LeaveBossPhase;
            boss.OnRetreatStarted -= LeaveBossPhase;
        }
        boss = null;
    }

    private void OnDestroy()
    {
        ReleaseBoss();
        StopBgm();
        if (Instance == this)
            Instance = null;
    }
}
