using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class s_Surge : Skill
{
    [SerializeField] GameObject effectUnder;
    [SerializeField] GameObject effectOver;
    [SerializeField] AudioClip castSound;

    sp_Surge _sp_surge;

    protected override void Awake()
    {
        base.Awake();
        effectUnder.SetActive(false);
        effectOver.SetActive(false);
        _sp_surge = new sp_Surge(this, effectOver, effectUnder, castSound);
        needControlLock = false;
        needSkillLock = false;
    }

    protected override void Update()
    {
        base.Update(); //액션 업데이트 및 쿨타임 관리
        //내용 구현
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        //내용 구현
    }

    public override void TransitAction()
    {
        TerminateSkill();
    }

    public override void InitializeSkill()
    {
        base.InitializeSkill();
        // 스킬 변수 등 초기화
        currentAction = _sp_surge;
        currentActionIndex = 0;
    }

    public override void ForceStopSkill()
    {
        currentAction.ActionForceStop();
    }
}
