using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChaseState : FSMState
{
    public Vector2 direction;
    public Vector2 previousPos;
    public float previousPosRecordTimer;
    bool isStuck;

    public ChaseState(FSM fsm)
    {
        this.fsm = fsm;
        this.controller = fsm.controller;
        previousPosRecordTimer = 0;
    }

    public override void OnStateEnter()
    {
        previousPos = fsm.transform.position;
        previousPosRecordTimer = 0;
        isStuck = false;
    }

    public override void OnStateUpdate()
    {
        previousPosRecordTimer += Time.deltaTime;
        if (previousPosRecordTimer > 1f)
        {
            isStuck = (previousPos - (Vector2)fsm.transform.position).magnitude < 1f;
            previousPosRecordTimer = 0f;
            previousPos = fsm.transform.position;
        }

        if (fsm.target)
        {
            direction = fsm.target.transform.position - controller.transform.position;
            if (direction.sqrMagnitude > 0.1f)
            {
                direction.Normalize();
                if (isStuck)
                {
                    // Debug.Log("끼임 발생! 조정 전 방향:" + direction);
                    direction = Quaternion.AngleAxis(-60f, Vector3.forward) * (Vector3)direction;
                    // Debug.Log("조정 후 방향:" + direction);
                }
            }
            else
                direction = Vector2.zero;
            controller.FSMMoveInput(direction);
        }
    }

    public override void OnStateFixedUpdate()
    {
        controller.Move();
    }

    public override void OnStateExit()
    {

    }
}
