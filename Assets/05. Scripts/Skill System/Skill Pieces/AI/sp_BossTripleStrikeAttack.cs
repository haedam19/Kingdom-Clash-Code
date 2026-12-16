using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using StatSystem;

public class sp_BossTripleStrikeAttack : SkillPiece
{
    // 최초 1회 초기화 이후 불변
    int index; // 0-based
    float attackAnimClipLength;
    float damageMultiplier;
    string speedParameterName;
    Animator unitAnim;
    Animator dashTrailAnim;
    Collider2D collider;
    private readonly AudioClip attackSound;
    private readonly float attackVolume;

    // 스킬로부터 주입
    public Vector2 direction;

    // 매 시전마다 재계산
    float damage;
    float distance;
    float duration;
    Rigidbody2D rb;
    DragStateController.Handle dashDragHandle;
    HashSet<UnitController> hitControllers = new HashSet<UnitController>();

    // 대시 코루틴 캐싱
    Coroutine dashCoroutine;
    // 상태 플래그
    bool isRestored = true; // rb와 콜라이더 상태가 원상복구 되어있는지 여부

    // 공격 시작과 동시에 판정이 켜지면 공격 뒤쪽에 있는 것 같은데 맞는 문제가 생김.
    // 시각적 보정을 위해 콜라이더 지연 활성화를 위한 필드
    float normalizedHitTime = 0.1f;
    float elapsedTime = 0f;

    public sp_BossTripleStrikeAttack(Skill skill,
        int attakIndex,
        Animator unitAnimator,
        Animator dashTrailAnimator,
        float attackAnimClipLength,
        float damageMultiplier,
        string speedParameterName,
        Collider2D col,
        AudioClip attackSound = null,
        float attackVolume = 1f) : base(skill)
    {
        this.skill = skill;
        index = attakIndex;
        unitAnim = unitAnimator;
        dashTrailAnim = dashTrailAnimator;
        this.attackAnimClipLength = attackAnimClipLength;
        this.damageMultiplier = damageMultiplier;
        this.speedParameterName = speedParameterName;
        collider = col;
        this.attackSound = attackSound;
        this.attackVolume = Mathf.Clamp01(attackVolume);
    }

    public override void ActionEnter()
    {
        if(!TryGetParametersFromStat())
        {
            Debug.LogError("[sp_BossTripleStrikeAttack] Failed to skill parameters. Shutting down action.");
            skill.ForceStopSkill();
            return;
        }

        rb = skill.controller.rb;
        skill.controller.gameObject.layer = LayerMask.NameToLayer("Enemy_Ghost"); // 통과해서 돌진할 수 있도록 임시로 충돌 판정 없애기
        collider.enabled = true;
        hitControllers.Clear();
        isRestored = false;
        elapsedTime = 0f;

        dashCoroutine = skill.StartCoroutine(Dash());
        InitAnimations();

        if (attackSound != null && AudioManager.Instance != null)
            AudioManager.Instance.Play(AudioChannel.SFX, attackSound, volume: attackVolume, startTime: 0.05f, followTarget: skill.controller.transform);
    }

    public override void ActionExit()
    {
        RestoreUnitState();
        skill.TransitAction();
    }

    public override void ActionForceStop()
    {
        base.ActionForceStop();
        RestoreUnitState();
    }

    public override void ActionUpdate()
    {
        elapsedTime += Time.deltaTime;
        if (elapsedTime >= duration * normalizedHitTime)
            collider.enabled = true;
    }

    public override void TriggerEnter(Collider2D other)
    {
        UnitController hitController = other.GetComponent<UnitController>();
        if (hitController == null)
            hitController = other.GetComponentInParent<UnitController>();

        if (hitController == null || hitController == skill.controller || !hitController.isAlive)
            return;

        if (Skill.GetTeam(hitController.tag) != Skill.Team.Player)
            return;

        if (!hitControllers.Add(hitController))
            return;

        hitController.TakeDamage(damage, skill.controller);
    }

    /// <summary>
    /// 필요한 스탯값을 스탯시스템으로부터 얻어옵니다.
    /// </summary>
    bool TryGetParametersFromStat()
    {
        IStatComponent stat = skill.controller.stat;

        bool ret = stat.TryGetStat(new StatKey(StatCategory.BossSkill1, Stat.Damage), out damage) &&
            stat.TryGetStat(new StatKey(StatCategory.BossSkill1, Stat.Distance), out distance) &&
            stat.TryGetStat(new StatKey(StatCategory.BossSkill1, Stat.Duration), out duration);

        damage *= damageMultiplier;
        return ret;
    }

    void InitAnimations()
    {
        float animPlaySpeed = duration > 0.001 ? attackAnimClipLength / duration : 1f;
        unitAnim.SetFloat(speedParameterName, animPlaySpeed);
        unitAnim.Play($"BossTripleStrike.Attack{index + 1}"); // 애니메이터에서 인덱스는 1-based이므로 1 더해 적용
        float rotZ = Mathf.Atan2(direction.y, direction.x);
        if (dashTrailAnim)
        {
            dashTrailAnim.SetFloat(speedParameterName, animPlaySpeed);
            dashTrailAnim.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
            dashTrailAnim.enabled = true; // dash trail effect 클립이 할당된 단일 state만 존재.
        }
        else
            Debug.LogWarning("보스 스킬 1의 dash trail animator가 할당되지 않았습니다.");
        
    }

    IEnumerator Dash()
    {
        skill.controller.FlipSprites(direction.x > 0);
        dashDragHandle = skill.controller.dragStateController?.Acquire(DragStateController.State.Dash);
        rb.velocity = direction * distance / Mathf.Max(duration, 0.1f);
        yield return new WaitForSeconds(duration);

        ActionExit();
    }

    void RestoreUnitState()
    {
        if (isRestored)
            return;

        isRestored = true;
        rb.velocity = Vector3.zero;
        skill.controller.dragStateController?.Release(dashDragHandle);
        dashDragHandle = null;
        collider.enabled = false;
        if (dashTrailAnim)
            dashTrailAnim.enabled = false;
        skill.controller.gameObject.layer = LayerMask.NameToLayer("Enemy");
        if (dashCoroutine != null)
            skill.StopCoroutine(dashCoroutine);
        dashCoroutine = null;
    }
}
