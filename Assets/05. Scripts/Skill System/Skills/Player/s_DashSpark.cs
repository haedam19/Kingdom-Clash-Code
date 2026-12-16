using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class s_DashSpark : Skill
{
    public float dashSpeed = 30f;
    public float dashDuration = 0.2f;
    public Vector2 dashDir;
    public int conductingCount = 5;
    public float conductingRange = 2;
    public int searchingCount = 2;

    [SerializeField]
    private Collider2D dashCollider;
    [SerializeField]
    private GameObject effectSprite;

    sp_Dash _sp_Dash;
    sp_Wait _sp_Wait;
    sp_ConductingSpark _sp_ConductingSpark;



    protected override void Awake()
    {
        base.Awake();
        _sp_Dash = new sp_Dash(this, dashCollider);
        _sp_Wait = new sp_Wait(this, 0.1f);
        _sp_ConductingSpark = new sp_ConductingSpark(this,effectSprite,conductingCount,conductingRange);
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
                if (isProceedable)
                {
                    currentActionIndex += 1;
                    currentAction = _sp_Wait;
                    currentAction.ActionEnter();
                }
                else
                {
                    TerminateSkill();
                }
                break;
            case 1:
                currentActionIndex += 1;
                currentAction = _sp_ConductingSpark;
                currentAction.ActionEnter();
                ReleaseLock();
                break;
            case 2:
                TerminateSkill();
                break;
        }
    }

    public override void InitializeSkill()
    {
        dashDir = controller.dashDirection;
        _sp_Dash.dashDir = dashDir;
        currentAction = _sp_Dash;
        currentActionIndex = 0;
    }
}
