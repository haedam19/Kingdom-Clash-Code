using JetBrains.Annotations;
using StatSystem;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public class TurretController : UnitController
{
    [SerializeField] private TurretStatConfig statConfig;

    public TurretStatConfig StatConfig => statConfig;
    
    // 포탑 공격기능 관련
    // 포탑은 기본 공격만 하므로 복잡한 SkillManager를 쓰지 않고 컨트롤러에서 공격까지 직접 담당하는 걸로 구현

    private TurretSensor sensor;
    private CircleCollider2D sensorCollider;

    private float baseCooldown; // 공격 쿨타임
    private float remainCooldown;

    // 공격 기능 (인스펙터에서 할당 필요)
    public bool weaponActive = true;
    [SerializeField] private TowerLaser towerLaser;
    [SerializeField] private Transform bulletPos; // 발사 지점
    [SerializeField] private GameObject standbyBullet; // 발사 지점
    [SerializeField] private GameObject bullet; //발사체 프리팹

    [Header("Life Cycle References")]
    [SerializeField] private PolygonCollider2D hitCollider;
    [SerializeField] private GameObject healthBar;
    [SerializeField] private TurretLifeVisual lifeVisual;

    public Image hpFill; // 인스펙터에서 할당 필요
    float hpFillvalue; // UpdataHealthBar 메소드에서 체력바 색상 판단을 위해 값 저장

    public GameObject warningIcon, towerIcon;
    
    [HideInInspector] public Animator warningAnim;
    [HideInInspector] public float warningtime = 10f; // 경고는 10초 당 1번만 발생
    [HideInInspector] public float curWarningTime = 10f;

    [Header("Sound Clips")]
    [SerializeField] private AudioClip fireSound;
    [SerializeField] private AudioClip hitAlertSound;
    

    public UnitController _target;
    public Obelisk obelisk;
    private Vector3 sensorLossyScaleCache;

    private bool isPlayingClip = false; // 코루틴이 실행 중인지 확인하는 변수
    private Coroutine warningCoroutine;
    private bool lifeCycleComponentsInitialized;

    private float AttackRangeWorld
    {
        get
        {
            stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Range), out float v);
            return v;
        }
    }

    protected override void Awake()
    {
        base.Awake();
        warningAnim = warningIcon.GetComponent<Animator>();
        warningIcon.SetActive(false);

        isStunable = false;
        baseCooldown = GetCooldownValue(0);
        remainCooldown = 0f;
        InitializeAttackRange();
        InitializeLifeCycleComponents();
    }

    /// <summary>
    /// 포탑용 StatComponent를 준비하고 TurrestStatConfig로 초기화합니다.
    /// 기존 TurretData 필드는 마이그레이션 전환을 위해 임시로 남겨둡니다.
    /// </summary>
    protected override void SetupStatComponent()
    {
        stat = GetComponent<TurretStatComponent>();
        if (stat == null)
            stat = gameObject.AddComponent<TurretStatComponent>();

        if (statConfig == null)
            Debug.LogError($"[TurretController]{gameObject.name}: statConfig is null. TurretStatComponent initialization failed.");
        else if (!stat.Init(statConfig))
            Debug.LogError($"[TurretController]{gameObject.name}: Failed to initialize TurretStatComponent.");
    }

    private void Start()
    {
        if (isAlive)
            obelisk?.EnableObelisk();
    }

    protected void Update()
    {
        if (!isAlive)
        {
            health = 0f;
            return;
        }

        if (health <= 0f)
        {
            health = 0f;
            Dead();
            return;
        }

        MaintainAttackRangeConsistency();
        ApplyHealthRegen();
        if (health > MaxHealth)
            health = MaxHealth;

        if (health <= 0f)
        {
            health = 0f;
            Dead();
            return;
        }

        UpdateHealthBar();

        curWarningTime += Time.deltaTime;

        remainCooldown = Mathf.Max(0f, remainCooldown - Time.deltaTime);

        if (weaponActive)
        {
            standbyBullet.SetActive(health > 0 && remainCooldown < baseCooldown - 0.75f);

            // 공격 시작 및 중지
            if (_target && _target.isAlive)
            {
                towerLaser.StartLaser();
                towerLaser.Play(bulletPos.transform.position, _target.transform.position);

                if (remainCooldown <= 0f)
                {
                    remainCooldown = baseCooldown;
                    AudioManager.Instance.Play(AudioChannel.SFX, fireSound, 0.25f, startTime: 0.07f, followTarget: transform);
                    var aBullet = Instantiate(bullet, bulletPos.transform.position, Quaternion.identity);
                    aBullet.GetComponent<TurretBullet>().target = _target;
                    stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Damage), out float damage);
                    aBullet.GetComponent<TurretBullet>().damage = damage;
                }
            }
            else
                towerLaser.StopLaser();
        }
        else
        {
            standbyBullet.SetActive(false);
            towerLaser.StopLaser();
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (stat != null)
        {
            stat.OnCooldownChanged += HandleAttackSpeedChanged;
            stat.OnAttackRangeChanged += HandleAttackRangeChanged;
            HandleAttackSpeedChanged(0, 0f); // 인자는 더미값
            HandleAttackRangeChanged(0, AttackRangeWorld);
        }
        
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (stat != null)
        {
            stat.OnCooldownChanged -= HandleAttackSpeedChanged;
            stat.OnAttackRangeChanged -= HandleAttackRangeChanged;
        }
    }
    
    private void IsAttacked()
    {
        if (!isAlive || isPlayingClip)
            return;

        curWarningTime = 0f; // 경고가 발생했으므로 시간 초기화

        towerIcon.SetActive(false);
        warningIcon.SetActive(true);
        warningAnim.SetTrigger("IsWarning");
        isPlayingClip = true;
        warningCoroutine = StartCoroutine(PlayClip());
    }

    private IEnumerator PlayClip()
    {
        int count = 0;
        while (count < 2)
        {
            if (gameObject.activeSelf)
            {
                AudioManager.Instance.Play(AudioChannel.System, hitAlertSound, 0.2f);
            }
            yield return new WaitForSeconds(hitAlertSound.length);
            count++;
        }

        towerIcon.SetActive(true);
        warningIcon.SetActive(false);
        isPlayingClip = false;
        warningCoroutine = null;
    }

    public void UpdateHealthBar()
    {
        hpFillvalue = Mathf.Lerp(Mathf.Clamp01(health / MaxHealth), hpFill.fillAmount, 0.7f);
        hpFill.fillAmount = hpFillvalue;

        
        if (hpFillvalue > 0.75f)
            hpFill.color = new Color32(0, 255, 0, 255);
        else if (hpFillvalue > 0.5f)
            hpFill.color = new Color32(255, 242, 0, 255);
        else if (hpFillvalue > 0.25f)
            hpFill.color = new Color32(255, 136, 0, 255);
        else if (hpFillvalue >0f)
            hpFill.color = new Color32(255, 0, 0, 255);
    }

    protected override void DeadImpl()
    {
        health = 0f;
        _target = null;
        target = null;

        if (hitCollider != null)
            hitCollider.enabled = false;
        if (sensor != null)
            sensor.gameObject.SetActive(false);
        if (healthBar != null)
            healthBar.SetActive(false);

        StopCombatPresentation();
        obelisk?.DisableObelisk();
        lifeVisual?.PlayDead();
    }

    public override void TakeDamage(float damage, UnitController attacker = null)
    {
        if (isInvincible || !isAlive)
            return;

        health = Mathf.Max(health - damage, 0f);
        if (attacker != null)
            lastAttacker = attacker;
        if (curWarningTime >= warningtime)
            IsAttacked();

        if (attacker != null)
        {
            stat.TryGetStat(new StatKey(StatCategory.SpecialAbility, Stat.DamageReflectionChance), out float chance);
            
            if (UnityEngine.Random.Range(0f, 100f) <= chance)
            {
                stat.TryGetStat(new StatKey(StatCategory.SpecialAbility, Stat.DamageReflectionRate), out float rate);
                attacker.TakeDamage(damage * rate / 100f);
            }
        }

        if (health <= 0f)
            Dead();
    }

    /// <summary>
    /// 사망한 포탑을 최신 최대 체력의 지정 비율로 부활시킵니다.
    /// healthRatio는 0 초과 1 이하의 비율입니다.
    /// </summary>
    public bool TryRevive(float healthRatio)
    {
        if (isAlive || healthRatio <= 0f || healthRatio > 1f ||
            float.IsNaN(healthRatio) || float.IsInfinity(healthRatio))
            return false;

        float maxHealth = MaxHealth;
        if (maxHealth <= 0f || float.IsNaN(maxHealth) || float.IsInfinity(maxHealth))
            return false;

        InitializeLifeCycleComponents();

        health = maxHealth * healthRatio;
        isAlive = true;
        lastAttacker = null;
        _target = null;
        target = null;
        remainCooldown = 0f;
        curWarningTime = warningtime;

        StopWarningPresentation();

        if (hitCollider != null)
            hitCollider.enabled = true;
        if (sensor != null)
            sensor.gameObject.SetActive(true);
        if (healthBar != null)
            healthBar.SetActive(true);
        if (standbyBullet != null)
            standbyBullet.SetActive(weaponActive);

        towerLaser?.StopLaser();
        UpdateHealthBarImmediate();
        obelisk?.EnableObelisk();
        lifeVisual?.PlayRevive();
        NotifyRevived();

        return true;
    }

    public override float GetCooldownValue(int idx)
    {
        float ret;
        switch (idx)
        {
            case 0:
                stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.AttackSpeed), out ret);
                if (ret <= 0.0001f)
                    return float.PositiveInfinity;
                ret = 1f / ret;
                break;
            default:
                ret = -1f;
                break;
        }
        return ret;
    }

    override public void Move() { }

    override protected void HandleInput() { }

    private void ApplyHealthRegen()
    {
        if (!isAlive)
            return;

        stat.TryGetStat(new StatKey(StatCategory.BaseStat, Stat.HealthRegen), out float regenPercent);

        if (regenPercent <= 0f || health <= 0f || health >= MaxHealth)
            return;

        float regenAmount = MaxHealth * (regenPercent * 0.01f) * Time.deltaTime;
        if (regenAmount <= 0f)
            return;

        health = Mathf.Min(MaxHealth, health + regenAmount);
    }

    protected override void HandleMaxHealthChanged(float oldMaxHealth, float newMaxHealth)
    {
        if (!isAlive)
        {
            health = 0f;
            return;
        }

        base.HandleMaxHealthChanged(oldMaxHealth, newMaxHealth);
    }

    private void InitializeLifeCycleComponents()
    {
        if (lifeCycleComponentsInitialized)
        {
            lifeVisual?.Initialize();
            return;
        }

        if (hitCollider == null)
            hitCollider = GetComponent<PolygonCollider2D>();
        if (healthBar == null && hpFill != null && hpFill.transform.parent != null)
            healthBar = hpFill.transform.parent.gameObject;
        if (lifeVisual == null)
            lifeVisual = GetComponent<TurretLifeVisual>();

        EnsureSensorBinding();
        lifeVisual?.Initialize();
        lifeCycleComponentsInitialized = true;
    }

    private void StopCombatPresentation()
    {
        towerLaser?.StopLaser();
        if (standbyBullet != null)
            standbyBullet.SetActive(false);

        StopWarningPresentation();
    }

    private void StopWarningPresentation()
    {
        isPlayingClip = false;

        if (warningIcon != null)
            warningIcon.SetActive(false);

        // 경고 중 사망해 코루틴이 중단되어도 일반 아이콘은 다시 표시합니다.
        if (towerIcon != null)
            towerIcon.SetActive(true);
    }

    private void UpdateHealthBarImmediate()
    {
        if (hpFill == null)
            return;

        float maxHealth = MaxHealth;
        hpFillvalue = maxHealth > 0f ? Mathf.Clamp01(health / maxHealth) : 0f;
        hpFill.fillAmount = hpFillvalue;

        if (hpFillvalue > 0.75f)
            hpFill.color = new Color32(0, 255, 0, 255);
        else if (hpFillvalue > 0.5f)
            hpFill.color = new Color32(255, 242, 0, 255);
        else if (hpFillvalue > 0.25f)
            hpFill.color = new Color32(255, 136, 0, 255);
        else if (hpFillvalue > 0f)
            hpFill.color = new Color32(255, 0, 0, 255);
    }

    /// <summary> Turrest Sensor 스크립트와 센서용 CircleCollider2D를 바인딩 </summary>
    private bool EnsureSensorBinding()
    {
        if (sensor == null)
            sensor = GetComponentInChildren<TurretSensor>(true);

        if (sensorCollider == null && sensor != null)
            sensorCollider = sensor.GetComponent<CircleCollider2D>();

        return sensor != null && sensorCollider != null;
    }

    private void InitializeAttackRange()
    {
        if (!EnsureSensorBinding())
            return;

        sensorLossyScaleCache = sensorCollider.transform.lossyScale;
        HandleAttackRangeChanged(0, AttackRangeWorld);
    }

    /// <summary>
    /// 포탑의 공격 센서 역할을 하는 circle collider 2D 컴포넌트의 월드 스케일을 구합니다.
    /// 이 스케일 값은 포탑 사거리 조정에 사용됩니다.
    /// </summary>
    private float GetSensorRadiusScale()
    {
        if (sensorCollider == null)
            return 0f;

        Vector3 lossy = sensorCollider.transform.lossyScale;
        float sx = Mathf.Abs(lossy.x);
        float sy = Mathf.Abs(lossy.y);

        return Mathf.Max(sx, sy);
    }

    // 이벤트 구독을 위해 매개변수 시그니처 맞춤.
    private void HandleAttackSpeedChanged(int slot, float value)
    {
        baseCooldown = GetCooldownValue(0);
    }

    /// <summary>
    /// 이벤트 구독을 통해 스탯 상의 사거리와 포탑 감지 트리거 월드 반지름을 동기화합니다.
    /// </summary>
    private void HandleAttackRangeChanged(int slot, float value)
    {
        if (slot != 0)
            return;

        if (!EnsureSensorBinding())
            return;

        float scale = GetSensorRadiusScale();
        if (scale <= 0.0001f)
            return;

        float desiredLocalRadius = value / scale;
        sensorCollider.radius = desiredLocalRadius;
    }

    /// <summary>
    /// 게임 오브젝트 스케일 변경시 사거리 보정이 필요하므로
    /// 수동으로 HandleAttackRangeChanged를 호출합니다.
    /// </summary>
    private void MaintainAttackRangeConsistency()
    {
        if (!EnsureSensorBinding())
            return;

        Vector3 currentScale = sensorCollider.transform.lossyScale;
        if ((sensorLossyScaleCache - currentScale).sqrMagnitude > 0.000001f)
        {
            sensorLossyScaleCache = currentScale;
            HandleAttackRangeChanged(0, AttackRangeWorld);
        }
    }

}
