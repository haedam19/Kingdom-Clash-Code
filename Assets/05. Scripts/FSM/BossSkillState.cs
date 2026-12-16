using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossSkillState : FSMState
{
    // 필요하다면 boss 전용 컨트롤러 만들어 추가하기. 웬만하면 AIController에서 해결 볼 것.

    public int skillIndex;

    public BossSkillState(FSM fsm, int skillIndex)
    {
        this.fsm = fsm;
        this.controller = fsm.controller;
        this.skillIndex = skillIndex;
    }

    public override void OnStateEnter()
    {
        bool success = controller.FSMInput(skillIndex);
        if (!success)
            Debug.LogWarning("[BossSkillState] Failed to trigger skill.");
    }

    public override void OnStateUpdate()
    {

    }

    public override void OnStateExit()
    {

    }
}
