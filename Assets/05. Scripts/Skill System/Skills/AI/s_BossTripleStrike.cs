using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using StatSystem;

public class s_BossTripleStrike : Skill
{
    private enum Step
    {
        Warning1,
        Strike1,
        Wait1,
        Warning2,
        Strike2,
        Wait2,
        Warning3,
        Strike3,
        Wait3
    }

    private sealed class StepStarter : SkillPiece
    {
        private readonly s_BossTripleStrike owner;

        public StepStarter(s_BossTripleStrike skill) : base(skill)
        {
            owner = skill;
        }

        public override void ActionEnter()
        {
            owner.BeginStep(owner.nextStep);
        }

        public override void ActionUpdate() { }

        public override void ActionExit() { }
    }

    // Constants
    private const int SkillSlot = 1;

    // Skill pieces
    private sp_AnimatedAttackWarning[] charges; // 공격 전 인디케이터 표시 및 차지 동작
    private sp_BossTripleStrikeAttack[] attacks; // 돌진하며 공격
    private sp_Wait sp_wait;

    private StepStarter _stepStarter; // 타겟 탐색 실패로 시작과 동시에 스킬 중단시 꼬임 방지를 위한 안전 진입용 스킬피스
    private Step nextStep = Step.Warning1;
    private Step activeStep = Step.Warning1;

    [Header("Reference")]
    public GameObject indicator;
    public Animator dashTrailEffectAnim;
    public CircleCollider2D attackCollider;
    public List<AnimationClip> chargeAnimClips;
    public List<AnimationClip> attackAnimClips;

    [Header("Sound")]
    [SerializeField] private AudioClip chargeSound;
    [SerializeField, Range(0f, 1f)] private float chargeVolume = 1f;
    [SerializeField] private AudioClip firstAttackSound;
    [SerializeField, Range(0f, 1f)] private float firstAttackVolume = 1f;
    [SerializeField] private AudioClip secondAttackSound;
    [SerializeField, Range(0f, 1f)] private float secondAttackVolume = 1f;
    [SerializeField] private AudioClip thirdAttackSound;
    [SerializeField, Range(0f, 1f)] private float thirdAttackVolume = 1f;

    // 스탯 시스템으로부터 받는 데미지는 3번의 공격이 공통값을 사용하며, 각 공격별로 배율을 다르게 설정해 데미지를 조정
    [Header("Parameters")]
    public float firstAttackMultiplier = 1f;
    public float secondAttackMultiplier = 1f;
    public float thirdAttackMultiplier = 1f;
    [Tooltip("각 공격의 준비 동작 및 경고 표시 시간")]
    public float preDelay = 0.5f; // 공격 경고 표시 시간
    [Tooltip("공격 후 경직 시간")]
    public float postDelay = 1.5f;

    public bool HasPendingSequence => nextStep != Step.Warning1;
    public Vector2 DashDirection { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        if (chargeAnimClips == null || attackAnimClips == null || chargeAnimClips.Count != 3 || attackAnimClips.Count != 3)
        {
            Debug.LogError("[s_BossTripleStrike] 공격 준비 애니메이션 클립과 공격 애니메이션 클립이 정확히 3개씩 준비되어야 합니다.");
            enabled = false;
            return;
        }
        for (int i = 0; i < 3; i++)
        {
            if (chargeAnimClips[i] == null || attackAnimClips[i] == null)
            {
                Debug.LogError($"[s_BossTripleStrike] 공격 준비 애니메이션 클립과 공격 애니메이션 클립은 null일 수 없습니다. (index: {i})");
                enabled = false;
                return;
            }
        }

        charges = new sp_AnimatedAttackWarning[3]
        {
            new sp_AnimatedAttackWarning(this, indicator, sp_AttackWarning.IndicatorType.Line, preDelay, controller.anim,
                chargeAnimClips[0].length, "BossTripleStrike.Charge1", "Skill1AnimSpeed", chargeSound, chargeVolume),
            new sp_AnimatedAttackWarning(this, indicator, sp_AttackWarning.IndicatorType.Line, preDelay, controller.anim,
                chargeAnimClips[1].length, "BossTripleStrike.Charge2", "Skill1AnimSpeed", chargeSound, chargeVolume),
            new sp_AnimatedAttackWarning(this, indicator, sp_AttackWarning.IndicatorType.Line,preDelay, controller.anim,
                chargeAnimClips[2].length, "BossTripleStrike.Charge3", "Skill1AnimSpeed", chargeSound, chargeVolume)
        };
        attacks = new sp_BossTripleStrikeAttack[3]
        {
            new sp_BossTripleStrikeAttack(this, 0, controller.anim, dashTrailEffectAnim,
                attackAnimClips[0].length, firstAttackMultiplier, "Skill1AnimSpeed", attackCollider, firstAttackSound, firstAttackVolume),
            new sp_BossTripleStrikeAttack(this, 1, controller.anim, dashTrailEffectAnim,
                attackAnimClips[1].length, secondAttackMultiplier, "Skill1AnimSpeed", attackCollider, secondAttackSound, secondAttackVolume),
            new sp_BossTripleStrikeAttack(this, 2, controller.anim, dashTrailEffectAnim,
                attackAnimClips[2].length, thirdAttackMultiplier, "Skill1AnimSpeed", attackCollider, thirdAttackSound, thirdAttackVolume)
        };

        sp_wait = new sp_Wait(this, postDelay);
        _stepStarter = new StepStarter(this);
        needControlLock = true;
        needSkillLock = true;
    }

