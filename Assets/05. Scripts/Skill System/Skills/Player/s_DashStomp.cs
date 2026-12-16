using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class s_DashStomp: Skill
{
    public Vector2 dashDir;

    [SerializeField]
    public Collider2D dashCollider;
    [SerializeField]
    public Collider2D circularAttackCollider;
    [SerializeField] GameObject dashEffectObj;
    [SerializeField] AudioClip dashSound;
    [SerializeField] AudioClip jumpSound;
    [SerializeField] AudioClip landingSound;
    Animator dashEffectAnim;

    sp_Dash _sp_Dash;
    sp_Wait _sp_Wait;
    sp_Stomp _sp_Stomp;

    protected override void Awake()
    {
        base.Awake();
        dashEffectAnim = dashEffectObj.GetComponent<Animator>();
        _sp_Dash = new sp_Dash(this, dashCollider, dashEffectAnim, dashSound);
        _sp_Wait = new sp_Wait(this, 0.1f);
        _sp_Stomp = new sp_Stomp(this, circularAttackCollider, jumpSound, landingSound);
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
                currentAction = _sp_Wait;
                currentAction.ActionEnter();
                break;
            case 1:
                currentActionIndex += 1;
                currentAction = _sp_Stomp;
                currentAction.ActionEnter();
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
        float rotZ = Mathf.Atan2(dashDir.y, dashDir.x) * Mathf.Rad2Deg;
        dashEffectObj.transform.rotation = Quaternion.Euler(0, 0, rotZ);
        dashEffectObj.SetActive(true);
        dashEffectAnim.SetTrigger("DashStart");
        currentAction = _sp_Dash;
        currentActionIndex = 0;
    }

    public void SetStompFlag(bool value) { _sp_Stomp.stompFlag = value; }

    public override void TerminateSkill()
    {
        base.TerminateSkill();
        controller.animManager.Idle();
    }
}
