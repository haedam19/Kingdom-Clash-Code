using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class s_WhirlWind : Skill
{
    public Vector2 dashDir;

    private Animator animator;

    [SerializeField]
    public Collider2D dashCollider;

    [SerializeField]
    GameObject dashEffectSprite;
    [SerializeField]
    GameObject slashEffectSprite;
    [SerializeField]
    GameObject hitEffect;
    [SerializeField] AudioClip dashSound;

    sp_WhirlDash2 _sp_WhirlDash;

    protected override void Awake()
    {
        base.Awake();
        _sp_WhirlDash = new sp_WhirlDash2(this, dashCollider, dashEffectSprite, slashEffectSprite, hitEffect, dashSound);
        needSkillLock = true;
        needControlLock = true;
        animator = controller.anim;
        dashEffectSprite.SetActive(false);
        slashEffectSprite.SetActive(false);
    }

    public void ActivateOnTrigger()
    {
        if (animator != null)
        {
            //animator.SetTrigger("On"); // "On" 트리거 설정
        }
    }

    protected override void Update()
    {
        ActivateOnTrigger();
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
        TerminateSkill();
    }

    public override void InitializeSkill()
    {
        dashDir = controller.dashDirection;
        _sp_WhirlDash.dashDir = dashDir;
        currentAction = _sp_WhirlDash;
        currentActionIndex = 0;
    }

    public override void TerminateSkill()
    {
        base.TerminateSkill();
        controller.animManager.Idle();
    }
}
