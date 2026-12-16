using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TutorialEnemyFSM : FSM
{
    public enum State { MOVE, CHASE, ATTACK, STUN, DEAD, WAIT }
    float attackRange;
    [SerializeField]
    float attackInitiationMargin;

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

    private void Start()
    {
        GameObject Attack = transform.Find("SkillSet").Find("Attack").gameObject;
        attackRange = Attack.GetComponent<CircleCollider2D>().radius;
    }

    public override void Transition()
    {
        bool transitionEnd = false;

        int nextState = curState;

        do
        {
            if (controller.health <= 0)
                nextState = (int)State.DEAD;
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
                            nextState = (int)State.CHASE;
                        break;
                    case (int)State.CHASE:
                        if (!target)
                            nextState = (int)State.MOVE;
                        else if (IsTargetInRange())
                            nextState = (int)State.ATTACK;
                        break;
                    case (int)State.ATTACK:
                        if (!target)
                            nextState = (int)State.MOVE;
                        else if (!IsTargetInRange())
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
        string[] targetLayers = { "Player", "Minion", "Tower", "Player_Ghost" };
        LayerMask mask = LayerMask.GetMask(targetLayers);
        UnitController otherController;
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
