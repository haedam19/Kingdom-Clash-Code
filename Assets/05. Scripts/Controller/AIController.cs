using StatSystem;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class AIController : UnitController
{
    [Header("<<<AI>>>")]
    [SerializeField] private AIStatConfig statConfig;

    protected FSM fsm;
    public Slider hpBar;
    public RectTransform hpFrameRect;

    [SerializeField] float deadAnimTime = 2f;

    [Header("보스 퇴각")]
    [SerializeField] private AnimationClip retreatAnimation;
    public bool IsRetreating { get; private set; }
    public event Action OnRetreatStarted;

    [Header("Sound")]
    [SerializeField] private AIAudio aiAudio;

    [Header("Hit Feedback")]
    [SerializeField] Color hitFlashColor = new Color(1f, 0.45f, 0.45f, 1f);
    [SerializeField] float hitFlashDuration = 0.1f;
    [SerializeField] float knockBackDistance = 1.2f;
    [SerializeField] float knockBackDuration = 0.20f;

    // Component Cache
    private RelicDropper relicDropper;
    private Coroutine hitFeedbackRoutine;
    private CircleCollider2D basicAttackCollider;

    protected override void Awake()
    {
        base.Awake();
        defaultLayer = gameObject.layer;
        foreach (Transform child in transform)
        {
            if (child.gameObject.name != "UnitRoot" && child.gameObject.name != "HorseRoot")
                inactiveChildrenWhileDead.Add(child.gameObject);
        }

        statusViewer = GetComponentInChildren<StatusViewer>();
        skillManager = GetComponentInChildren<SkillManager>();
        animManager = GetComponentInChildren<IAnimManager>();
        rb = GetComponent<Rigidbody2D>();
        fsm = GetComponent<FSM>();
        relicDropper = GetComponent<RelicDropper>();
        InitSkillManager();
        if (hpBar)
        {
            hpFrameRect = hpBar.transform.parent.GetComponent<RectTransform>();
            if (type != UnitType.Boss)
                hpFrameRect.position = transform.position;
        }
        spriteList = GetComponentInChildren<SPUM_SpriteList>();
        CacheOriginalSpriteColors();
    }

    /// <summary>이 AI 인스턴스의 실제 색상을 SPUM의 복원용 목록에 저장합니다.</summary>
    private void CacheOriginalSpriteColors()
    {
        if (spriteList == null)
            return;

        CacheSpriteColors(spriteList._itemList, spriteList._itemList_Color);
        CacheSpriteColors(spriteList._eyeList, spriteList._eyeList_Color);
        CacheSpriteColors(spriteList._hairList, spriteList._hairList_Color);
        CacheSpriteColors(spriteList._bodyList, spriteList._bodyList_Color);
        CacheSpriteColors(spriteList._clothList, spriteList._clothList_Color);
        CacheSpriteColors(spriteList._armorList, spriteList._armorList_Color);
        CacheSpriteColors(spriteList._pantList, spriteList._pantList_Color);
        CacheSpriteColors(spriteList._weaponList, spriteList._weaponList_Color);
        CacheSpriteColors(spriteList._backList, spriteList._backList_Color);
    }

    private static void CacheSpriteColors(List<SpriteRenderer> sprites, List<Color> colors)
    {
        // 프리팹에 저장된 과거 색상 대신 Awake 시점의 커스텀 색상을 앞에서부터 채웁니다.
        colors.Clear();
        foreach (SpriteRenderer sprite in sprites)
            colors.Add(sprite != null ? sprite.color : Color.white);
    }

    protected override void SetupStatComponent()
    {
        if (statConfig == null)
        {
            Debug.LogError($"[AIController]{gameObject.name}: statConfig is null. AIStatComponent initialization failed.");
            return;
        }

        if (statConfig is BossStatConfig)
        {
            stat = GetComponent<BossStatComponent>();
            if (stat == null)
                stat = gameObject.AddComponent<BossStatComponent>();
        }
        else
        {
            stat = GetComponent<AIStatComponent>();
            if (stat == null)
                stat = gameObject.AddComponent<AIStatComponent>();
        }

        if (!stat.Init(statConfig))
            Debug.LogError($"[AIController]{gameObject.name}: Failed to initialize {stat.GetType().Name}.");
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        if (stat != null)
        {
            stat.OnAttackRangeChanged += HandleRangeChanged;
            if (stat != null)
            {
                stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Range), out float range);
                HandleRangeChanged(0, range);
            }
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        if (stat != null)
            stat.OnAttackRangeChanged -= HandleRangeChanged;
    }

    // Update is called once per frame
    protected void Update()
    {
        if (hpBar)
        {
            hpBar.value = Mathf.Lerp(health / MaxHealth, hpBar.value, 0.7f);
            if (type != UnitType.Boss)
                hpFrameRect.position = transform.position;
        }
            
        if (!isAlive)
            return;

        // Update 메소드 내 이하 코드는 살아있을 때에만 동작
        if (stunTime > 0)
        {
            stunTime = Mathf.Max(stunTime - Time.deltaTime, 0f);
            if (stunTime <= 0.01f)
            {
                UnlockControl(MovementControlReason.Stun);
                animManager.StunOver();
            } 
        }
        
    }
    
    public override void TakeDamage(float damage, UnitController attacker = null)
    {
        if (IsRetreating)
            return;

        if (!isInvincible)
        {
            Vector2 hitDirection = Vector2.zero;

            // 공격자 정보 저장
            if (attacker != null)
            {
                lastAttacker = attacker;
                hitDirection = (Vector2)(transform.position - attacker.transform.position);

                if (attacker is PlayerController)
                {
                    PlayHitFeedback(hitDirection);
                    relicDropper?.OnPlayerAttack();
                }
            }

            float previousHealth = health;
            health -= damage;
            if (health < 0f)
                health = 0f;

            if (isAlive && health < previousHealth && aiAudio != null)
                aiAudio.PlayHit();
  
        }
    }

    public override void Move()
    {
        if (mutex && movementInput.sqrMagnitude > 0)
        {
            animManager.Move();
            float currentMovementSpeed = 0f;
            if (stat != null)
                stat.TryGetStat(new StatKey(StatCategory.BaseStat, Stat.MovementSpeed), out currentMovementSpeed);

            Vector3 offset = (Vector3)movementInput * currentMovementSpeed * Time.fixedDeltaTime;
            // rb.MovePosition(transform.position + offset);
            transform.position += offset;
        }
        else if (mutex)
            animManager.Idle();
    }

    protected override void HandleInput()
    {
        throw new System.NotImplementedException();
    }

    public bool FSMInput(int skillCode)
    {
        if (mutex && skillManager.isSkillReady(skillCode))
        {
            skillManager.UseSkill(skillCode);
            return true;
        }
        return false;
    }

    public void FSMMoveInput(Vector2 moveDirection)
    {
        movementInput = moveDirection;
        if (moveDirection == Vector2.zero)
        {
            isMoving = false;
            animManager.Idle();
            return;
        }
        isMoving = true;
        if (moveDirection.x != 0f && mutex)
            FlipSprites(type == UnitType.Enemy || type == UnitType.Boss ? moveDirection.x >= 0 : moveDirection.x > 0f);
    }

    /// <summary>보스를 전투에서 제외하고 퇴각 연출이 끝나면 삭제합니다.</summary>
    public void Retreat()
    {
        if (type != UnitType.Boss || !isAlive || IsRetreating)
            return;

        Animator retreatAnimator = anim != null ? anim : GetComponentInChildren<Animator>();
        if (retreatAnimation == null || retreatAnimator == null ||
            !retreatAnimator.HasState(0, Animator.StringToHash("Base Layer.5_Retreat")))
        {
            Debug.LogError($"[AIController] {name}: 퇴각 클립 또는 Animator의 5_Retreat 상태가 없습니다.", this);
            return;
        }

        // 사망 이벤트를 발생시키지 않고 타기팅 및 전투 대상에서 제외합니다.
        IsRetreating = true;
        isAlive = false;
        isInvincible = true;
        skillManager?.ForceStop();
        StopHitFeedback();
        CancelKnockBack();
        dragStateController?.Reset();
        StopAllCoroutines();
        CancelInvoke();
        mutex = false;
        movementInput = Vector2.zero;
        isMoving = false;
        isDashing = false;
        isAttacking = false;
        isCharging = false;
        inBasicAttak = false;
        stunTime = 0f;
        target = null;

        if (fsm != null)
        {
            fsm.target = null;
            fsm.enableTransition = false;
            fsm.enabled = false;
        }
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = false;
        }

        foreach (Collider2D unitCollider in GetComponentsInChildren<Collider2D>(true))
            unitCollider.enabled = false;
        statusViewer?.ClearAll();
        DisablePartsOnDying();
        UnitDirectory.Instance?.Unregister(this);

        // 이전 공격/등장 요청이 퇴각 애니메이션을 방해하지 않게 제거합니다.
        foreach (AnimatorControllerParameter parameter in retreatAnimator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger)
                retreatAnimator.ResetTrigger(parameter.nameHash);
        }
        retreatAnimator.SetBool("Stun", false);
        retreatAnimator.SetBool("isMoving", false);
        retreatAnimator.speed = 1f;
        retreatAnimator.SetTrigger("Retreat");
        Invoke(nameof(CompleteRetreat), retreatAnimation.length);
        OnRetreatStarted?.Invoke();
    }

    private void CompleteRetreat()
    {
        if (!IsRetreating)
            return;

        if (hpFrameRect != null)
            Destroy(hpFrameRect.gameObject);
        // KillCountTicket.OnDestroy에서 진행 카운트를 집계합니다.
        Destroy(gameObject);
    }

    protected override void DeadImpl()
    {
        if (aiAudio != null)
            aiAudio.PlayDeath();

        if(statusViewer != null)
            statusViewer.ClearAll();
        stunTime = 0f;
        animManager.StunOver();
        animManager.Dead();
        StopHitFeedback();

        GetComponent<Collider2D>().enabled = false;
        skillManager.ForceStop();
        relicDropper?.Drop();
        DisablePartsOnDying();

        Invoke("ReturnToObjectPool", deadAnimTime);
    }

    void ReturnToObjectPool()
    {
        EnableParts();
        ResetUnit();
        //ObjectPool.instance.ReturnToQueue(this.gameObject);
        Destroy(hpFrameRect.gameObject);
        Destroy(this.gameObject);
    }

    public override void ResetUnit()
    {
        base.ResetUnit();
        health = MaxHealth;
        mutex = true;
        stunTime = 0f;
        isAlive = true;
        GetComponent<Collider2D>().enabled = true;
        skillManager.ReadyAllSkills();
        fsm.ResetFSM();
        StopHitFeedback();
        spriteList?.Color();
    }

    /// <summary> Get the mercenary default data. </summary>
    /// <remarks>
    /// 프리팹 에셋 상태에서 호출되므로 런타임 stat 컴포넌트(Awake에서 초기화됨) 대신
    /// 직렬화된 statConfig의 base 값을 읽습니다. 할인 등 런타임 보정은 사용처에서 적용할 것.
    /// </remarks>
    /// <returns>
    /// <c>true</c> if the mercenary data was successfully retrieved;
    /// otherwise, <c>false</c>.
    /// </returns>
    public bool TryExportMercenaryDefaultData(out MercenaryManager.MercenaryData data)
    {
        MercenaryManager.MercenaryData newData = MercenaryManager.MercenaryData.Empty;

        if (type != UnitType.Mercenery)
        {
            data = newData;
            return false;
        }

        if (UnitAliasCatalog.Instance.TryGetUnitId(gameObject.name, out UnitId id))
        {
            if (statConfig == null)
            {
                data = newData;
                return false;
            }

            newData.mercenaryId = id;
            newData.damage = statConfig.BaseBasicAttackDamage;
            newData.maxHealth = statConfig.BaseMaxHealth;
            newData.price = statConfig.BaseCost;

            data = newData;
            return true;
        }
        else
        {
            data = newData;
            return false;
        }
    }

    public void EnterWaitState(bool alignMove)
    {
        fsm.eventWaitingFlag = true;
        fsm.shouldAlign = alignMove;
    }

    public void ExitWaitState()
    {
        fsm.eventWaitingFlag = false;
    }

    private void PlayHitFeedback(Vector2 hitDirection)
    {
        if (!isAlive)
            return;

        if (hitFeedbackRoutine != null)
            StopCoroutine(hitFeedbackRoutine);

        hitFeedbackRoutine = StartCoroutine(HitFeedbackRoutine(hitDirection));
    }

    IEnumerator HitFeedbackRoutine(Vector2 hitDirection)
    {
        Vector2 direction = hitDirection.sqrMagnitude > 0.0001f ? hitDirection.normalized : GetFallbackHitDirection();

        if (knockBackDistance > 0f && knockBackDuration > 0f)
            StartCoroutine(KnockBack(direction, knockBackDistance, knockBackDuration, false, false));

        if (spriteList != null)
        {
            spriteList.SetColor(hitFlashColor);
            yield return new WaitForSeconds(hitFlashDuration);
            spriteList.Color();
        }
        else
        {
            yield return new WaitForSeconds(hitFlashDuration);
        }

        hitFeedbackRoutine = null;
    }

    private void StopHitFeedback()
    {
        if (hitFeedbackRoutine != null)
            StopCoroutine(hitFeedbackRoutine);
        hitFeedbackRoutine = null;
        if (spriteList != null)
            spriteList.Color();
    }

    private Vector2 GetFallbackHitDirection()
    {
        if (lastAttacker != null)
            return (Vector2)(transform.position - lastAttacker.transform.position).normalized;

        if (target != null)
            return (Vector2)(transform.position - target.transform.position).normalized;

        return -transform.right;
    }

    private void HandleRangeChanged(int slot, float value)
    {
        if (slot != 0 || !EnsureBasicAttackColliderBinding())
            return;

        float scale = 0f;
        if (basicAttackCollider != null)
        {
            Vector3 lossyScale = basicAttackCollider.transform.lossyScale;
            float scaleX = Mathf.Abs(lossyScale.x);
            float scaleY = Mathf.Abs(lossyScale.y);
            scale = Mathf.Max(scaleX, scaleY);
        }

        if (scale >= 0.0001f)
            basicAttackCollider.radius = value / scale;
    }

    private bool EnsureBasicAttackColliderBinding()
    {
        if (basicAttackCollider != null)
            return true;

        if (skillManager == null || skillManager.slots == null || skillManager.slots.Count <= 0 || skillManager.slots[0].skill == null)
            return false;

        basicAttackCollider = skillManager.slots[0].skill.GetComponent<CircleCollider2D>();

        return basicAttackCollider != null;
    }

    public override float GetCooldownValue(int idx)
    {
        float ret = -1f;
        if (idx == 0)
        {
            stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.AttackSpeed), out ret);
            ret = 1f / ret;
        }
        else if (type == UnitType.Boss)
        {
            switch(idx)
            {
                case 1:
                    stat.TryGetStat(new StatKey(StatCategory.BossSkill1, Stat.Cooldown), out ret);
                    break;
                case 2:
                    stat.TryGetStat(new StatKey(StatCategory.BossSkill2, Stat.Cooldown), out ret);
                    break;
                case 3:
                    stat.TryGetStat(new StatKey(StatCategory.BossSkill3, Stat.Cooldown), out ret);
                    break;
            }
        }
        return ret;
    }
}
