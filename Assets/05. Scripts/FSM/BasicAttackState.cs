using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BasicAttackState : FSMState
{
    public BasicAttackState(FSM fsm)
    {
        this.fsm = fsm;
        this.controller = fsm.controller;
    }

    public override void OnStateEnter()
    {
        fsm.controller.rb.mass = 1e+5f;
        controller.animManager.Idle();
    }

    public override void OnStateUpdate()
    {
        // FSM에서는 상태전환이 LateUpdate에서 호출되기 때문에
        // 유닛이 사라진 딱 한 프레임에 한해 target이 null 상태에서 스킬이 발동될 수 있음.
        // 이를 방어하기 위해 한 번 더 target null 체크 수행.
        if (fsm.target == null)
            return;
        controller.FSMInput(0);
    }

    public override void OnStateExit()
    {
        fsm.controller.rb.mass = 1e+3f;
    }
}
