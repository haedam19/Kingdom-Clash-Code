using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.Text;
using UnityEngine.Audio;
using StatSystem;

[RequireComponent(typeof(PlayerStatComponent))]
public class PlayerController : UnitController
{
    [Header("<<<Player>>>")]
    [SerializeField] private PlayerStatConfig statConfig;

    private Vector2 targetPosition;
    private bool _movementAllowed = true;
    [SerializeField] private bool enableLegacyClickMove = false;
    private TilemapAStarClickMover _tilemapAStarClickMover;
    private bool _wasAStarPathMoving;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private DebugTools _debugTools;
#endif

    private AudioMixer audioMixer;
    public AudioSource audioSource;

    public GameObject dashArrow;
    public SpriteRenderer playerSprite;
    bool inHitEffect = false;

    // Q가 다른 스킬 막는 쪽과 막지 않는 쪽 중 더 좋은 쪽 테스트를 위한 코드입니다. 
    public bool Q_Exclusivity = false;
    public bool fixFullHP = false;
    
    int skillCode;
    public int SkillCode
    {
        get { return skillCode; }
    }
    float skillSelectionActiveTime;
    [HideInInspector] public bool isQActivated = false;
    private bool respawnInvincible = false;

    // 클릭 이벤트 처리
    Canvas m_canvas;
    GraphicRaycaster m_gr;
    PointerEventData m_ped;

    // 사망시 카메라 그레이스케일 처리
    CameraDeathEffect cameraDeathEffect;

    public bool IsDashing
    {
        get { return isDashing; }
        set { isDashing = value; }
    }

    public float MovementSpeed
    {
        get
        {
            if (stat != null && stat.TryGetStat(new StatKey(StatCategory.BaseStat, Stat.MovementSpeed), out float speed))
                return Mathf.Max(0f, speed);

            return 0f;
        }
    }

    protected override void Awake()
    {
        base.Awake();
        rb = GetComponent<Rigidbody2D>();
        anim = transform.Find("UnitRoot").GetComponent<Animator>();
        InitSkillManager();
        Debug.Log("플레이어 컨트롤러 스킬 매니저 초기화");
        animManager = GetComponentInChildren<IAnimManager>();
        mutex = true;
        skillCode = 1;

        cameraDeathEffect = FindObjectOfType<CameraDeathEffect>();
        statusViewer = GetComponentInChildren<StatusViewer>();
        _tilemapAStarClickMover = GetComponent<TilemapAStarClickMover>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        _debugTools = FindObjectOfType<DebugTools>();
#endif
    }

    private void Start()
    {
        // MainSceneUI 초기화 후 참조할 수 있도록 Start 메소드에서 assign
        m_canvas = GameObject.Find("MainSceneUI").GetComponent<Canvas>();
        m_gr = m_canvas.GetComponent<GraphicRaycaster>();
        if (Managers.soundManager != null)
        {
            audioSource.outputAudioMixerGroup = Managers.soundManager.audioMixer.FindMatchingGroups("SFX")[0];
        }
    }
    /// <summary>
    /// Subscribes to movement-control events and mirrors the lock state.
    /// </summary>
    protected override void OnEnable()
    {
        base.OnEnable();
        MoveControlEvents.MovementControlChanged += HandleMovementControlChanged;
        _movementAllowed = MoveControlEvents.IsMovementAllowed;
        if (!_movementAllowed)
            StopMove();
    }

    /// <summary>
    /// Unsubscribes from movement-control events to avoid stale callbacks.
    /// </summary>
    protected override void OnDisable()
    {
        MoveControlEvents.MovementControlChanged -= HandleMovementControlChanged;
        base.OnDisable();
    }

    /// <summary>
    /// Stops current movement immediately when movement is disallowed.
    /// </summary>
    private void HandleMovementControlChanged(bool isAllowed, MovementControlReason reason)
    {
        _movementAllowed = isAllowed;
        if (!isAllowed)
            StopMove();
    }

