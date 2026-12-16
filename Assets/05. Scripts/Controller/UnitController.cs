using StatSystem;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class UnitController : MonoBehaviour
{
    public enum UnitType { None, Player, Minion, Mercenery, Enemy, Boss, MiniBoss, Turret, Nexus, Totem }
    public UnitType type;

    public IStatComponent stat;
    public IAnimManager animManager;

    public float health = 100f;

    [Header("<<<References>>>")]
    [HideInInspector] public BuffController buffController;
    public Rigidbody2D rb;
    public DragStateController dragStateController;
    public SPUM_SpriteList spriteList;
    public Animator anim;
    public SkillManager skillManager;
    protected List<GameObject> inactiveChildrenWhileDead = new List<GameObject>();
    protected StatusViewer statusViewer;

    [HideInInspector] public float damage; // 향후 StatComponent에 통합할 것

    [Header("<<<States>>>")]
    public bool isAlive = true;
    [SerializeField] protected bool isStunable = true;
    protected bool isDashing = false; // ���� ����
    public bool isMoving = false;  // �̵� ����
    protected bool isAttacking = false; // ���� ����
    protected bool isCharging = false; // ��¡ ����
    protected bool isInvincible = false; // ���� ����
    protected bool isMousePressed = false;
    public bool mutex = true;
    public bool flipControlledBySkill = false;
    public float stunTime = 0f;
    public bool inBasicAttak = false;

    protected LayerMask defaultLayer;
    protected Vector2 movementInput;
    [HideInInspector] public Vector2 dashDirection;
    [HideInInspector] public GameObject target; //기본공격 타겟
    [HideInInspector] public UnitController lastAttacker; // 마지막으로 이 유닛을 공격한 유닛

    private Coroutine knockBackRoutine;
    private DragStateController.Handle knockBackDragHandle;
    private bool knockBackLockHeld;

    // Events
    public event Action OnDied;
    public event Action OnHit;
    public event Action OnRevived;

    public float MaxHealth
    {
        get
        {
            if (stat == null)
            {
                Debug.LogError("Stat is not initialized");
                return 0f;
            }
                
            stat.TryGetStat(new StatKey(StatCategory.BaseStat, Stat.MaxHealth), out float maxHealth);
            return maxHealth;
        }
    }

    public int TargetingPriority
    {
        get
        {
            if (stat == null)
            {
                Debug.LogError("Stat is not initialized");
                return 0;
            }

            stat.TryGetStat(new StatKey(StatCategory.BaseStat, Stat.TargetingPriority), out int targetingPriority);
            return targetingPriority;
        }
    }

    // ================================================================
    // Unity Event Functions
    // ================================================================

    protected virtual void Awake()
    {
        defaultLayer = gameObject.layer;
        if (dragStateController == null && (this is PlayerController || this is AIController) &&
            TryGetComponent<Rigidbody2D>(out _))
        {
            dragStateController = GetComponent<DragStateController>();
            if (dragStateController == null)
                dragStateController = gameObject.AddComponent<DragStateController>();
        }

        InitStat();
        InitBuffController();
    }

    protected virtual void OnEnable()
    {
        if (stat != null)
            stat.OnMaxHealthChanged += HandleMaxHealthChanged;

        UnitDirectory.Instance?.Register(this);
    }

    protected virtual void OnDisable()
    {
        CancelKnockBack();
        dragStateController?.Reset();

        if (stat != null)
            stat.OnMaxHealthChanged -= HandleMaxHealthChanged;

        UnitDirectory.Instance?.Unregister(this);
    }

    // ================================================================
    // Abstract Methods
    // ================================================================

    public abstract void Move();

    public abstract float GetCooldownValue(int idx); // 스탯 컴포넌트의 StatKey와 SkillManager의 슬롯 인덱스를 매핑하여 쿨타임 계산에 활용

    protected abstract void SetupStatComponent();

    protected abstract void HandleInput();

    protected abstract void DeadImpl();

    // ================================================================
    // Public Methods
    // ================================================================

    public void Dead()
    {
        if (!isAlive)
            return;

        isAlive = false;
        CancelKnockBack();
        dragStateController?.Reset();
        OnDied?.Invoke();
        DeadImpl();
    }

    /// <summary>생존 중인 유닛을 회복하고 실제 회복량을 반환합니다.</summary>
    public float Heal(float amount)
    {
        if (!isAlive || stat == null || health <= 0f ||
            float.IsNaN(health) || float.IsInfinity(health) || amount <= 0f ||
            float.IsNaN(amount) || float.IsInfinity(amount))
            return 0f;

        float maxHealth = MaxHealth;
        if (maxHealth <= 0f || float.IsNaN(maxHealth) ||
            float.IsInfinity(maxHealth) || health >= maxHealth)
            return 0f;

        float previousHealth = health;
        health = Mathf.Min(maxHealth, health + amount);
        return health - previousHealth;
    }

    public void FlipSprites(bool flip)
    {
        if (!flipControlledBySkill)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (flip ? -1 : 1);
            transform.localScale = scale;
        }
    }

    public void FlipSpritesBySkill(bool flip)
    {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (flip ? -1 : 1);
            transform.localScale = scale;
    }

    public void LockControl(MovementControlReason reason = MovementControlReason.SkillLock)
    {
        mutex = false;
        if (this is PlayerController)
            MoveControlEvents.Acquire(this, reason);
    }


    public void UnlockControl(MovementControlReason reason = MovementControlReason.SkillLock)
    {
        if (this is PlayerController)
        {
            MoveControlEvents.Release(this, reason);
            mutex = MoveControlEvents.IsMovementAllowed;
        }
        else
            mutex = true;
    }


    public void Stun(float time)
    {
        if (isAlive && isStunable && (time > 0f))
        {
            skillManager.ForceStop();
            stunTime = Mathf.Max(stunTime, time);
            if (statusViewer != null)
                statusViewer.SetStatus(StatusViewer.STATUS.Stun, true);
            LockControl(MovementControlReason.Stun);
            if(animManager != null)
                animManager.Stun();
        }
    }

    // StunFlag: 스턴을 함께 적용하는지 여부
    // lockFlag: mutex에 lock을 거는지 여부. 대부분은 넉백이 이동에 의해 상쇄되는 것을 막기 위해 true로 설정하나 피격 효과를 위한 미세 넉백은 괜한 lock을 끄는 것을 권장
    public IEnumerator KnockBack(Vector2 dir, float dist, float time, bool stunFlag = true, bool lockFlag = true)
    {
        if (isAlive && isStunable && (time > 0f))
        {
            Rigidbody2D targetRb = GetComponent<Rigidbody2D>();
            if (targetRb == null)
                yield break;

            CancelKnockBack();

            if (!stunFlag && lockFlag)
            {
                LockControl(MovementControlReason.KnockBack);
                knockBackLockHeld = true;
            }

            knockBackRoutine = StartCoroutine(KnockBackRoutine(dir, dist, time, stunFlag, targetRb));
            yield return knockBackRoutine;
        }
    }

    public virtual void TakeDamage(float damage, UnitController attacker = null)
    {
        if (!isInvincible)
        {
            if (attacker != null)
                lastAttacker = attacker;
        }
    }

    public virtual void DisablePartsOnDying()
    {
        foreach (GameObject child in inactiveChildrenWhileDead)
            child.SetActive(false);
    }

    public virtual void EnableParts()
    {
        foreach (GameObject child in inactiveChildrenWhileDead)
            child.SetActive(true);
    }

    public void SetInvincibility(bool value)
    {
        isInvincible = value;
    }

    public virtual void ResetUnit()
    {
        CancelKnockBack();
        dragStateController?.Reset();
    }

    protected void CancelKnockBack()
    {
        if (knockBackRoutine == null)
            return;

        StopCoroutine(knockBackRoutine);
        knockBackRoutine = null;
        RestoreKnockBackState(GetComponent<Rigidbody2D>());
    }

    // ================================================================
    // Protected Methods
    // ================================================================

    /// <summary>부활 상태와 시각적 복구를 마친 뒤 호출합니다.</summary>
    protected void NotifyRevived()
    {
        OnRevived?.Invoke();
    }

    protected void InitStat()
    {
        SetupStatComponent();

        if (stat != null && stat.TryGetStat(new StatKey(StatCategory.BaseStat, Stat.MaxHealth), out float maxHealthValue))
        {
            health = maxHealthValue;
        }
    }

    protected void InitBuffController()
    {
        buffController = GetComponent<BuffController>();
        if (buffController == null)
            buffController = gameObject.AddComponent<BuffController>();
    }

    // NOTE: 스탯 컴포넌트 초기화 후에 호출할 것
    protected void InitSkillManager()
    {
        if (skillManager == null)
            skillManager = GetComponentInChildren<SkillManager>();

        if (skillManager == null)
        {
            Debug.LogError("UnitController에 SkillManager가 없습니다.");
            return;
        }

        skillManager.Init(this);
    }

    protected virtual void HandleMaxHealthChanged(float oldMaxHealth, float newMaxHealth)
    {
        if (newMaxHealth > oldMaxHealth)
            health += newMaxHealth - oldMaxHealth;

        health = Mathf.Clamp(health, 0f, newMaxHealth);
    }

    // ================================================================
    // Private Methods
    // ================================================================

    private IEnumerator KnockBackRoutine(Vector2 dir, float dist, float time, bool stun, Rigidbody2D targetRb)
    {
        Vector3 direction = (Vector3)dir.normalized;
        float speed = dist / time;

        if (stun)
            Stun(time + 0.5f);
        gameObject.layer = LayerMask.NameToLayer("Ghost");
        knockBackDragHandle = dragStateController?.Acquire(DragStateController.State.Knockback);
        targetRb.velocity = direction * speed;
        yield return new WaitForSeconds(time);
        RestoreKnockBackState(targetRb);
        knockBackRoutine = null;
    }

    private void RestoreKnockBackState(Rigidbody2D targetRb)
    {
        dragStateController?.Release(knockBackDragHandle);
        knockBackDragHandle = null;
        gameObject.layer = defaultLayer;
        if (targetRb != null)
            targetRb.velocity = Vector2.zero;
        

        if (knockBackLockHeld)
        {
            UnlockControl(MovementControlReason.KnockBack);
            knockBackLockHeld = false;
        }

    }
}

