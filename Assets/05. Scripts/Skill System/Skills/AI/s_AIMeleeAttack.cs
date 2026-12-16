using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class s_AIMeleeAttack : Skill
{
    public float angle;
    private Vector2 direction;
    sp_Wait _sp_Wait;
    sp_CircularSectorAttack _sp_CircularSectorAttack;
    [SerializeField] CircleCollider2D attackCollider;
    private AIAudio aiAudio;

    public CircleCollider2D AttackCollider => attackCollider;

    protected override void Awake()
    {
        base.Awake();
        aiAudio = controller.GetComponentInChildren<AIAudio>(true);
        attackCollider.enabled = false;
        _sp_Wait = new sp_Wait(this, 0.15f, 0.2f);
        _sp_CircularSectorAttack = new sp_CircularSectorAttack(this, attackCollider, 0.5f * angle);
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
                if (aiAudio != null)
                    aiAudio.PlayBasicAttack();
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

        _sp_CircularSectorAttack._direction = direction;

        currentAction = _sp_Wait;
        currentActionIndex = 0;
        controller.animManager.Idle();
    }
}
