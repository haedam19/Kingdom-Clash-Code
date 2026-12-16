using UnityEngine;
using StatSystem;

public class MeleeMinionFSM : FSM
{
    public enum State { MOVE, CHASE, ATTACK, STUN, DEAD, WAIT }
    [SerializeField]
    float attackInitiationMargin;

    public UnitExitArea ExitArea { get; set; }

    void Awake()
    {
        controller = GetComponent<AIController>();
        sensor = GetComponentInChildren<EnemySensor>();
        states = new FSMState[System.Enum.GetValues(typeof(State)).Length];

        states[(int)State.MOVE] = new MoveState(this);
        states[(int)State.CHASE] = new ChaseState(this);
        states[(int)State.ATTACK] = new BasicAttackState(this);
        states[(int)State.STUN] = new IdleState(this);
        states[(int)State.DEAD] = new DeadState(this);
        states[(int)State.WAIT] = new WaitState(this);
    }

    protected override void Update()
    {
        SyncTargetFromSensor();
        states[curState].OnStateUpdate();

        bool isArrived = ((Vector2)transform.position - curWayPoint).sqrMagnitude < 1f || transform.position.x > curWayPoint.x;

        if (isArrived && curWayPointIdx < wayPoints.Count - 1)
        {
            curWayPointIdx += 1;
            curWayPoint = wayPoints[curWayPointIdx];
        }
    }

    public override void Transition()
    {
        bool transitionEnd = false;

        int nextState = curState;

        do
        {
            if (controller.health <= 0)
                nextState = (int)State.DEAD;
            else if (ExitArea != null && ExitArea.Contains(transform.position))
            {
                if (controller.hpFrameRect != null)
                    controller.hpFrameRect.gameObject.SetActive(false);
                nextState = (int)State.DEAD;
            }
            else if (eventWaitingFlag)
                nextState = (int)State.WAIT;
            else if (controller.stunTime > 0)
                nextState = (int)State.STUN;
            else
            {
                switch (curState)
                {
                    case (int)State.MOVE:
                        if (target)
                            nextState = (int)State.CHASE; // 타겟 지정됨: MOVE -> CHASE
                        break;
                    case (int)State.CHASE:
                        if (!target)
                            nextState = (int)State.MOVE; // 타겟 없음: CHASE -> MOVE
                        else if (IsTargetInRange())
                            nextState = (int)State.ATTACK; // 타겟이 공격 범위 안까지 근접: CHASE -> ATTACK
                        break;
                    case (int)State.ATTACK:
                        if (!target)
                            nextState = (int)State.MOVE; // 타겟 없음: ATTACK -> MOVE
                        else if (!IsTargetInRange() && controller.mutex) // 타겟이 공격 범위 밖으로 이동: ATTACK -> CHASE
                            nextState = (int)State.CHASE;
                        break;
                    case (int)State.STUN:
                        if (controller.stunTime <= 0)
                            nextState = (int)State.MOVE;
                        break;
                    case (int)State.WAIT:
                        if (!eventWaitingFlag)
                            nextState = (int)State.MOVE;
                        break;
                }
            } 

            if (nextState != curState)
                ChangeState(nextState);
            else
                transitionEnd = true;

        } while (!transitionEnd);
    }

    public bool IsTargetInRange()
    {
        LayerMask mask = LayerMask.GetMask("Enemy");
        UnitController otherController;
        controller.stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Range), out float attackRange);
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, attackRange - attackInitiationMargin, mask);
        foreach (Collider2D hit in hits)
        {
            if (hit.gameObject.TryGetComponent(out otherController))
            {
                if (otherController == target)
                    return true;
            }
        }
        return false;
    }
}