    protected void Update()
    {
        if(!Managers.Instance.play)
            return;

        if(Managers.UI.UIManager.getStackSize() == 0)
            HandleInput();
        if (!isDashing)
        {
            Move();
        }
        SyncAStarMoveAnimation();

        if (stunTime > 0)
        {
            stunTime = Mathf.Max(stunTime - Time.deltaTime, 0f);
            if (stunTime <= 0)
            {
                UnlockControl(MovementControlReason.Stun);
                animManager.StunOver();
                if(statusViewer != null)
                    statusViewer.SetStatus(StatusViewer.STATUS.Stun, false);
            }
        }
    }

    protected override void HandleInput()
    {
        if (skillSelectionActiveTime > 0)
            skillSelectionActiveTime -= Time.deltaTime;
        else
            skillCode = 1;



        if (!_movementAllowed)
            return;

        if (!(mutex && isAlive))
            return;

        if (Input.GetKeyDown(KeyCode.Q))
        {
            if (skillManager.slots[2].skill.isActive)
            {
                skillManager.slots[2].skill.ForceStopSkill();
            }
            else if (skillManager.isSkillReady(2))
            {
                skillManager.UseSkill(2);
                skillCode = 1;
                skillSelectionActiveTime = 0f;
            }
            else
                Managers.UI.mainSceneUI.ShowAlert("Skill not ready.", 3f);
        }

        if (Input.GetKeyDown(KeyCode.W))
        {
            if (skillCode == 3)
                skillCode = 1;
            else if (skillManager.isSkillReady(3))
            {
                skillCode = 3;
                skillSelectionActiveTime = 10f;
            }
            else
                Managers.UI.mainSceneUI.ShowAlert("Skill not ready.", 3f);
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (skillCode == 4)
                skillCode = 1;
            else if (skillManager.isSkillReady(4))
            {
                skillCode = 4;
                skillSelectionActiveTime = 10f;
            }
            else
                Managers.UI.mainSceneUI.ShowAlert("Skill not ready.", 3f);
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            if (skillCode == 5)
                skillCode = 1;
            else if (skillManager.isSkillReady(5))
            {
                skillCode = 5;
                skillSelectionActiveTime = 10f;
            }
            else
                Managers.UI.mainSceneUI.ShowAlert("Skill not ready.", 3f);
        }

        if (enableLegacyClickMove && Input.GetMouseButtonDown(1))
        {
            targetPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            isMoving = true;
        }

        if (Input.GetMouseButtonDown(0))
        {
            bool mouseBlockedByUI = IsPointerOverUI();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_debugTools == null)
                _debugTools = FindObjectOfType<DebugTools>();
            mouseBlockedByUI |= _debugTools != null && _debugTools.IsPointerOverInteractiveHud(Input.mousePosition);
#endif
            if (!mouseBlockedByUI)
            {
                if(skillManager.isSkillReady(skillCode))
                {
                    isCharging = true;
                    skillManager.LockSkills();
                    StartCoroutine(ArrowShow());
                }
                else
                    Managers.UI.mainSceneUI.ShowAlert("Skill not ready.", 3f);
            }
        }

        // 기본 공격
        if (IsEnemyInRange() && mutex)
        {
            if (skillManager.isSkillReady(0))
                skillManager.UseSkill(0);
        }

