using UnityEngine;

/// <summary>
/// 원거리 AI 유닛의 기본적인 원거리 공격입니다.
/// </summary>
public class s_AIRangedAttack : Skill
{
    [SerializeField]
    float maxRange;
    [SerializeField]
    float width;
    [SerializeField]
    GameObject drawerObj;
    Vector2 direction;
    CircleCollider2D col; // 콜라이더 필요 없지만 사거리 계산을 위해 사용
    public GameObject projectilePrefab;
    
    sp_Wait _sp_Wait;
    sp_AIShootArrow _sp_AIShootArrow;

    protected override void Awake()
    {
        base.Awake();
        drawerObj = transform.parent.parent.Find("TrajectorySector").gameObject;
        _sp_Wait = new sp_Wait(this, 0.05f, 0.10f);
        _sp_AIShootArrow = new sp_AIShootArrow(this, maxRange, projectilePrefab);
        col = GetComponent<CircleCollider2D>();
        col.enabled = false;
        
        needControlLock = true;
        needSkillLock = true;
    }

    protected override void Update()
    {
        base.Update(); //액션 업데이트 및 쿨타임 관리
        //내용 구현
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        //내용 구현
    }

    public override void TransitAction()
    {
        switch (currentActionIndex)
        {
            case 0:
                currentActionIndex += 1;
                currentAction = _sp_AIShootArrow;
                currentAction.ActionEnter();
                controller.animManager.Attack();
                break;
            case 1:
                // post delay
                currentActionIndex += 1;
                currentAction = _sp_Wait;
                currentAction.ActionEnter();
                controller.animManager.Idle();
                break;
            case 2:
                TerminateSkill();
                break;
        }
    }

    public override void InitializeSkill()
    {
        // Setting Direction
        target = controller.target;
        direction = target.transform.position - transform.position;
        direction.Normalize();
        _sp_AIShootArrow.direction = direction;

        currentAction = _sp_Wait;
        currentActionIndex = 0;
        controller.animManager.Idle();
    }
}
