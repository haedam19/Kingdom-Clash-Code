using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.EventSystems.EventTrigger;

/* <스폰 규칙 메모>
 * 1. lane 웨이브와 lowland 웨이브 각각은 예약 시간이 빠른 순으로 스폰
 * 2. 한 웨이브 스폰이 완료되고 minimumWaveInterval초 후부터 예약 시간이 된 웨이브만 스폰 가능. (이 최소 쿨다운은 두 큐가 공유)
 * 3. Lowland 웨이브는 예약 시간에 더해 이전 Lowland 웨이브가 전멸했어야만 스폰 가능.
 * 4. lane 웨이브와 lowland 웨이브 둘 다 스폰 가능한 경우 이벤트 있는 웨이브 우선 -> 예약 시간 빠른 것 우선 -> 다 동일하면 lane부터
 * 5. 이벤트는 스폰 조건을 충족한 웨이브의 스폰 로직이 실제로 시작되어야 발생하며 효과음을 제외한 이벤트 재생까지 다 끝나야 스폰 종료로 판정.
 * 6. TriggeredWaves는 조건 충족 시 한 번 유효화되며 delay와 공통 간격, Lowland 전멸 조건 충족 후 일반 예약보다 우선.
 * 7. 트리거끼리는 이벤트 우선 -> 조건 충족 시각 우선 -> JSON 순서.
 */
public class EnemySpawnManager : MonoBehaviour
{
    // 각 Wave는 id와 steps로 구성된 딕셔너리로 구현, 각 step은 WaveStepData 객체로 구현
    class WaveStepData
    {
        public float delay;
        public UnitId[] spawnList; // 길이 11
    }

    class WaveData
    {
        public List<WaveStepData> Steps;
        public string spawnLocation;
        public bool IsBossWave;
    }

    private sealed class TriggeredWaveData
    {
        public int WaveId;
        public string TriggerTag;
        public int Threshold;
        public float Delay;
        public string Tag;
        public bool IsTriggered;
        public bool HasSpawned;
        public float TriggeredAt;
        public float ReadyAt;
    }

    private static EnemySpawnManager instance = null;
    public static EnemySpawnManager Instance { get { return instance; } }

    /// <summary>병력 생성과 등장 이벤트가 모두 끝난 뒤 통지합니다.</summary>
    public event Action<int> OnWaveSpawned;

    public bool IsSpawnScheduleComplete => spawnRoutineInitialized && !isSpawningWave && !HasPendingSpawns;
    private bool HasPendingSpawns => laneQueueIndex < LaneQueue.Count || lowlandQueueIndex < LowlandQueue.Count ||
        triggeredWaves.Any(wave => wave.IsTriggered && !wave.HasSpawned);

    internal static void ResetSessionState()
    {
        instance = null;
    }

    [Header("Spawn Data")]
    [SerializeField] string waveJsonFileName = "wave_data.json"; // Resources/Json 기준 파일명
#if UNITY_EDITOR
    [Tooltip("에디터에서 실행시 사용할 스폰 루틴 지정용. 빌드버전에서는 사용되지 않으니 주의 요망")]
    [SerializeField] string spawnRoutineJsonFileName = "spawn_routine_data_release.json"; // Resources/Json/SpawnRoutines/Editor 기준 파일명
#endif

    // 웨이브, 별칭 데이터 파싱 결과 캐시
    Dictionary<int, WaveData> waveDict; // 보스 여부는 데이터 로드 시 한 번 계산합니다.
    readonly List<(float gameTime, int waveId, string tag)> LowlandQueue = new List<(float gameTime, int waveId, string tag)>();
    readonly List<(float gameTime, int waveId, string tag)> LaneQueue = new List<(float gameTime, int waveId, string tag)>();
    readonly Dictionary<(bool isLowland, int queueIndex), int> bossReservations = new Dictionary<(bool, int), int>();
    [SerializeField, Min(0f)] private float minimumWaveInterval = 3f;
    private int lowlandQueueIndex;
    private int laneQueueIndex;
    private float lastWaveCompletedTime = float.NegativeInfinity;
    private int currentBossReservation = -1;
    private bool spawnRoutineInitialized;
    private bool isSpawningWave;
    private bool spawnScheduleCancelled;
    private readonly List<TriggeredWaveData> triggeredWaves = new List<TriggeredWaveData>();
    private readonly Dictionary<string, int> completedTagCounts = new Dictionary<string, int>(StringComparer.Ordinal);

    [Header("HP Bar Prefabs")]
    [SerializeField] protected GameObject hpBarPrefab; // 일반 척 유닛 체력바 프리팹
    [SerializeField] protected GameObject MiniBossHpBarPrefab; // 보병형 중간 보스 체력바 프리팹
    [SerializeField] protected GameObject MiniBossHorseHpBarPrefab; // 기병형 중간 보스 체력바 프리팹

    [Header("Spots")]
    [SerializeField] protected GameObject go_EnemySpawnPoints; // 적 유닛 스폰 지점 루트
    [SerializeField] protected GameObject go_wayPoints; // 적 유닛 웨이포인트 루트
    protected Vector3[] spawnPos = new Vector3[16]; // 루트로부터 16개 자식 위치 읽어 저장
    protected Vector3[] wayPoints = new Vector3[29]; // 루트로부터 45개 자식 위치 읽어 저장

    int _curSpawningWaveId; // 현재 스폰 중인 웨이브 id
    int _curWaveTotalSteps; // 현재 스폰 중인 웨이브의 총 스텝 수
    int _curWaveStepIdx; // 현재 스폰 중인 웨이브의 현재 스텝 인덱스 (0부터 시작)

    public void SpawnSysInit()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        // SpawnPos: 0 - 4 => Top / 5 - 9 => Bottom / 10 => BossTest / 11 ~ 15 => LowLand
        for (int i = 0; i < 16; i++)
            spawnPos[i] = go_EnemySpawnPoints.transform.GetChild(i).position;
        for (int i = 0; i < 29; i++)
            wayPoints[i] = go_wayPoints.transform.GetChild(i).position;