        if (Input.GetMouseButtonUp(0) && mutex && isCharging)
        {
            isMoving = false;
            //animManager.Idle();
            dashDirection = ((Vector2)(Camera.main.ScreenToWorldPoint(Input.mousePosition) - transform.position)).normalized;
            isCharging = false;
            isMousePressed = false;
            skillManager.UnlockSkills();
            if (skillManager.isSkillReady(skillCode))
            {
                skillManager.UseSkill(skillCode);
                skillCode = 1;
                skillSelectionActiveTime = 0f;
            }
        }
    }

    private bool IsPointerOverUI()
    {
        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition,
            pointerId = -1
        };
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);

        bool mouseBlockedByUI = false;
        for (int i = 0; i < results.Count; i++)
        {
            if (results[i].module is GraphicRaycaster)
            {
                mouseBlockedByUI = true;
                break;
            }
        }

        return mouseBlockedByUI;
    }

    public override void Move()
    {
        if (isMoving)
        {
            transform.position = Vector2.MoveTowards(transform.position, targetPosition, MovementSpeed * Time.deltaTime);

            Vector2 direction = targetPosition - (Vector2)transform.position;
            animManager.Move();

            // 목적지 도착 판정 (허용 오차 = 0.1)
            if (((Vector2)transform.position - targetPosition).sqrMagnitude < 0.01f)
                StopMove();

            // 스프라이트 방향 전환
            if (direction.x != 0 && !inBasicAttak)
            {
                FlipSprites(direction.x > 0);
            }
        }
    }

    private void SyncAStarMoveAnimation()
    {
        if (_tilemapAStarClickMover == null)
            return;

        // Legacy 이동이 활성화된 프레임에서는 기존 로직의 애니메이션 결정을 우선한다.
        if (enableLegacyClickMove && isMoving)
        {
            _wasAStarPathMoving = false;
            return;
        }

        bool isPathMoving = _tilemapAStarClickMover.IsPathMoving;
        if (isPathMoving && _movementAllowed && mutex && isAlive && !isDashing)
        {
            animManager.Move();

            Vector2 pathDirection = _tilemapAStarClickMover.CurrentMoveDirection;
            if (pathDirection.x != 0f && !inBasicAttak)
                FlipSprites(pathDirection.x > 0f);

            _wasAStarPathMoving = true;
            return;
        }

        if (_wasAStarPathMoving)
        {
            StopMove();
            _wasAStarPathMoving = false;
        }
    }
    
    public override void TakeDamage(float damage, UnitController attacker = null)
    {
        if (isInvincible || respawnInvincible || fixFullHP)
            return;

        // 공격자 정보 저장
        if (attacker != null)   
            lastAttacker = attacker;

        health -= damage;

        if (health <= 0f)
            Dead();
        else
        {
            OnDamaged();
            // StartCoroutine(Invincible());
            // 피격 효과음 재생
            Managers.soundManager.PlayEffectSound("Hit0", audioSource);
        }
    }

    public void OnDamaged()
    {
        if (inHitEffect)
            return;
        inHitEffect = true;
        Color damageColor = new Color(1, 0, 0, 1);

        playerSprite.color = damageColor;
        if (anim.GetCurrentAnimatorStateInfo(0).IsName("0_idle"))
        {
            spriteList.SetColor(damageColor);
        }

        StartCoroutine(RestoreColor());
    }

    private IEnumerator RestoreColor()
    {
        yield return new WaitForSeconds(0.2f);
        Color resetColor = new Color(1, 1, 1, 1);

        playerSprite.color = resetColor;
        if (anim.GetCurrentAnimatorStateInfo(0).IsName("0_idle"))
        {
            spriteList.SetColor(resetColor);
        }

        yield return new WaitForSeconds(0.2f);
        inHitEffect = false;
    }

    public IEnumerator InvincibleByRespawn(float time)
    {
        respawnInvincible = true;
        isStunable = false;
        GameObject shieldEffect = Instantiate(Resources.Load<GameObject>("Prefabs/ShieldEffect"));
        shieldEffect.GetComponent<ShieldEffectAnimator>().SetTransformProperties(transform, new Vector3(0f, 1.1f, 0f), 9f);
        yield return new WaitForSeconds(time);
        respawnInvincible = false;
        isStunable = true;
        Destroy(shieldEffect);
    }

    protected override void DeadImpl()
    {
        // 시각, 청각 효과
        if(cameraDeathEffect != null)
            cameraDeathEffect.DeathCameraEffect();
        Managers.soundManager.PlayEffectSound("Dead", audioSource);

        // 내부 로직 처리
        StopMove();
        LockControl(MovementControlReason.Death);
        stunTime = 0f;
        UnlockControl(MovementControlReason.Stun);
        if (statusViewer != null)
            statusViewer.SetStatus(StatusViewer.STATUS.Stun, false);
        anim.SetBool("isAlive", false);
        anim.SetTrigger("Dead");
        skillManager.ForceStop();
        GetComponent<Collider2D>().enabled = false;

        // 리스폰 로직
        stat.TryGetStat<float>(new StatKey(StatCategory.SpecialAbility, Stat.RespawnTime), out float respawnTime);
        StartCoroutine(Managers.Instance.RespawnPlayer(respawnTime));
    }


    private IEnumerator ArrowShow()
    {
        isMousePressed = true;
        while (isMousePressed && isCharging)
        {
            UpdateDashArrow();
            yield return null;
        }

        dashArrow.SetActive(false);
    }

    private void UpdateDashArrow()
    {
        dashArrow.SetActive(true);

        Vector2 dashStart = (Vector2)transform.position;
        Vector2 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 direction = (mousePosition - dashStart).normalized;


        if (stat.TryGetStat<float>(new StatKey(StatCategory.DashAttack, Stat.Distance), out float fixedArrowLength))
        {
            dashArrow.transform.position = dashStart;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            dashArrow.transform.rotation = Quaternion.Euler(new Vector3(0, 0, angle));
            dashArrow.transform.localScale = new Vector3(fixedArrowLength, dashArrow.transform.localScale.x * 0.67f, dashArrow.transform.localScale.z);
        }
        else
            Debug.LogError("PlayerController.UpdateDashArrow(): Failed to get dash attack distance value.");
    }


    /// <summary>
    /// 플레이어 주변에 공격 가능한 적이 있는지 검사. 공격 가능한 적이 있으면 target에 가장 먼저 발견된 적을 할당.
    /// </summary>
    private bool IsEnemyInRange()
    {
        stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Range), out float range);
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, range);
        foreach (Collider2D hit in hits)
        {
            if ((hit.gameObject.GetComponent<AIController>() || hit.gameObject.GetComponent<TotemController>()) && hit.CompareTag("enemy"))
            {
                target = hit.gameObject;
                return true;
            }
        }
        return false;
    }

    public void Initialize()
    {
        if (stat != null && stat.TryGetStat(new StatKey(StatCategory.BaseStat, Stat.MaxHealth), out float maxHealthValue))
            health = maxHealthValue;
        else
            Debug.LogError("[PlayerController] Failed to initialize health from stat component.");
        isAlive = true;
        anim.SetTrigger("Respawn");
        
    }

    public IEnumerator RespawnDone(float delay)
    {
        yield return new WaitForSeconds(delay);

        anim.SetBool("isAlive", true);
        anim.SetTrigger("Initialize");
        UnlockControl(MovementControlReason.Death);

    }

    public void StopMove()
    {
        isMoving = false;
        animManager.Idle();
    }

    protected override void SetupStatComponent()
    {
        stat = GetComponent<PlayerStatComponent>();
        if (stat == null)
            stat = gameObject.AddComponent<PlayerStatComponent>();

        if (statConfig == null)
            Debug.LogError("[PlayerController] statConfig is null. PlayerStatComponent initialization failed.");
        else if (!stat.Init(statConfig))
            Debug.LogError("[PlayerController] Failed to initialize PlayerStatComponent.");
    }

    public override float GetCooldownValue(int idx)
    {
        float ret;
        switch (idx)
        {
            case 0:
                stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.AttackSpeed), out ret);
                ret = 1f / ret;
                break;
            case 1:
                stat.TryGetStat(new StatKey(StatCategory.DashAttack, Stat.Cooldown), out ret);
                break;
            case 2:
                stat.TryGetStat(new StatKey(StatCategory.SkillQ, Stat.Cooldown), out ret);
                break;
            case 3:
                stat.TryGetStat(new StatKey(StatCategory.SkillW, Stat.Cooldown), out ret);
                break;
            case 4:
                stat.TryGetStat(new StatKey(StatCategory.SkillE, Stat.Cooldown), out ret);
                break;
            case 5:
                stat.TryGetStat(new StatKey(StatCategory.SkillR, Stat.Cooldown), out ret);
                break;
            default:
                ret = -1f;
                break;
        }
        return ret;
    }
}
