using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaitState : FSMState
{
    public Vector3 destination;
    public Vector2 direction;
    public Vector2 previousPos;
    public float previousPosRecordTimer;
    bool isStuck;

    public WaitState(FSM fsm)
    {
        this.fsm = fsm;
        this.controller = fsm.controller;
    }

    public override void OnStateEnter()
    {
        previousPos = fsm.transform.position;
        previousPosRecordTimer = 0;
        isStuck = false;
    }

    public override void OnStateUpdate()
    {
        if(!fsm.shouldAlign)
        {
            controller.FSMMoveInput(Vector2.zero); // 정렬 움직임 필요 없으면 영벡터 입력
            return;
        }
            
        Vector3 destination = fsm.spawnPos + fsm.waitingAlignOffset;

        previousPosRecordTimer += Time.deltaTime;
        if (previousPosRecordTimer > 1f)
        {
            isStuck = (previousPos - (Vector2)fsm.transform.position).magnitude < 1f;
            previousPosRecordTimer = 0f;
            previousPos = fsm.transform.position;
        }

        direction = (Vector2)destination - (Vector2)controller.transform.position;
        if (direction.sqrMagnitude > 0.01f)
        {
            direction.Normalize();
            if (isStuck)
            {
                //Debug.Log("끼임 발생! 조정 전 방향:" + direction);
                bool randomBit = Random.Range(0f, 1f) > 0.5f;
                direction = Quaternion.AngleAxis(randomBit ? 60f : -60f, Vector3.forward) * (Vector3)direction;
                //Debug.Log("조정 후 방향:" + direction);
            }
        }
        else
            direction = Vector2.zero;

        controller.FSMMoveInput(direction);
    }

    public override void OnStateFixedUpdate()
    {
        controller.Move();
    }

    public override void OnStateExit()
    {

    }
}
