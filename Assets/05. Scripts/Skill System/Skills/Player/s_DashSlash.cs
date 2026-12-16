using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class s_DashSlash : Skill
{
    [SerializeField]
    private GameObject bulletPrefab;

    [SerializeField]
    public float dashSpeed = 30f;
    [SerializeField]
    public float dashDuration = 0.2f;
    private Vector2 dashDir;

    [SerializeField] private int bulletCount = 1;
    [SerializeField] private int shootCount;
    [SerializeField] private float shootInterval = 0.25f;
    [SerializeField] private float bulletLifeTime = 0.67f;
    [SerializeField] private float bulletSpeed = 45f;

    [SerializeField]
    private Collider2D dashCollider;
    [SerializeField] GameObject dashEffectObj;
    [SerializeField] private AudioClip dashSound;
    [SerializeField] private AudioClip slashSound;
    Animator dashEffectAnim;

    private sp_Dash _sp_Dash;
    private sp_Wait _sp_Wait;
    private sp_ShootSlashes _sp_ShootSlashes;

    protected override void Awake()
    {
        base.Awake();
        dashEffectAnim = dashEffectObj.GetComponent<Animator>();
        _sp_Dash = new sp_Dash(this, dashSpeed, dashDuration, dashCollider, dashEffectAnim, dashSound);
        _sp_Wait = new sp_Wait(this, 0.1f);
        _sp_ShootSlashes = new sp_ShootSlashes(this,bulletPrefab,target,shootCount,bulletCount,shootInterval,bulletLifeTime,bulletSpeed,slashSound);
        needSkillLock = true;
        needControlLock = true;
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
        base.TransitAction();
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
                currentAction = _sp_ShootSlashes;
                ReleaseControlLock();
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

    public override void ForceStopSkill()
    {
        // 대시가 끝난 뒤에도 감속 코루틴이 남아 있을 수 있어 모든 단계에서 정리한다.
        if (currentAction != _sp_Dash)
            _sp_Dash.ActionForceStop();

        base.ForceStopSkill();
    }
}

