using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillReference : Skill
{
    /*
    스킬에 필요한 변수 선언
    */

    /*
    스킬 피스 선언
    */

    protected override void Awake()
    {
        base.Awake();
        //스킬 피스 초기화
        //needControlLock = false; //락 여부 관리(초깃값)
        //needSkillLock = false;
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
        switch (currentActionIndex)
        {
            case 0:
                if (isProceedable)
                {
                    currentActionIndex += 1;
                    //currentAction = /*다음 동작*/;
                    currentAction.ActionEnter();
                }
                else
                {
                    TerminateSkill();
                }
                break;
            case 1:
                currentActionIndex += 1;
                //currentAction = /*다음 동작*/;
                currentAction.ActionEnter();
                break;
            case 2:
                TerminateSkill();
                break;
        }
    }

    public override void InitializeSkill()
    {
        base.InitializeSkill();
        // 스킬 변수 등 초기화
        //currentAction = ; 초기 스킬피스 지정
        currentActionIndex = 0;
    }
}
