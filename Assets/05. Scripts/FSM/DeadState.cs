using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeadState : FSMState
{
    public DeadState(FSM fsm)
    {
        this.fsm = fsm;
        this.controller = fsm.controller;
    }

    public override void OnStateEnter()
    {
        if(controller.isAlive)
            controller.Dead();
        fsm.enableTransition = false;
    }

    public override void OnStateUpdate()
    {

    }

    public override void OnStateFixedUpdate()
    {
        
    }

    public override void OnStateExit()
    {
        fsm.enableTransition = true;
    }
}
