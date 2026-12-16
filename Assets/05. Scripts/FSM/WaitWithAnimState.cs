using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// WaitState와 동일하지만 정렬 완료 후 애니메이션을 재생하는 기능이 추가됨
/// </summary>
public class WaitWithAnimState : FSMState
{
    public Vector3 destination;
    public Vector2 direction;
    public Vector2 previousPos;
    public float previousPosRecordTimer;
    bool isStuck;

    Animator anim;
    bool animPlayed = false;
    float animPlayDelay = 0.25f;
    string animTriggerName = "Posture";

    public WaitWithAnimState(FSM fsm, string animTriggerName)
    {
        this.fsm = fsm;
        this.controller = fsm.controller;
        this.animTriggerName = animTriggerName;
        anim = fsm.GetComponent<Animator>();
    }

    public override void OnStateEnter()
    {
        previousPos = fsm.transform.position;
        previousPosRecordTimer = 0;
        isStuck = false;
        if(!anim)
        {
            // Contoller측 초기화가 생성자 호출 시점보다 늦게 일어날 수 있으므로 재확인
            anim = fsm.controller.anim;
            if(!anim)
            {
                Debug.LogWarning($"WaitWithAnimState: Animator component not found on {fsm.name}. Trying to Find Animator");
                fsm.controller.anim = fsm.GetComponentInChildren<Animator>();
                anim = fsm.controller.anim;
                if (!anim)
                {
                    Debug.LogError($"WaitWithAnimState: Cannot find Animator component on {fsm.name}."); 
                }
            }
                
        }
    }

    public override void OnStateUpdate()
    {
        if (!fsm.shouldAlign)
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
        if (direction.sqrMagnitude > 0.1f)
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
        {
            direction = Vector2.zero;
            // 정렬 완료 후 딱 한 번 지정한 애니메이션 트리거 발동
            if (!animPlayed)
            {
                animPlayDelay -= Time.deltaTime;
                if (animPlayDelay <= 0f)
                {
                    anim.SetTrigger(animTriggerName);
                    animPlayed = true;
                    Debug.Log("WaitWithAnimState: Play animation " + animTriggerName);
                }
            }    
        }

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

