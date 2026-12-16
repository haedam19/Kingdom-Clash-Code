using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class s_BossAttack2 : Skill
{
    public GameObject indicator;

    [SerializeField] float proportionalDamage;
    public float angle;
    private Vector2 direction;
    sp_AttackWarning _sp_AttackWarning;
    sp_CircularSectorAttack _sp_CircularSectorAttack;
    [SerializeField] CircleCollider2D attackCollider;

    protected override void Awake()
    {
        base.Awake();
        attackCollider.enabled = false;
        _sp_AttackWarning = new sp_AttackWarning(this, indicator, sp_AttackWarning.IndicatorType.Quadrant, 0.75f);
        _sp_CircularSectorAttack = new sp_CircularSectorAttack(this, attackCollider, 0.5f * angle, proportionalDamage);
        needSkillLock = true;
        needControlLock = true;
    }

    protected override void Update()
    {
        base.Update(); //액션 업데이트 및 쿨타임 관리
        //내용 구현
    }

    public override void TransitAction()
    {
        switch (currentActionIndex)
        {
            case 0:
                currentActionIndex += 1;
                currentAction = _sp_CircularSectorAttack;
                currentAction.ActionEnter();
                controller.animManager.Attack();
                break;
            case 1:
                TerminateSkill();
                break;
        }
    }

    public override void InitializeSkill()
    {
        target = controller.target;
        direction = target.transform.position - controller.transform.position;
        direction.Normalize();

        _sp_AttackWarning._direction = direction;
        _sp_CircularSectorAttack._direction = direction;

        currentAction = _sp_AttackWarning;
        currentActionIndex = 0;
        controller.animManager.Idle();
    }
}