        LoadWaveData();
        LoadSpawnRoutineData();
        ResetCurrentWaveStepInfo();
    }

    void Start()
    {
        if (!spawnScheduleCancelled)
            StartCoroutine(SpawnRoutine());
    }

    public void CancelSpawnSchedule()
    {
        spawnScheduleCancelled = true;
        StopAllCoroutines();
        LaneQueue.Clear();
        LowlandQueue.Clear();
        triggeredWaves.Clear();
        bossReservations.Clear();
        isSpawningWave = false;
        ResetCurrentWaveStepInfo();

        // 스폰 코루틴을 중단하면 등장 연출이 잡고 있던 카메라와 이동 잠금도 해제해야 합니다.
        WaveEventOrchestrator waveEvents = WaveEventOrchestrator.Instance;
        if (waveEvents != null)
            waveEvents.enabled = false;
    }

    void LoadWaveData()
    {
        string resourcePath = $"Json/{Path.ChangeExtension(waveJsonFileName, null)}";
        TextAsset jsonAsset = Resources.Load<TextAsset>(resourcePath);
        if (jsonAsset == null)
        {
            Debug.LogError($"Wave JSON not found: {resourcePath}");
            return;
        }
        ParseWaveJson(jsonAsset.text);
    }

    void ParseWaveJson(string json)
    {
        ReadWaveJson(json, UnitAliasCatalog.Instance);
    }

    private void ReadWaveJson(string json, UnitAliasCatalog unitAliases)
    {
        waveDict = new Dictionary<int, WaveData>();
        var root = JObject.Parse(json);
        var waves = (JArray)root["waves"];
        // waves 순회 돌며 각 웨이브 데이터 파싱
        foreach (var wave in waves)
        {
            int waveId = (int)wave["id"];
            var steps = new List<WaveStepData>();
            string spawnLocation = wave.Value<string>("spawnLocation") ?? "Lane";
            int corretLengthForEachStep = (spawnLocation == "LowLand") ? 5 : 11; // 웨이브 타입에 따라 스텝 당 스폰 위치 개수 다름
            foreach (var step in (JArray)wave["steps"])
            {
                float delay = (float)step["delay"]; // 이번 Step의 이전 Step 대비 시간 Offset
                var spArr = (JArray)step["spawns"];
                // spArr 길이 체크
                if (spArr.Count != corretLengthForEachStep)
                {
                    Debug.LogError($"Wave {waveId}: spawns length must be {corretLengthForEachStep} (got {spArr.Count})");
                    continue;
                }
                UnitId[] spawns = new UnitId[11]; // 각 위치에 스폰할 유닛, 0이면 스폰 없음
                for (int i = 0; i < corretLengthForEachStep; i++)
                {
                    var token = spArr[i];
                    if (token.Type == JTokenType.Integer || token.Type == JTokenType.Float)
                    {
                        spawns[i] = UnitId.None; // 숫자면 0 취급
                    }
                    else if (token.Type == JTokenType.String)
                    {
                        if (unitAliases.TryGetUnitId(token.Value<string>(), out UnitId unitId))
                        {
                            spawns[i] = unitId;
                            continue;
                        }
                        else
                        {
                            Debug.LogWarning($"Invalid token found in wave data: {token.Type}. Treat as UnitId.None(=0).");
                            spawns[i] = UnitId.None;
                        }
                    }
                }
                steps.Add(new WaveStepData { delay = delay, spawnList = spawns });
            }
            int bossCount = steps.Sum(step => step.spawnList.Count(IsBoss));
            if (bossCount > 1)
            {
                Debug.LogError($"Wave {waveId}: 보스는 전체 스텝을 합쳐 최대 한 기만 포함할 수 있습니다. 이 웨이브를 제외합니다.");
                continue;
            }
            waveDict[waveId] = new WaveData { Steps = steps, spawnLocation = spawnLocation, IsBossWave = bossCount == 1 };
        }
        Debug.Log($"Wave JSON parsed. Waves loaded: {waveDict.Count}");
    }

    void LoadSpawnRoutineData()
    {
#if UNITY_EDITOR
        string path = $"Assets/Resources/Json/SpawnRoutines/Editor/{spawnRoutineJsonFileName}";
        TextAsset spawnRoutine = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(path);
#else
#if DEVELOPMENT_BUILD
        const string path = "Json/SpawnRoutines/spawn_routine_data_develop";
#else
        const string path = "Json/SpawnRoutines/spawn_routine_data_release";
#endif
        TextAsset spawnRoutine = Resources.Load<TextAsset>(path);
#endif
        if (spawnRoutine == null)
        {
            Debug.LogError($"Spawn Routine JSON not found: {path}");
            return;
        }
        ParseSpawnRoutineData(spawnRoutine.text);
    }

    void ParseSpawnRoutineData(string json)
    {
        JObject root = JObject.Parse(json);
        List<(float gameTime, int waveId, string tag)> spawnRoutine = BuildSpawnRoutine(root);
        BuildSpawnQueues(spawnRoutine);
        ParseTriggeredWaves(root);
        RelicDropPRD.Init(BuildRelicDropChances(spawnRoutine, ObjectPool.Instance.GetObjectInfoArray()));
        Managers.GamePhaseManager?.Initialize(spawnRoutine.Where(entry => waveDict[entry.waveId].IsBossWave)
            .Select(entry => entry.gameTime));
        OverrideObjectPoolEnemyCount();
    }

    private List<(float gameTime, int waveId, string tag)> BuildSpawnRoutine(
        JObject root, System.Random seededRandom = null)
    {
        float ParseTimeString(string timeStr)
        {
            var parts = timeStr.Split(':');
            if (parts.Length != 2)
                throw new FormatException($"Invalid time format: {timeStr}");
            if (!int.TryParse(parts[0], out int minutes) || minutes < 0)
                throw new FormatException($"Invalid minutes: {timeStr}");
            if (!int.TryParse(parts[1], out int seconds) || seconds < 0 || seconds > 59)
                throw new FormatException($"Invalid seconds: {timeStr}");
            return minutes * 60f + seconds;
        }

        List<(float gameTime, int waveId, string tag)> spawnRoutine = new List<(float gameTime, int waveId, string tag)>();

        // 1. 스페셜 웨이브 파싱
        var specialWaves = (JArray)root["specialWaves"];
        foreach (var sw in specialWaves)
        {
            List<int> candidateWaveIds = sw["candidateWaveIDs"].ToObject<List<int>>();
            List<string> timeStrs = sw["candidateTimes"].ToObject<List<string>>();
            List<float> candidateTimes = new List<float>();
            foreach (var ts in timeStrs)
            {
                try
                {
                    candidateTimes.Add(ParseTimeString(ts));
                }
                catch (FormatException ex)
                {
                    Debug.LogError(ex.Message);
                }
            }
            int min = sw["min"].Value<int>();
            int max = sw["max"].Value<int>();
            // Exception handling
            if (min < 0 || max < 0 || max > candidateTimes.Count || min > max)
            {
                Debug.LogError("Invalid min/max in special wave");
                continue;
            }
            if (candidateWaveIds.Count == 0)
            {
                Debug.LogError("No waveIds specified in special wave.");
                continue;
            }
            if (candidateTimes.Count == 0)
            {
                Debug.LogError("No times specified in special wave.");
                continue;
            }
            System.Random random = seededRandom ?? new System.Random();
            int spawnCount = seededRandom?.Next(min, max + 1) ?? UnityEngine.Random.Range(min, max + 1); //최종 결정된 스폰 횟수
            List<float> times = candidateTimes.OrderBy(x => random.Next()).Take(spawnCount).ToList(); // candidateTimes에서 랜덤하게 spawnCount개 선택
            foreach (float t in times)
            {
                int pickedWaveId = candidateWaveIds[random.Next(candidateWaveIds.Count)];
                if (!IsValidWave(pickedWaveId))
                {
                    Debug.LogError($"Invalid waveId in specialWaves: {pickedWaveId}");
                    continue;
                }
                spawnRoutine.Add((t, pickedWaveId, ReadOptionalTag(sw)));
            }
        }

        // 2. 일반 웨이브 파싱
        var routine = (JArray)root["routine"];
        foreach (var entry in routine)
        {
            string timeStr = entry["time"].Value<string>();
            List<int> candidateWaveIds = entry["candidateWaveIDs"].ToObject<List<int>>();
            if (candidateWaveIds.Count == 0)
            {
                Debug.LogError($"No waveIds specified for time {timeStr}.");
                continue;
            }
            try
            {
                float gameTime = ParseTimeString(timeStr);
                int pickedWaveId = candidateWaveIds[seededRandom?.Next(candidateWaveIds.Count) ?? UnityEngine.Random.Range(0, candidateWaveIds.Count)];
                if (!IsValidWave(pickedWaveId))
                {
                    Debug.LogError($"Invalid waveId in routine: {pickedWaveId}");
                    continue;
                }
                spawnRoutine.Add((gameTime, pickedWaveId, ReadOptionalTag(entry)));
            }
            catch (FormatException ex)
            {
                Debug.LogError(ex.Message);
            }
        }

        return spawnRoutine.OrderBy(entry => entry.gameTime)
            .ThenBy(entry => waveDict[entry.waveId].spawnLocation == "LowLand" ? 1 : 0).ToList();
    }

    public static bool IsBoss(UnitId id)
    {
        return id == UnitId.Boss_1 || id == UnitId.Boss_2 || id == UnitId.Boss_3;
    }

    IEnumerator SpawnWave(int waveId, int bossReservation = -1)
    {
        if (waveDict == null || !waveDict.TryGetValue(waveId, out WaveData waveData))
        {
            Debug.LogWarning($"Wave {waveId} not found in data. Fallback to legacy.");
            yield return StartCoroutine(SpawnWaveLegacy(waveId));   // fallback to legacy
            yield break;
        }
        List<WaveStepData> waveSteps = waveData.Steps;
        if (waveData.IsBossWave)
            Managers.GamePhaseManager?.BeginBossWave(bossReservation);

        bool isLowLand = waveData.spawnLocation == "LowLand";
        int waveStepLength = isLowLand ? 5 : 11; // LowLand 웨이브는 스텝 리스트 길이가 5
        int spawnPosOffset = isLowLand ? 11 : 0; // LowLand 웨이브는 spawnPos[11] ~ spawnPos[15] 사용

        _curSpawningWaveId = waveId;
        _curWaveTotalSteps = waveSteps.Count;
        _curWaveStepIdx = 0;

        // WaveDict에서 읽어온 웨이브 스텝 리스트 순차 실행
        for (int stepIndex = 0; stepIndex < waveSteps.Count; stepIndex++)
        {
            var step = waveSteps[stepIndex];
            float stepReadyTime = Managers.timeManager.GameTime + Mathf.Max(0f, step.delay);
            while (Managers.timeManager.GameTime < stepReadyTime)
            {
                if (IsGameEnded) yield break;
                yield return null;
            }

            for (int pos = 0; pos < waveStepLength; pos++)
            {
                if (Managers.GamePhaseManager != null && Managers.GamePhaseManager.CurrentPhase == GamePhaseManager.Phase.Ended)
                    yield break;
                UnitId unit = step.spawnList[pos];
                if (IsBoss(unit) && Managers.GamePhaseManager != null)
                {
                    yield return Managers.GamePhaseManager.WaitForBossSlot(bossReservation);
                    if (!Managers.GamePhaseManager.CanSpawnBoss(bossReservation))
                        yield break;
                }
                // 동시 실행 중인 웨이브가 스텝 정보를 덮어쓰지 않도록 생성 직전에 설정합니다.
                _curSpawningWaveId = waveId;
                _curWaveTotalSteps = waveSteps.Count;
                _curWaveStepIdx = stepIndex;
                currentBossReservation = bossReservation;
                Spawn(unit, spawnPosOffset + pos);
                currentBossReservation = -1;
            }
        }

        ResetCurrentWaveStepInfo();
    }

    virtual protected IEnumerator SpawnWaveLegacy(int type)
    {
        switch (type)
        {
            case 1:
                Spawn(0, 2);
                Spawn(0, 7);
                yield return new WaitForSeconds(1.5f);
                Spawn(0, 1); Spawn(0, 3);
                Spawn(0, 6); Spawn(0, 8);
                yield return new WaitForSeconds(1.5f);
                Spawn(2, 2);
                Spawn(2, 7);
                break;
            case 2:
                Spawn(1, 1); Spawn(1, 3);
                Spawn(1, 6); Spawn(1, 8);
                yield return new WaitForSeconds(1.5f);
                Spawn(0, 2);
                Spawn(0, 7);
                yield return new WaitForSeconds(0.75f);
                Spawn(0, 0); Spawn(0, 4);
                Spawn(0, 5); Spawn(0, 9);
                break;
            case 3:
                Spawn(0, 0); Spawn(0, 2); Spawn(0, 4);
                Spawn(0, 5); Spawn(0, 7); Spawn(0, 9);
                yield return new WaitForSeconds(1.5f);
                Spawn(0, 1); Spawn(2, 2); Spawn(0, 3);
                Spawn(0, 6); Spawn(2, 7); Spawn(0, 8);
                break;
            case 4:
                Spawn(1, 0); Spawn(1, 2); Spawn(1, 4);
                Spawn(1, 5); Spawn(1, 7); Spawn(1, 9);
                yield return new WaitForSeconds(1.5f);
                Spawn(0, 0); Spawn(0, 1); Spawn(0, 3); Spawn(0, 4);
                Spawn(0, 5); Spawn(0, 6); Spawn(0, 8); Spawn(0, 9);
                break;
            case 5:
                Spawn(0, 1); Spawn(0, 3);
                Spawn(0, 6); Spawn(0, 8);
                yield return new WaitForSeconds(1.5f);
                Spawn(1, 2);
                Spawn(1, 7);
                yield return new WaitForSeconds(0.75f);
                Spawn(2, 1); Spawn(2, 2); Spawn(2, 3);
                Spawn(2, 6); Spawn(2, 7); Spawn(2, 8);
                break;
            case 6:
                Spawn(0, 0); Spawn(0, 2); Spawn(0, 4);
                Spawn(0, 5); Spawn(0, 7); Spawn(0, 9);
                yield return new WaitForSeconds(1.5f);
                Spawn(0, 0); Spawn(0, 4);
                Spawn(0, 5); Spawn(0, 9);
                yield return new WaitForSeconds(1.5f);
                Spawn(2, 0); Spawn(2, 2); Spawn(2, 4);
                Spawn(2, 5); Spawn(2, 7); Spawn(2, 9);
                break;
            case 7:
                Spawn(1, 5); Spawn(1, 7); Spawn(1, 9);
                yield return new WaitForSeconds(1.5f);
                Spawn(2, 6); Spawn(2, 8);
                yield return new WaitForSeconds(0.75f);
                Spawn(0, 0); Spawn(0, 2); Spawn(0, 4);
                Spawn(2, 5); Spawn(2, 7); Spawn(2, 9);
                break;
            case 8:
                Spawn(1, 0); Spawn(1, 2); Spawn(1, 4);
                yield return new WaitForSeconds(1.5f);
                Spawn(2, 1); Spawn(2, 3);
                yield return new WaitForSeconds(0.75f);
                Spawn(2, 0); Spawn(2, 2); Spawn(2, 4);
                Spawn(0, 5); Spawn(0, 7); Spawn(0, 9);
                break;
            case 9:
                Spawn(0, 2);
                Spawn(0, 7);
                yield return new WaitForSeconds(0.75f);
                Spawn(0, 1); Spawn(0, 3);
                Spawn(0, 6); Spawn(0, 8);
                yield return new WaitForSeconds(0.75f);
                Spawn(0, 0); Spawn(1, 2); Spawn(0, 4);
                Spawn(0, 5); Spawn(1, 7); Spawn(0, 9);
                yield return new WaitForSeconds(0.75f);
                Spawn(2, 0); Spawn(2, 2); Spawn(2, 4);
                Spawn(2, 5); Spawn(2, 7); Spawn(2, 9);
                break;
            case 10:
                Spawn(0, 1); Spawn(0, 3);
                Spawn(0, 6); Spawn(0, 8);
                yield return new WaitForSeconds(0.75f);
                Spawn(0, 0); Spawn(0, 2); Spawn(0, 4);
                Spawn(0, 5); Spawn(0, 7); Spawn(0, 9);
                yield return new WaitForSeconds(1.5f);
                Spawn(2, 0); Spawn(2, 2); Spawn(2, 4);
                Spawn(2, 5); Spawn(2, 7); Spawn(2, 9);
                break;
            case 11:
                Spawn(0, 1); Spawn(0, 3);
                Spawn(0, 6); Spawn(0, 8);
                yield return new WaitForSeconds(1.5f);
                Spawn(1, 0); Spawn(1, 2); Spawn(1, 4);
                Spawn(1, 5); Spawn(1, 7); Spawn(1, 9);
                yield return new WaitForSeconds(0.75f);
                Spawn(2, 0); Spawn(2, 2); Spawn(2, 4);
                Spawn(2, 5); Spawn(2, 7); Spawn(2, 9);
                break;
            case 12:
                Spawn(0, 1); Spawn(0, 3);
                yield return new WaitForSeconds(0.75f);
                Spawn(0, 0); Spawn(0, 2); Spawn(0, 4);
                Spawn(0, 6); Spawn(0, 8);
                yield return new WaitForSeconds(0.75f);
                Spawn(0, 1); Spawn(0, 3);
                Spawn(0, 5); Spawn(0, 7); Spawn(0, 9);
                yield return new WaitForSeconds(0.75f);
                Spawn(1, 0); Spawn(1, 2); Spawn(1, 4);
                Spawn(1, 5); Spawn(1, 7); Spawn(1, 9);
                yield return new WaitForSeconds(0.75f);
                Spawn(2, 0); Spawn(2, 1); Spawn(2, 2); Spawn(2, 3); Spawn(2, 4);
                Spawn(2, 5); Spawn(2, 6); Spawn(2, 7); Spawn(2, 8); Spawn(2, 9);
                break;
            case 13:
                Spawn(0, 1); Spawn(0, 3);
                Spawn(0, 6); Spawn(0, 8);
                yield return new WaitForSeconds(0.75f);
                Spawn(0, 0); Spawn(0, 2); Spawn(0, 4);
                Spawn(0, 5); Spawn(0, 7); Spawn(0, 9);
                yield return new WaitForSeconds(1.125f);
                Spawn(1, 1); Spawn(1, 3);
                Spawn(1, 6); Spawn(1, 8);
                yield return new WaitForSeconds(0.75f);
                Spawn(1, 0); Spawn(1, 2); Spawn(1, 4);
                Spawn(1, 5); Spawn(1, 7); Spawn(1, 9);
                yield return new WaitForSeconds(0.75f);
                Spawn(2, 0); Spawn(2, 2); Spawn(2, 4);
                Spawn(2, 5); Spawn(2, 7); Spawn(2, 9);
                break;
            case 14:
                Spawn(0, 1); Spawn(0, 3);
                Spawn(0, 6); Spawn(0, 8);
                yield return new WaitForSeconds(0.75f);
                Spawn(0, 0); Spawn(0, 2); Spawn(0, 4);
                Spawn(0, 5); Spawn(0, 7); Spawn(0, 9);
                yield return new WaitForSeconds(0.75f);
                Spawn(1, 0); Spawn(1, 1); Spawn(1, 2); Spawn(1, 3); Spawn(1, 4);
                Spawn(1, 5); Spawn(1, 6); Spawn(1, 7); Spawn(1, 8); Spawn(1, 9);
                yield return new WaitForSeconds(0.75f);
                Spawn(2, 0); Spawn(2, 2); Spawn(2, 4); Spawn(2, 6); Spawn(2, 8);
                break;
            case 15:
                Spawn(1, 0); Spawn(1, 1); Spawn(1, 2); Spawn(1, 3); Spawn(1, 4);
                Spawn(1, 5); Spawn(1, 7); Spawn(1, 9);
                yield return new WaitForSeconds(0.75f);
                Spawn(2, 1); Spawn(2, 3);
                Spawn(0, 5); Spawn(0, 6); Spawn(0, 7); Spawn(0, 8); Spawn(0, 9);
                yield return new WaitForSeconds(0.75f);
                for(int i = 0; i < 10; i++)
                    Spawn(1, i);
                yield return new WaitForSeconds(0.75f);
                Spawn(2, 0); Spawn(2, 2); Spawn(2, 4);
                Spawn(2, 6); Spawn(2, 8);
                break;
        }
    }

    virtual protected void Spawn(int unitType, int spawnPosIdx)
    {
        if (spawnScheduleCancelled)
            return;

        // 오브젝트풀에서 종류에 맞는 유닛 Dequeue
        GameObject enemy = null;
        UnitId id = (UnitId)unitType;
        if (ObjectPool.Instance.unitQueueDict.TryGetValue(id, out var queue))
        {
            if (queue.Count > 0)
            {
                enemy = queue.Dequeue();
            }
            else
            {
                Debug.LogWarning($"Object pool for {id} is empty.");
            }
        }

        // 유닛 Dequeue 실패 시
        if (enemy is null)
        {
            Debug.LogError($"스폰시스템에 잘못된 유닛 코드{unitType}가 입력되었습니다.");
            return;
        }

        // 스폰 지점과 웨이포인트 설정
        enemy.transform.position = spawnPos[spawnPosIdx];
        FSM fsm = enemy.GetComponent<FSM>();
        fsm.wayPoints.Clear();
        switch (spawnPosIdx)
        {
            case 0:
            case 1:
            case 2:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx]);
                fsm.wayPoints.Add(wayPoints[5]);
                fsm.wayPoints.Add(wayPoints[spawnPosIdx + 7]);
                fsm.wayPoints.Add(wayPoints[12]);
                break;
            case 3:
            case 4:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx]);
                fsm.wayPoints.Add(wayPoints[6]);
                fsm.wayPoints.Add(wayPoints[spawnPosIdx + 7]);
                fsm.wayPoints.Add(wayPoints[13]);
                break;
            case 5:
            case 6:
            case 7:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx + 9]);
                fsm.wayPoints.Add(wayPoints[19]);
                fsm.wayPoints.Add(wayPoints[spawnPosIdx + 16]);
                fsm.wayPoints.Add(wayPoints[26]);
                break;
            case 8:
            case 9:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx + 9]);
                fsm.wayPoints.Add(wayPoints[20]);
                fsm.wayPoints.Add(wayPoints[spawnPosIdx + 16]);
                fsm.wayPoints.Add(wayPoints[27]);
                break;
            case 11:
            case 12:
            case 13:
            case 14:
            case 15:
                float xOffset = CalculateLowLandWayPoint(_curSpawningWaveId, _curWaveTotalSteps, _curWaveStepIdx);
                fsm.wayPoints.Add(new Vector3(xOffset, 0f, 0f) + spawnPos[spawnPosIdx]);
                if (!enemy.GetComponent<TotemGuards>())
                    enemy.AddComponent<TotemGuards>();
                break;
        }
        if (spawnPosIdx < 11)
            fsm.wayPoints.Add(wayPoints[28]); // 넥서스로 가는 경우

        fsm.curWayPointIdx = 0;
        fsm.curWayPoint = fsm.wayPoints[fsm.curWayPointIdx];


        var orch = WaveEventOrchestrator.Instance;
        AIController controller = enemy.GetComponent<AIController>();
        if (orch && orch.IsCameraEventActive)
        {
            // 웨이브 이벤트 중 waiting 상태로 만들고 정렬 위치 설정
            float alignOffset = CalculateWaitingAlignOffset(_curSpawningWaveId, _curWaveTotalSteps, _curWaveStepIdx);
            fsm.spawnPos = spawnPos[spawnPosIdx];
            fsm.waitingAlignOffset = new Vector3(alignOffset, 0f, 0f);
            controller.EnterWaitState(true); // FSM 자체 로직으로 바꿀 수 있는 state가 아니므로 조절을 controller 쪽에서 담당
        }
        if (controller.type == UnitController.UnitType.Enemy || controller.type == UnitController.UnitType.MiniBoss)
        {
            GameObject hpBarObj;
            if (controller.type == UnitController.UnitType.Enemy)
                hpBarObj = hpBarPrefab;
            else // MiniBoss
            {
                if (controller.transform.Find("HorseRoot"))
                {
                    hpBarObj = MiniBossHorseHpBarPrefab;
                }
                else
                {
                    hpBarObj = MiniBossHpBarPrefab;
                }
            }
                

            RectTransform hpFrameRect = Instantiate(hpBarObj
                , Camera.main.WorldToScreenPoint(enemy.transform.position)
                , Quaternion.identity
                , ObjectPool.Instance.hpBarCanvas)
                .GetComponent<RectTransform>();
            Slider hpBar = hpFrameRect.GetComponentInChildren<Slider>();
            controller.hpFrameRect = hpFrameRect;
            controller.hpBar = hpBar;
        }
        enemy.AddComponent<KillCountTicket>();
        enemy.SetActive(true);
        if (IsBoss(id) && Managers.GamePhaseManager != null)
            Managers.GamePhaseManager.RegisterBoss(currentBossReservation, controller);
    }

    virtual protected void Spawn(UnitId id, int spawnPosIdx)
    {
        if (id == UnitId.None)
            return;
        Spawn((int)id, spawnPosIdx);
    }

    private static bool IsGameEnded => GamePhaseManager.Instance != null &&
        GamePhaseManager.Instance.CurrentPhase == GamePhaseManager.Phase.Ended;

    private void BuildSpawnQueues(IEnumerable<(float gameTime, int waveId, string tag)> schedule)
    {
        LowlandQueue.Clear();
        LaneQueue.Clear();
        bossReservations.Clear();
        lowlandQueueIndex = 0;
        laneQueueIndex = 0;
        lastWaveCompletedTime = float.NegativeInfinity;
        spawnRoutineInitialized = true;
        isSpawningWave = false;
        completedTagCounts.Clear();
        triggeredWaves.Clear();
        int bossReservation = 0;

        foreach ((float gameTime, int waveId, string tag) entry in schedule.OrderBy(entry => entry.gameTime)
            .ThenBy(entry => waveDict[entry.waveId].spawnLocation == "LowLand" ? 1 : 0))
        {
            bool isLowland = waveDict[entry.waveId].spawnLocation == "LowLand";
            List<(float gameTime, int waveId, string tag)> queue = isLowland ? LowlandQueue : LaneQueue;
            if (waveDict[entry.waveId].IsBossWave)
                bossReservations.Add((isLowland, queue.Count), bossReservation++);
            queue.Add(entry);
        }
    }

    private bool IsQueueHeadReady(bool isLowland, float gameTime)
    {
        List<(float gameTime, int waveId, string tag)> queue = isLowland ? LowlandQueue : LaneQueue;
        int index = isLowland ? lowlandQueueIndex : laneQueueIndex;
        if (index >= queue.Count || queue[index].gameTime > gameTime)
            return false;

        // 두 목록 사이에서도 기존 보스 예약 순서를 보존합니다.
        return !bossReservations.TryGetValue((isLowland, index), out int reservation) ||
            GamePhaseManager.Instance == null || reservation == GamePhaseManager.Instance.NextBossReservation;
    }

    private bool TrySelectNextWave(float gameTime, bool lowlandCleared, out bool isLowland)
    {
        isLowland = false;
        if (IsGameEnded || gameTime < lastWaveCompletedTime + Mathf.Max(0f, minimumWaveInterval))
            return false;

        bool laneReady = IsQueueHeadReady(false, gameTime);
        bool lowlandReady = lowlandCleared && IsQueueHeadReady(true, gameTime);
        if (!laneReady && !lowlandReady)
            return false;
        if (!laneReady || !lowlandReady)
        {
            isLowland = lowlandReady;
            return true;
        }

        WaveEventOrchestrator events = WaveEventOrchestrator.Instance;
        bool laneHasEvent = events != null && events.HasWaveEvent(LaneQueue[laneQueueIndex].waveId);
        bool lowlandHasEvent = events != null && events.HasWaveEvent(LowlandQueue[lowlandQueueIndex].waveId);
        isLowland = laneHasEvent != lowlandHasEvent ? lowlandHasEvent :
            LowlandQueue[lowlandQueueIndex].gameTime < LaneQueue[laneQueueIndex].gameTime;
        return true;
    }

    private bool IsLowlandCleared()
    {
        return TotemSystem.instance != null && TotemSystem.instance.Guards.Count == 0;
    }

    virtual protected IEnumerator SpawnRoutine()
    {
        // 한 실행 경로에서 일반 예약과 발동한 트리거를 처리해 이벤트 중복을 막습니다.
        try
        {
            while (HasPendingSpawns)
            {
                if (IsGameEnded) yield break;
                if (!Managers.HasInstance || !Managers.Instance.play || Time.timeScale <= 0f)
                {
                    yield return null;
                    continue;
                }

                float gameTime = Managers.timeManager.GameTime;
                bool lowlandCleared = IsLowlandCleared();
                bool isLowland = false;
                if (!TrySelectTriggeredWave(gameTime, lowlandCleared, out TriggeredWaveData triggered) &&
                    !TrySelectNextWave(gameTime, lowlandCleared, out isLowland))
                {
                    yield return null;
                    continue;
                }

                List<(float gameTime, int waveId, string tag)> queue = isLowland ? LowlandQueue : LaneQueue;
                int index = isLowland ? lowlandQueueIndex : laneQueueIndex;
                int waveId = triggered != null ? triggered.WaveId : queue[index].waveId;
                string tag = triggered != null ? triggered.Tag : queue[index].tag;
                int reservationIndex = triggered == null && bossReservations.TryGetValue((isLowland, index), out int reservation)
                    ? reservation : -1;
                isSpawningWave = true;
                try
                {
                    GamePhaseManager phases = GamePhaseManager.Instance;
                    if (reservationIndex >= 0 && phases != null)
                    {
                        yield return phases.WaitForBossSlot(reservationIndex);
                        if (IsGameEnded || !phases.CanSpawnBoss(reservationIndex)) yield break;
                    }
                    if (IsGameEnded) yield break;

                    if (triggered != null) triggered.HasSpawned = true;
                    else if (isLowland) lowlandQueueIndex++;
                    else laneQueueIndex++;
                    WaveSpawnActionDelegate spawn = id => SpawnWave(id, reservationIndex);
                    WaveEventOrchestrator events = WaveEventOrchestrator.Instance;
                    if (events != null)
                        yield return events.SpawnWaveWithEvent(waveId, spawn);
                    else
                        yield return spawn(waveId);

                    if (IsGameEnded) yield break;
                    lastWaveCompletedTime = Managers.timeManager.GameTime;
                    // 승리 판정이나 외부 완료 통지보다 먼저 후속 웨이브를 유효화합니다.
                    RecordTagCompletion(tag, lastWaveCompletedTime);
                    isSpawningWave = false;
                    OnWaveSpawned?.Invoke(waveId);
                }
                finally
                {
                    isSpawningWave = false;
                }
                Managers.Instance.TryWin();
            }
            if (Managers.HasInstance) Managers.Instance.TryWin();
            Debug.Log("[RegularSpawnRoutine] Completed all scheduled waves.");
        }
        finally
        {
            isSpawningWave = false;
            currentBossReservation = -1;
            ResetCurrentWaveStepInfo();
        }
    }

    private static string ReadOptionalTag(JToken entry)
    {
        JToken tag = entry["tag"];
        if (tag == null || tag.Type == JTokenType.Null) return null;
        if (tag.Type != JTokenType.String)
        {
            Debug.LogError("Spawn routine: tag는 문자열이어야 합니다.");
            return null;
        }
        return tag.Value<string>();
    }

    private void ParseTriggeredWaves(JObject root, System.Random seededRandom = null)
    {
        triggeredWaves.Clear();
        JToken token = root["TriggeredWaves"];
        if (token == null) return;
        if (!(token is JArray definitions))
        {
            Debug.LogError("TriggeredWaves는 배열이어야 합니다.");
            return;
        }

        for (int i = 0; i < definitions.Count; i++)
        {
            JToken entry = definitions[i];
            if (!(entry is JObject) || !(entry["candidateWaveIDs"] is JArray candidates) || candidates.Count == 0 ||
                entry["triggerTag"]?.Type != JTokenType.String || string.IsNullOrWhiteSpace(entry.Value<string>("triggerTag")) ||
                entry["threshold"]?.Type != JTokenType.Integer ||
                !int.TryParse(entry["threshold"].ToString(), out int threshold) || threshold <= 0 ||
                (entry["delay"]?.Type != JTokenType.Integer && entry["delay"]?.Type != JTokenType.Float))
            {
                Debug.LogError($"TriggeredWaves[{i}]: candidateWaveIDs, triggerTag, 양의 정수 threshold, 숫자 delay가 필요합니다.");
                continue;
            }
            double delay = entry["delay"].Value<double>();
            if (double.IsNaN(delay) || double.IsInfinity(delay) || delay < 0d || delay > float.MaxValue)
            {
                Debug.LogError($"TriggeredWaves[{i}]: delay는 유한한 0 이상의 숫자여야 합니다.");
                continue;
            }

            List<int> waveIds = new List<int>();
            foreach (JToken candidate in candidates)
            {
                if (candidate.Type != JTokenType.Integer || !int.TryParse(candidate.ToString(), out int waveId) ||
                    !IsValidWave(waveId) || waveDict[waveId].IsBossWave)
                {
                    Debug.LogError($"TriggeredWaves[{i}]: 후보는 존재하는 일반/미니보스 웨이브여야 하며 보스는 허용하지 않습니다.");
                    waveIds.Clear();
                    break;
                }
                waveIds.Add(waveId);
            }
            if (waveIds.Count == 0) continue;
            triggeredWaves.Add(new TriggeredWaveData
            {
                WaveId = waveIds[seededRandom?.Next(waveIds.Count) ?? UnityEngine.Random.Range(0, waveIds.Count)],
                TriggerTag = entry.Value<string>("triggerTag"),
                Threshold = threshold,
                Delay = (float)delay,
                Tag = ReadOptionalTag(entry)
            });
        }
    }

    private void RecordTagCompletion(string tag, float gameTime)
    {
        if (string.IsNullOrWhiteSpace(tag)) return;
        completedTagCounts.TryGetValue(tag, out int count);
        completedTagCounts[tag] = count + 1;
        foreach (TriggeredWaveData wave in triggeredWaves)
        {
            if (wave.IsTriggered || !completedTagCounts.TryGetValue(wave.TriggerTag, out int completed) ||
                completed < wave.Threshold) continue;
            wave.IsTriggered = true;
            wave.TriggeredAt = gameTime;
            wave.ReadyAt = gameTime + wave.Delay;
            Managers.Instance.goalKillCount += GetWaveUnitCount(wave.WaveId);
        }
    }

    private bool TrySelectTriggeredWave(float gameTime, bool lowlandCleared, out TriggeredWaveData selected)
    {
        selected = null;
        if (IsGameEnded || gameTime < lastWaveCompletedTime + Mathf.Max(0f, minimumWaveInterval)) return false;
        WaveEventOrchestrator events = WaveEventOrchestrator.Instance;
        foreach (TriggeredWaveData wave in triggeredWaves)
        {
            if (!wave.IsTriggered || wave.HasSpawned || wave.ReadyAt > gameTime ||
                (waveDict[wave.WaveId].spawnLocation == "LowLand" && !lowlandCleared)) continue;
            bool hasEvent = events != null && events.HasWaveEvent(wave.WaveId);
            bool selectedHasEvent = selected != null && events != null && events.HasWaveEvent(selected.WaveId);
            // 같은 조건이면 순서를 바꾸지 않아 JSON에 적힌 순서를 보존합니다.
            if (selected == null || (hasEvent && !selectedHasEvent) ||
                (hasEvent == selectedHasEvent && wave.TriggeredAt < selected.TriggeredAt))
                selected = wave;
        }
        return selected != null;
    }

    bool IsValidWave(int id)
    {
        return waveDict != null && waveDict.ContainsKey(id);
    }

    void ResetCurrentWaveStepInfo()
    {
        _curSpawningWaveId = -1;
        _curWaveStepIdx = -1;
        _curWaveTotalSteps = -1;
    }

    private int GetWaveUnitCount(int waveId)
    {
        return waveDict[waveId].Steps.Sum(step => step.spawnList.Count(id => id != UnitId.None));
    }

    private List<List<float>> BuildRelicDropChances(
        IEnumerable<(float gameTime, int waveId, string tag)> spawnRoutine, ObjectInfo[] unitPrefabs)
    {
        Dictionary<UnitId, float> chanceByUnit = new Dictionary<UnitId, float>();
        foreach (ObjectInfo info in unitPrefabs)
        {
            if (info.goPrefab.TryGetComponent(out RelicDropper dropper))
                chanceByUnit[info.unitId] = dropper.dropChance;
        }

        List<List<float>> dropChances = new List<List<float>>();
        Dictionary<string, int> tagCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach ((float gameTime, int waveId, string tag) entry in spawnRoutine)
            AppendWave(entry.waveId, entry.tag);

        return dropChances;

        void AppendWave(int waveId, string tag)
        {
            List<float> waveChances = new List<float>();
            foreach (WaveStepData step in waveDict[waveId].Steps)
            {
                foreach (UnitId unitId in step.spawnList)
                {
                    if (unitId == UnitId.None) continue;
                    chanceByUnit.TryGetValue(unitId, out float chance);
                    waveChances.Add(chance);
                }
            }
            dropChances.Add(waveChances);

            if (string.IsNullOrWhiteSpace(tag)) return;

            tagCounts.TryGetValue(tag, out int count);
            tagCounts[tag] = ++count;

            // 계산용 순서에서는 임계값에 도달한 웨이브 바로 뒤에 트리거를 추가한다.
            foreach (TriggeredWaveData wave in triggeredWaves)
            {
                if (wave.TriggerTag == tag && wave.Threshold == count)
                    AppendWave(wave.WaveId, wave.Tag);
            }
        }
    }

    private Dictionary<UnitId, int> BuildEnemyPoolCounts()
    {
        Dictionary<UnitId, int> counts = new Dictionary<UnitId, int>();
        IEnumerable<int> waveIds = LaneQueue.Concat(LowlandQueue).Select(wave => wave.waveId)
            .Concat(triggeredWaves.Select(wave => wave.WaveId));
        foreach (int waveId in waveIds)
        {
            foreach (WaveStepData step in waveDict[waveId].Steps)
            {
                foreach (UnitId unitId in step.spawnList)
                {
                    if (unitId == UnitId.None) continue;
                    counts.TryGetValue(unitId, out int count);
                    counts[unitId] = count + 1;
                }
            }
        }
        return counts;
    }

    void OverrideObjectPoolEnemyCount()
    {
        // 풀은 모든 트리거를 준비하지만, 처치 목표에는 확정된 일반 예약만 포함합니다.
        Managers.Instance.goalKillCount = LaneQueue.Concat(LowlandQueue).Sum(wave => GetWaveUnitCount(wave.waveId));
        ObjectPool.Instance.OverrideEnemyObjectInfoCOunt(BuildEnemyPoolCounts());
    }

    #region Algin Offset Calculation
    float CalculateWaitingAlignOffset(int waveId, int totalSteps, int currentStepIdx)
    {
        const float offsetPerSecond = -10f;
        if (!waveDict.TryGetValue(waveId, out WaveData waveData))
        {
            Debug.LogError($"Wave {waveId} not found in data.");
            return 0f;
        }

        float totalDelayAfterThisStep = 0f;
        for (int i = currentStepIdx + 1; i < totalSteps; i++)
        {
            var step = waveData.Steps[i];
            totalDelayAfterThisStep += step.delay;
        }
        return totalDelayAfterThisStep * offsetPerSecond;

    }

    float CalculateLowLandWayPoint(int waveId, int totalSteps, int currentStepIdx)
    {
        const float defaultOffset = -100f;
        const float offsetPerSecond = 10f;
        if (!waveDict.TryGetValue(waveId, out WaveData waveData))
        {
            Debug.LogError($"Wave {waveId} not found in data.");
            return 0f;
        }

        float totalDelayAfterThisStep = 0f;
        for (int i = 0; i <= currentStepIdx; i++)
        {
            var step = waveData.Steps[i];
            totalDelayAfterThisStep += step.delay;
        }
        return totalDelayAfterThisStep * offsetPerSecond + defaultOffset;
    }
    #endregion
}