    protected override void Update()
    {
        base.Update();
    }
    
    protected override void FixedUpdate()
    {
        base.FixedUpdate();
    }

    public override void TransitAction()
    {
        switch (activeStep)
        {
            case Step.Warning1:
                BeginStep(Step.Strike1);
                break;
            case Step.Strike1:
                BeginStep(Step.Wait1);
                break;
            case Step.Wait1:
                BeginStep(Step.Warning2);
                break;
            case Step.Warning2:
                BeginStep(Step.Strike2);
                break;
            case Step.Strike2:
                BeginStep(Step.Wait2);
                break;
            case Step.Wait2:
                BeginStep(Step.Warning3);
                break;
            case Step.Warning3:
                BeginStep(Step.Strike3);
                break;
            case Step.Strike3:
                BeginStep(Step.Wait3);
                break;
            case Step.Wait3:
                nextStep = Step.Warning1;
                TerminateSkill();
                break;
        }
    }

    public override void ForceStopSkill()
    {
        nextStep = Step.Warning1;
        base.ForceStopSkill();
    }

    public override void TerminateSkill()
    {
        base.TerminateSkill();
        controller.animManager.Idle();
    }

    public override void InitializeSkill()
    {
        currentAction = _stepStarter;
        currentActionIndex = (int)nextStep;
    }

    private void BeginStep(Step step)
    {
        activeStep = step;
        nextStep = step;
        currentActionIndex = (int)step;

        switch (step)
        {
            case Step.Warning1:
            case Step.Warning2:
            case Step.Warning3:
                if (!SelectTarget())
                {
                    AbortForNoTarget();
                    return;
                }
                SyncDashDirection(StepToAttackIndex(step));
                currentAction = charges[GetStepIndex(step)];
                controller.animManager.Idle();
                break;
            case Step.Strike1:
                currentAction = attacks[0];
                break;
            case Step.Strike2:
                currentAction = attacks[1];
                break;
            case Step.Strike3:
                currentAction = attacks[2];
                break;
            case Step.Wait1:
            case Step.Wait2:
            case Step.Wait3:
                currentAction = sp_wait;
                controller.animManager.Idle();
                break;
        }

        currentAction.ActionEnter();
    }

    private int GetStepIndex(Step step)
    {
        return step switch
        {
            Step.Warning1 or Step.Strike1 or Step.Wait1 => 0,
            Step.Warning2 or Step.Strike2 or Step.Wait2 => 1,
            Step.Warning3 or Step.Strike3 or Step.Wait3 => 2,
            _ => 0
        };
    }

    private void AbortForNoTarget()
    {
        currentAction?.ActionForceStop();
        manager?.ClearCooldown(SkillSlot);
        ReleaseLock();
        isActive = false;
        target = null;
        controller.target = null;
        controller.animManager.Idle();
    }

    // 타겟 우선순위: 플레이어를 최우선으로 선택하고, 플레이어가 없으면 TargetingPriority가 높은 대상,
    // TargetingPriority가 같으면 보스에게서 더 멀리 있는 대상을 선택합니다.
    private bool SelectTarget()
    {
        if (controller.stat == null || !controller.stat.TryGetStat(new StatKey(StatCategory.BossSkill1, Stat.Distance), out float distance))
            return false;

        string[] targetLayers = { "Player", "Minion", "Mercenary", "Tower", "Player_Ghost" };
        LayerMask mask = LayerMask.GetMask(targetLayers);
        Collider2D[] hits = Physics2D.OverlapCircleAll(controller.transform.position, distance, mask);

        UnitController selectedPlayer = null;
        float selectedPlayerDistanceSqr = -1f;
        UnitController selectedFallback = null;
        int selectedPriority = int.MinValue;
        float selectedFallbackDistanceSqr = -1f;

        foreach (Collider2D hit in hits)
        {
            if (!hit.TryGetComponent(out UnitController unit))
                continue;
            if (unit == controller || !unit.isAlive)
                continue;
            if (GetTeam(unit.tag) != Team.Player)
                continue;

            float distanceSqr = ((Vector2)unit.transform.position - (Vector2)controller.transform.position).sqrMagnitude;
            if (unit is PlayerController)
            {
                if (distanceSqr > selectedPlayerDistanceSqr)
                {
                    selectedPlayer = unit;
                    selectedPlayerDistanceSqr = distanceSqr;
                }
                continue;
            }

            int priority = unit.TargetingPriority;
            if (priority > selectedPriority || (priority == selectedPriority && distanceSqr > selectedFallbackDistanceSqr))
            {
                selectedFallback = unit;
                selectedPriority = priority;
                selectedFallbackDistanceSqr = distanceSqr;
            }
        }

        UnitController selectedTarget = selectedPlayer != null ? selectedPlayer : selectedFallback;
        if (selectedTarget == null)
            return false;

        target = selectedTarget.gameObject;
        controller.target = target;
        DashDirection = ((Vector2)selectedTarget.transform.position - (Vector2)controller.transform.position).normalized;
        if (DashDirection.sqrMagnitude <= 0.0001f)
            DashDirection = Vector2.right;

        return true;
    }

    int  StepToAttackIndex(Step step)
    {
        return (int)step / 3;
    }

    void SyncDashDirection(int attackIndex)
    {
        // charges[attackIndex]._direction = DashDirection; // 스킬피스 발동시 내부에서 알아서 계산하고 있음
        attacks[attackIndex].direction = DashDirection;
    }
}
