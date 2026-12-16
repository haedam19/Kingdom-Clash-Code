using System.Collections;
using System.Collections.Generic;
using StatSystem;
using UnityEngine;

public class s_BossAttack1 : Skill
{
    private const float IndicatorRangeAtUnitScale = 10f;

    public GameObject indicator;
    public float angle;
    private Vector2 direction;
    sp_AttackWarning _sp_AttackWarning;
    sp_BossKnockBackAttack _sp_BossKnockBackAttack;
    [SerializeField] CircleCollider2D attackCollider;
    private Vector3 indicatorBaseScale;
    private BossAudio bossAudio;

    protected override void Awake()
    {
        base.Awake();
        bossAudio = controller.GetComponentInChildren<BossAudio>(true);
        indicatorBaseScale = indicator.transform.localScale;
        attackCollider.enabled = false;
        _sp_AttackWarning = new sp_AttackWarning(this, indicator, sp_AttackWarning.IndicatorType.Quadrant, 0.75f);
        _sp_BossKnockBackAttack = new sp_BossKnockBackAttack(this, attackCollider, 0.5f * angle);
        needSkillLock = true;
        needControlLock = true;
    }

    protected override void Update()
    {
        if (isActive && currentAction == _sp_AttackWarning)
            UpdateIndicatorScale();

        base.Update(); //액션 업데이트 및 쿨타임 관리
        //내용 구현
    }

    public override void TransitAction()
    {
        switch (currentActionIndex)
        {
            case 0:
                currentActionIndex += 1;
                currentAction = _sp_BossKnockBackAttack;
                currentAction.ActionEnter();
                controller.animManager.Attack();
                bossAudio?.PlayBasicAttack();
                break;
            case 1:
                TerminateSkill();
                break;
        }
    }

    public override void InitializeSkill()
    {
        UpdateIndicatorScale();

        target = controller.target;

        if (target == null)
        {
            TerminateSkill();
            return;
        }
        direction = target.transform.position - controller.transform.position;
        direction.Normalize();

        _sp_AttackWarning._direction = direction;
        _sp_BossKnockBackAttack._direction = direction;

        currentAction = _sp_AttackWarning;
        currentActionIndex = 0;
        controller.animManager.Idle();
    }

    private void UpdateIndicatorScale()
    {
        if (controller.stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Range), out float range))
        {
            float scale = Mathf.Max(0f, range) / IndicatorRangeAtUnitScale;
            indicator.transform.localScale = new Vector3(
                indicatorBaseScale.x * scale,
                indicatorBaseScale.y * scale,
                indicatorBaseScale.z);
        }
    }

    public static IEnumerator KnockBack(Rigidbody2D rb, Vector2 dir, float time, float dist)
    {

        yield return new WaitForSeconds(0.1f);
    }
}
