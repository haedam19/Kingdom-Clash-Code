using System.Collections.Generic;
using UnityEngine;

public class FSM : MonoBehaviour
{
    // Controller That FSM controls.
    public AIController controller;
    protected EnemySensor sensor;
    public bool followWayPoints = true;

    protected FSMState[] states;
    public int initialState = 0;
    public int curState = 0;
    public UnitController target;
    public List<Vector2> wayPoints;
    public int curWayPointIdx;
    public Vector2 curWayPoint;

    public Vector3 spawnPos;
    [HideInInspector] public bool shouldAlign = false; // event waiting 중 정렬을 위해 특정 위치로 이동시킬 필요가 있는 경우 활성화
    [HideInInspector] public bool eventWaitingFlag = false; // 이벤트 연출시 유닛을 강제로 WaitState로 고정시키는 플래그 
    [HideInInspector] public Vector3 waitingAlignOffset = Vector3.zero; // event waiting 연출 중 정렬이 필요한 경우, 스폰지점으로부터 이동할 변위

    // If false, prevent auto transitions to control states through external codes.
    public bool enableTransition = true;

    protected virtual void Update()
    {
        SyncTargetFromSensor();
        states[curState].OnStateUpdate();

        if (followWayPoints)
        {
            if (transform.position.x < curWayPoint.x + 1f && curWayPointIdx < wayPoints.Count - 1)
            {
                curWayPointIdx += 1;
                curWayPoint = wayPoints[curWayPointIdx];
            }
        }
        else
        {
            curWayPoint = Vector2.zero;
            curWayPointIdx = 0;
        } 
    }

    protected virtual void FixedUpdate()
    {
        SyncTargetFromSensor();
        states[curState].OnStateFixedUpdate();
    }
    
    protected virtual void LateUpdate()
    {
        SyncTargetFromSensor();
        if (enableTransition)
            Transition();
    }

    protected void SyncTargetFromSensor()
    {
        target = sensor != null ? sensor.GetTarget() : null;
        controller.target = target != null ? target.gameObject : null;
    }

    protected void ChangeState(int nextState)
    {
        states[curState].OnStateExit();
        curState = nextState;
        states[curState].OnStateEnter();
    }

    public virtual void Transition() { }

    public void ResetFSM()
    {
        curState = initialState;
        wayPoints.Clear();
        curWayPointIdx = 0;
        curWayPoint = Vector2.zero;
        sensor?.ResetTarget();
        SyncTargetFromSensor();
    }
}
