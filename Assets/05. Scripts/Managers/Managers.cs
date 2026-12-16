using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions.Must;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Managers : MonoBehaviour
{
    /// <summary>
    /// 게임에서 사용되는 자원을 관리하는 매니저 관리용 클래스
    /// 게임 로직과 의존성 유지를 위해서만 확장하고, 이외의 경우에는 하위 클래스로 분류할 것.
    /// </summary>
  
    private static Managers _instance = null;
    public static Managers Instance {  get { Init(); return _instance; } } // 실행 시점 확인 필요

    // 씬 종료/앱 종료로 매니저가 파괴되는 중이면 true.
    // 이 동안에는 Init()이 재생성을 건너뛴다. (OnDestroy 등 파괴 콜백에서의 Instance 접근으로 인한 누출 방지)
    private static bool isShuttingDown = false;
    private static int shuttingDownSceneHandle = -1;

    /// <summary> 인스턴스 생성 없이 존재 여부만 조회한다. 파괴 시점 콜백에서는 Instance 대신 이걸 쓸 것. </summary>
    public static bool HasInstance => !isShuttingDown && _instance != null;
    internal static bool IsPlaying => HasInstance && _instance.play;

    // SubManagers
    private static DataUpdateManager dataUpdateManager = null;
    public static ReinforcementManager reinforcementManager = null;
    public static UIInteractionManager UI = null;
    public static TimeManager timeManager = null;
    public static AudioManager audioManager = null;
    public static SoundManager soundManager = null;
    public static ConfigManager configManager = null;
    public static MercenaryManager mercenaryManager = null;
    public static GoldManager goldManager = null;
    public static TutorialManager tutorialManager = null;
    public static TurretManager turretManager = null;
    public static RelicManager relicManager = null;
    public static BuffManager buffManager = null;
    private static GamePhaseManager gamePhaseManager;
    public static GamePhaseManager GamePhaseManager
    {
        get
        {
            // 스폰 시스템의 Awake가 먼저 실행되어도 같은 오브젝트에서 참조를 확보하기 위해 이렇게 처리
            if (gamePhaseManager == null)
            {
                Managers managers = Instance;
                if (managers != null)
                    gamePhaseManager = managers.GetComponent<GamePhaseManager>();
            }
            return gamePhaseManager;
        }
    }
    public bool IsTutorial => tutorialManager != null;

    public GameObject playerInstance;
    private PlayerController playerCtrl;
    public PlayerController PlayerCtrl
    {
        get
        {
            if (playerCtrl == null)
            {
                if (playerInstance != null)
                {
                    playerCtrl = playerInstance.GetComponent<PlayerController>();
                }
                else
                {
                    Debug.LogError("플레이어 인스턴스가 할당되지 않았습니다.");
                }
            }
            return playerCtrl;
        }
    }

    GameObject StartUI;
    Button StartButton;
    GameObject GameOverText;
    GameObject GameWinText;
    Button RestartButtonLose;
    Button RestartButtonWin;

    public bool play;
    private bool gameEnded;

    // 승리 연출
    Coroutine winCoroutine = null;
    const float winSlomoLength = 0.7f;
    const float winSlomoTimeScale = 0.33f;
    private float? timeScaleBeforeVictory;

    /// <summary>
    /// Sets the play state and emits a global movement lock when paused.
    /// </summary>
    public void SetPlay(bool value)
    {
        if (play == value)
            return;

        play = value;
        if (play)
            MoveControlEvents.Release(this, MovementControlReason.GlobalPause);
        else
            MoveControlEvents.Acquire(this, MovementControlReason.GlobalPause);
    }

    public bool enableGoldDrop;

    [Header("Kill Counter")]
    public int goalKillCount = 0;
    [SerializeField] private int currentKillCount = 0;
    public int CurrentKillCount
    {
        get { return currentKillCount; }
        set 
        { 
            currentKillCount = value;
            TryWin();
        }
    }

    private bool CanWin()
    {
        EnemySpawnManager spawner = EnemySpawnManager.Instance;
        return !gameEnded && play && goalKillCount > 0 && currentKillCount >= goalKillCount &&
            (spawner == null || spawner.IsSpawnScheduleComplete);
    }

    public void TryWin()
    {
        if (CanWin()) Win();
    }

    protected void Awake()
    {
        // 씬 재로드 등으로 새 Managers가 살아나면 종료 상태 해제
        isShuttingDown = false;
        _instance = this;
        gamePhaseManager = GetComponent<GamePhaseManager>();

        #region ManagerInitiation
        // 의존성 유지를 위해 반드시 하위 매니저들은 Managers 클래스 초기화 이후 초기화 되어야함.
        // TODO : 의존성 관리, 매니저 컴포넌트 -> 클래스로 변경(Monobehaviour 제거)
        if (dataUpdateManager == null)
        {
            dataUpdateManager = gameObject.AddComponent<DataUpdateManager>();
        }
        //if (reinforcementManager == null)
        //{
        //    reinforcementManager = gameObject.AddComponent<ReinforcementManager>();
        //}
        if (UI == null)
        {
            UI = gameObject.AddComponent<UIInteractionManager>();
        }
        if(timeManager == null)
        {
            timeManager = gameObject.AddComponent<TimeManager>();
        }
        if (audioManager == null)
        {
            audioManager = AudioManager.Instance;
        }
        if (soundManager == null)
        {
            soundManager = SoundManager.Instance;
        }
        if (GamePhaseManager == null)
            soundManager.Initialize("BGM_Game");
        if (configManager == null)
        {
            configManager = gameObject.AddComponent<ConfigManager>();
        }
        if(mercenaryManager == null)
        {
            mercenaryManager = gameObject.AddComponent<MercenaryManager>();
        }
        if(goldManager == null)
        {
            goldManager = gameObject.AddComponent<GoldManager>();
        }
        if (tutorialManager == null)
        {
            tutorialManager = FindObjectOfType<TutorialManager>();
        }
        if(turretManager == null)
        {
            turretManager = FindObjectOfType<TurretManager>();
        }
        if(relicManager == null)
        {
            relicManager = gameObject.AddComponent<RelicManager>();
        }
        if (buffManager == null)
        {
            buffManager = gameObject.AddComponent<BuffManager>();
        }

        #endregion

        // Binding Player
        if (!playerInstance)
            playerInstance = GameObject.Find("Player (Standard)");
        SetPlay(true);
        enableGoldDrop = false;
    }

    void OnDestroy()
    {
        RestoreVictoryTimeScale();

        // 다른 인스턴스의 파괴로 현재 판의 상태를 정리하지 않습니다.
        if (_instance != null && _instance != this)
            return;

        isShuttingDown = true;
        shuttingDownSceneHandle = gameObject.scene.handle;
        play = false;
        if (UI != null)
            UI.UIManager?.ReleasePause();
        ResetSessionState();
    }

    void OnApplicationQuit()
    {
        isShuttingDown = true;
        shuttingDownSceneHandle = gameObject.scene.handle;
    }

    static void Init()
    {
        // TODO : Managers 오브젝트 없을 경우 새로만들기. 여러개 있을 경우 제거하기 등등 단일 개체로 관리 구현
        // TODO : Initiation Scene에서 매니저 생성 후 유지 시키고, 다시 Initiation 씬으로는 이동하지 않도록 구현
        if (isShuttingDown)
        {
            // 새 씬의 스폰 초기화가 Managers.Awake보다 먼저 접근할 수 있습니다.
            // 종료 중인 씬에서는 재생성하지 않고, 다른 씬의 기존 매니저만 연결합니다.
            GameObject nextManagers = GameObject.Find("@Managers");
            if (nextManagers == null || nextManagers.scene.handle == shuttingDownSceneHandle)
                return;

            _instance = nextManagers.GetComponent<Managers>();
            if (_instance == null)
                return;
            isShuttingDown = false;
        }

        if (_instance == null)
        {
            GameObject mgr = GameObject.Find("@Managers");

            if (mgr == null)
            {
                Debug.Log("Mangager Not Found");
                mgr = new GameObject { name = "@Managers" };
                Debug.Log("Manager Generated");
                mgr.AddComponent<Managers>();
            }
            _instance = mgr.GetComponent<Managers>();
            // DontDestroyOnLoad(mgr);
        }
        else
        {
            //Debug.LogWarning("There is another Managers class. Destroying gameobject needed");
        }
    }

    public void Win()
    {
        winCoroutine = StartCoroutine(CompleteVictory(false));
    }

    public void WinImmediately()
    {
        winCoroutine = StartCoroutine(CompleteVictory(true));
    }

    private IEnumerator CompleteVictory(bool clearRemainingEnemies)
    {
        if (!TryEndGame())
            yield break;

        if (clearRemainingEnemies)
        {
            EnemySpawnManager.Instance?.CancelSpawnSchedule();
            DefeatRemainingEnemies();
        }

        UI?.CloseAllPopups();

        // 팝업 외의 일시정지가 해제되면 연출 시작
        while (Time.timeScale <= 0.00001f)
            yield return null;

        float slomoEndTime = Time.time + winSlomoLength;
        timeScaleBeforeVictory = Time.timeScale;
        Time.timeScale = winSlomoTimeScale;
        while (Time.time < slomoEndTime)
        {
            yield return null;
        }
        RestoreVictoryTimeScale();
        yield return new WaitForSeconds(1.75f);
        Transform uiRoot = GameObject.Find("@UI_Root").transform;
        GameObject gameClearBanner = Resources.Load<GameObject>("Prefabs/GameClearBanner");
        Instantiate(gameClearBanner, uiRoot);
    }

    private void RestoreVictoryTimeScale()
    {
        if (!timeScaleBeforeVictory.HasValue)
            return;

        // 다른 경로가 이미 시간 배율을 바꿨으면 그 값을 유지합니다.
        if (Time.timeScale == winSlomoTimeScale)
            Time.timeScale = timeScaleBeforeVictory.Value;

        timeScaleBeforeVictory = null;
    }

    private void DefeatRemainingEnemies()
    {
        UnitDirectory directory = UnitDirectory.Instance;
        if (directory == null)
            return;

        // 사망 콜백이 등록 목록을 변경할 수 있으므로 복사본을 순회합니다.
        List<UnitController> units = new List<UnitController>(directory.AliveUnits);
        foreach (UnitController unit in units)
        {
            if (unit == null || !unit.isAlive || unit.gameObject.scene != gameObject.scene)
                continue;

            switch (unit.type)
            {
                case UnitController.UnitType.Enemy:
                case UnitController.UnitType.MiniBoss:
                case UnitController.UnitType.Boss:
                    unit.health = 0f;
                    unit.Dead();
                    break;
            }
        }
    }

    public void Lose()
    {
        if (!TryEndGame())
            return;

        Transform uiRoot = GameObject.Find("@UI_Root").transform;
        GameObject gameOverBanner = Resources.Load<GameObject>("Prefabs/GameOverBanner");
        Instantiate(gameOverBanner, uiRoot);
    }

    private bool TryEndGame()
    {
        if (gameEnded)
            return false;

        // 사망 이벤트와 KillCountTicket이 연달아 호출되어도 결과는 한 번만 처리합니다.
        gameEnded = true;
        GamePhaseManager?.EndGame();
        SetPlay(false);
        enableGoldDrop = false;
        return true;
    }

    public IEnumerator RespawnPlayer(float time)
    {
        // 리스폰 타이머가 있다면 실행. 없으면 코드 내부적으로 리스폰 시간만큼 대기
        RespawnTimer respawnTimer = FindObjectOfType<RespawnTimer>();
        if (respawnTimer)
        {
            yield return StartCoroutine(respawnTimer.SetRespawnTimer(time));
        }
        else
        {
            Debug.LogError("RespawnTimer not found in the scene.");
            yield return new WaitForSeconds(time);
        }
            

        playerInstance.transform.position = new Vector3(19.62f, 0f, 0f);
        playerInstance.GetComponent<Collider2D>().enabled = true;
        PlayerController controller = playerInstance.GetComponent<PlayerController>();
        // controller.enabled = true;
        controller.Initialize();
        StartCoroutine(controller.InvincibleByRespawn(3f));
        GameObject mainCam = GameObject.Find("Main Camera");
        mainCam.GetComponent<CameraFollow>().ImmediatelyMoveToTarget();
        mainCam.GetComponent<CameraDeathEffect>().RecoverFromDeath();
    }

    void StopGame()
    {
        Time.timeScale = 0f;
    }

    void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public IEnumerator EventCameraMove(Vector3 startPos, Vector3 endPos)
    {
        Camera cam = Camera.main;
        CameraFollow cameraFollow = cam.GetComponent<CameraFollow>();
        cameraFollow.inCameraEvent = true; // 카메라 이벤트 시작
        

        // z좌표를 cam의 z좌표로 고정
        float fixedZ = cam.transform.position.z;
        startPos.z = fixedZ;
        endPos.z = fixedZ;

        float totalTime = 1.25f;
        float accelTime = 0.25f;
        float constTime = 0.75f;
        float decelTime = 0.25f;

        float distance = Vector3.Distance(startPos, endPos);

        // 최고 속도 계산 (등가속도 운동 공식 활용)
        // S = 0.5*a*t1^2 + vmax*t2 + 0.5*(-a)*t3^2
        // 가속, 등속, 감속 구간의 거리 합 = 전체 거리
        // a = vmax / t1, 감속은 -a
        // S = 0.5*vmax*t1 + vmax*t2 + 0.5*vmax*t3
        //    = vmax * (0.5*t1 + t2 + 0.5*t3)
        float vmax = distance / (0.5f * accelTime + constTime + 0.5f * decelTime);

        float elapsed = 0f;
        Vector3 prevPos = startPos;

        while (elapsed < totalTime)
        {
            float t = elapsed;
            float curDist = 0f;

            if (t < accelTime)
            {
                // 가속 구간: s = 0.5 * a * t^2
                float a = vmax / accelTime;
                curDist = 0.5f * a * t * t;
            }
            else if (t < accelTime + constTime)
            {
                // 등속 구간
                float a = vmax / accelTime;
                float accelDist = 0.5f * a * accelTime * accelTime;
                float constDist = vmax * (t - accelTime);
                curDist = accelDist + constDist;
            }
            else
            {
                // 감속 구간: s = vmax * t3 - 0.5 * a * t3^2
                float a = vmax / accelTime;
                float accelDist = 0.5f * a * accelTime * accelTime;
                float constDist = vmax * constTime;
                float t3 = t - (accelTime + constTime);
                float decelDist = vmax * t3 - 0.5f * a * t3 * t3;
                curDist = accelDist + constDist + decelDist;
            }

            float ratio = Mathf.Clamp01(curDist / distance);
            cam.transform.position = Vector3.Lerp(startPos, endPos, ratio);

            elapsed += Time.deltaTime;
            yield return null;
        }

        cam.transform.position = endPos; // 최종 위치 보정
    }

    #region Tutorial Mode Only
    public void ExitTutorial()
    {
        if (!IsTutorial)
            return; // 튜토리얼 모드 아니면 실행 X
        AsyncLoadingSceneManager.LoadScene("MainMap v2.1.0");
    }

    #endregion

    /// <summary>이전 판의 정적 상태를 정리합니다. 오디오와 씬 전환 요청은 유지합니다.</summary>
    private static void ResetSessionState()
    {
        // 파괴 순서에 관계없이 이전 판의 콜백이 실행되지 않게 먼저 구독을 끊습니다.
        MoveControlEvents.ResetSessionState();
        RelicEvents.ResetSessionState();
        KillRewardEvents.ResetSessionState();

        UnitAliasCatalog.ResetSessionState();
        ObjectPool.ResetSessionState();
        UnitDirectory.ResetSessionState();
        EnemySpawnManager.ResetSessionState();
        WaveEventOrchestrator.ResetSessionState();
        global::GamePhaseManager.ResetSessionState();
        TotemSystem.ResetSessionState();
        RelicCategoryCounter.ResetSessionState();
        BannerPresenter.ResetSessionState();
        RelicDropper.ResetSessionState();
        StatComponentBase.ResetSessionState();

        _instance = null;
        gamePhaseManager = null;
        dataUpdateManager = null;
        reinforcementManager = null;
        UI = null;
        timeManager = null;
        configManager = null;
        mercenaryManager = null;
        goldManager = null;
        tutorialManager = null;
        turretManager = null;
        relicManager = null;
        buffManager = null;
    }
}
