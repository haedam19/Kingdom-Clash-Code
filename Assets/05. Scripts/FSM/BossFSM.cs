using JetBrains.Annotations;
using StatSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossFSM : FSM
{
    /*
     * stage는 몇 번째로 출현하는 보스인지에 대한 값.
     * stage가 높아짐에 stat 값이 상승하고 따라 스킬이 추가될 뿐이므로 
     * 보스들은 공통 FSM을 사용하고, stage에 따라 허용 state를 
     * 
    */
    const int MaxLevel = 3;
    [SerializeField][Range(0, MaxLevel)] private int level = 1;

    public enum State { MOVE, CHASE, ATTACK, STUN, DEAD, WAIT, SKILL1, SKILL2, SKILL3 }
    [SerializeField] GameObject attackRoot = null;
    [SerializeField] float attackInitiationMargin;

    void Awake()
    {
        controller = GetComponent<AIController>();
        sensor = GetComponentInChildren<EnemySensor>();

        level = ValidateFSMLevel();
        int numOfStates = System.Enum.GetValues(typeof(State)).Length - 3 + level;
        states = new FSMState[System.Enum.GetValues(typeof(State)).Length];

        states[(int)State.MOVE] = new MoveState(this);
        states[(int)State.CHASE] = new ChaseState(this);
        states[(int)State.ATTACK] = new BasicAttackState(this);
        states[(int)State.STUN] = new IdleState(this);
        states[(int)State.DEAD] = new DeadState(this);
        states[(int)State.WAIT] = new WaitWithAnimState(this, "Posture");
        if (level >= 1)
            states[(int)State.SKILL1] = new BossSkillState(this, 1);
        if (level >= 2)
            states[(int)State.SKILL2] = new BossSkillState(this, 2);
        if (level >= 3)
            states[(int)State.SKILL3] = new BossSkillState(this, 3);
    }

    private void Start()
    {
        GameObject Attack = transform.Find("SkillSet").Find("Attack").gameObject;
    }

    public override void Transition()
    {
        bool transitionEnd = false;

        int nextState = curState;

        // 이번 Transition 호출에서 방문한 state들의 비트마스크.
        // 한 프레임 안에서 이미 방문한 state로 되돌아가려 하면 강제 탈출
        int visitedMask = 1 << curState;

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
                        else
                        {
                            int skillIndex = TrySelectSkill();
                            if (skillIndex > 0)
                                nextState = (int)GetSkillStateFromIndex(skillIndex);
                            else if (IsTargetInRange(0))
                                nextState = (int)State.ATTACK;
                        }
                        break;
                    case (int)State.ATTACK:
                        if (!target)
                            nextState = (int)State.MOVE;
                        else
                        {
                            int skillIndex = TrySelectSkill();
                            if (skillIndex > 0)
                                nextState = (int)GetSkillStateFromIndex(skillIndex);
                            else if (!IsTargetInRange())
                                nextState = (int)State.CHASE;
                        }
                        break;
                    case (int)State.STUN:
                        if (controller.stunTime <= 0)
                            nextState = (int)State.MOVE;
                        break;
                    case (int)State.WAIT:
                        if (!eventWaitingFlag)
                            nextState = (int)State.MOVE;
                        break;
                    case (int)State.SKILL1:
                    case (int)State.SKILL2:
                    case (int)State.SKILL3:
                    { 
                        int skillIndex = GetSkillIndexFromState((State)curState);
                        if (!controller.skillManager.slots[skillIndex].skill.isActive)
                            nextState = target ? (int)State.CHASE : (int)State.MOVE;
                    }
                        break;
                }
            }

            if (nextState == curState)
            {
                transitionEnd = true;
            }
            else if ((visitedMask & (1 << nextState)) != 0)
            {

                transitionEnd = true;
            }
            else
            {
                visitedMask |= 1 << nextState;
                ChangeState(nextState);
            }

        } while (!transitionEnd);
    }

    //public bool IsTargetInRange()
    //{
    //    string[] targetLayers = { "Player", "Minion", "Tower", "Player_Ghost" };
    //    LayerMask mask = LayerMask.GetMask(targetLayers);
    //    UnitController otherController;
    //    controller.stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Range), out float attackRange);
    //    Vector3 attackRootOffset = attackRoot ? attackRoot.transform.localPosition : Vector3.zero;
    //    Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position + attackRootOffset, attackRange - attackInitiationMargin, mask);
    //    foreach (Collider2D hit in hits)
    //    {
    //        if (hit.gameObject.TryGetComponent(out otherController))
    //        {
    //            if (otherController == target)
    //                return true;
    //        }
    //    }
    //    return false;
    //}

    public bool IsTargetInRange(int index = 0)
    {
        if (index < 0 || index > level || target == null)
            return false;

        string[] targetLayers = { "Player", "Minion", "Tower", "Player_Ghost" };
        LayerMask mask = LayerMask.GetMask(targetLayers);
        UnitController otherController;

        float range;
        StatKey key;
        switch (index)
        {
            case 0:
                key = new StatKey(StatCategory.BasicAttack, Stat.Range);
                break;
            case 1:
                key = new StatKey(StatCategory.BossSkill1, Stat.Distance);
                break;
            case 2:
                key = new StatKey(StatCategory.BossSkill2, Stat.Distance);
                break;
            case 3:
                key = new StatKey(StatCategory.BossSkill3, Stat.Distance);
                break;
            default:
                return false;
        }
        if(!controller.stat.TryGetStat(key, out range))
            return false;

        Vector3 attackRootOffset = attackRoot ? attackRoot.transform.localPosition : Vector3.zero;
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position + attackRootOffset, range - attackInitiationMargin, mask);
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

    /// <summary> 레벨 값의 유효성 검사 및 유효한 레벨로의 보정을 수행합니다.</summary>
    private int ValidateFSMLevel()
    {
        SkillManager skillManager = controller.skillManager != null
            ? controller.skillManager
            : GetComponentInChildren<SkillManager>();

        if (skillManager == null || skillManager.slots == null)
        {
            Debug.LogError("[BossFSM] 스킬 매니저 또는 스킬 슬롯이 없어 보스 레벨을 0으로 설정합니다.", this);
            return 0;
        }

        // 슬롯 0은 기본 공격이므로 스킬에 사용할 수 있는 마지막 슬롯 인덱스가 최대 레벨입니다.
        int maxAvailableLevel = Mathf.Min(MaxLevel, skillManager.slots.Count - 1);
        if (maxAvailableLevel < 1)
        {
            Debug.LogWarning("[BossFSM] 보스 스킬 슬롯이 없어 보스 레벨을 0으로 설정합니다.", this);
            return 0;
        }

        int validLevel = Mathf.Clamp(level, 0, maxAvailableLevel);
        if (validLevel != level)
            Debug.LogWarning($"[BossFSM] 보스 레벨 {level}을(를) 사용 가능한 레벨 {validLevel}(으)로 보정합니다.", this);

        return validLevel;
    }

    private int TrySelectSkill()
    {
        if (IsCastingAnySkills() || !controller.mutex)
            return 0;

        if (ShouldResumeSkill1())
            return 1;

        for (int i = level; i >= 1; i--)
        {
            if (controller.skillManager.isSkillReady(i) && IsTargetInRange(i))
                return i;
        }
        return 0; // 사용 가능한 스킬 없음
    }

    private bool ShouldResumeSkill1()
    {
        if (level < 1 || controller.skillManager.slots.Count <= 1)
            return false;

        s_BossTripleStrike tripleStrike = controller.skillManager.slots[1].skill as s_BossTripleStrike;
        if (tripleStrike == null)
            return false;

        return tripleStrike.HasPendingSequence
            && controller.skillManager.isSkillReady(1)
            && IsTargetInRange(1);
    }

    /// <summary> 기본공격을 제외한 스킬 중 시전 중인 스킬이 있는지 체크. </summary>
    private bool IsCastingAnySkills()
    {
        for (int i = 1; i <= level; i++)
        {
            if (controller.skillManager.slots[i].skill.isActive)
                return true;
        }
        return false;
    }

    private State GetSkillStateFromIndex(int index)
    {
        return index switch
        {
            1 => State.SKILL1,
            2 => State.SKILL2,
            3 => State.SKILL3,
            _ => State.MOVE
        };
    }

    private int GetSkillIndexFromState(State state)
    {
        return state switch
        {
            State.SKILL1 => 1,
            State.SKILL2 => 2,
            State.SKILL3 => 3,
            _ => 0
        };
    }
}
