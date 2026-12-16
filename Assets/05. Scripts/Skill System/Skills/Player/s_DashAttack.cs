using System.Collections;
using System.Collections.Generic;
using TMPro.Examples;
using UnityEngine;

public class s_DashAttack : Skill
{
    public Vector2 dashDir;

    [SerializeField] Collider2D dashCollider;
    [SerializeField] Collider2D sweepCollider;
    [SerializeField] float halfDegree = 90.0f;
    [SerializeField] GameObject dashEffectObj;
    Animator dashEffectAnim;

    // Attack Animation related components
    [SerializeField] Animator playerAnim;
    [SerializeField] SPUM_SpriteList spriteList;
    [SerializeField] GameObject attackEffectObj;
    [SerializeField] AudioClip dashSound;
    [SerializeField] AudioClip sweepSound;

    sp_Dash _sp_Dash;
    sp_Wait _sp_Wait;
    sp_CircularSectorAttack _sp_CircularSectorAttack;


    protected override void Awake()
    {
        base.Awake();
        dashEffectAnim = dashEffectObj.GetComponent<Animator>();
        _sp_Dash = new sp_Dash(this, dashCollider, dashEffectAnim, dashSound);
        _sp_Wait = new sp_Wait(this, 0.1f);
        _sp_CircularSectorAttack = new sp_CircularSectorAttack(this, sweepCollider, halfDegree, false, playerAnim, attackEffectObj, spriteList, sweepSound);
        needSkillLock = true;
        needControlLock = true;
        dashEffectObj.SetActive(false);
        attackEffectObj.SetActive(false);
    }

    // Update is called once per frame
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
                currentAction = _sp_CircularSectorAttack;
                _sp_CircularSectorAttack._direction = ((Vector2)(target.transform.position - transform.position)).normalized;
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

    public override void TerminateSkill()
    {
        base.TerminateSkill();
        controller.animManager.Idle();
    }
}
