using System;
using System.Collections;
using UnityEngine;
using StatSystem;

public class sp_Dash : SkillPiece
{
    Rigidbody2D rb;
    PlayerController playercontroller;
    Collider2D dashCollider;
    Animator anim;
    private AudioClip sound;

    // Related stats
    float dashDistance;
    float dashDuration;
    float dashSpeed; // derived from distance and duration

    // Runtime state & hyper parameters
    public bool hit;
    float elapsedTime;
    public Vector2 dashDir;
    DragStateController.Handle dashDragHandle;
    float originalMass;
    bool isExiting = false;
    Coroutine dashRoutine;
    Coroutine breakingRoutine;

    // Hyper parameters
    float minimumDashTime = 0.01f;

    public sp_Dash(Skill _skill, float _dashSpeed, float _dashDuration, 
        Collider2D _dashCollider, Animator anim = null, AudioClip sound = null) : base(_skill)
    {
        dashSpeed = _dashSpeed;
        dashDuration = _dashDuration;
        dashCollider = _dashCollider;
        dashCollider.enabled = false;
        this.anim = anim;
        this.sound = sound;
        playercontroller = _skill.controller as PlayerController;
        rb = skill.controller.rb;
    }

    public sp_Dash(Skill skill, Collider2D dashCollider, Animator anim = null, AudioClip sound = null) : base(skill)
    {
        this.dashCollider = dashCollider;
        this.dashCollider.enabled = false;
        this.anim = anim;
        this.sound = sound;
        playercontroller = skill.controller as PlayerController;
        rb = skill.controller.rb;
    }

    public override void ActionEnter()
    {
        if (breakingRoutine != null)
        {
            skill.StopCoroutine(breakingRoutine);
            breakingRoutine = null;
        }
        skill.controller.dragStateController?.Release(dashDragHandle);
        dashDragHandle = null;

        // Get stats
        playercontroller.stat.TryGetStat(new StatKey(StatCategory.DashAttack, Stat.Distance), out dashDistance);
        playercontroller.stat.TryGetStat(new StatKey(StatCategory.DashAttack, Stat.Duration), out dashDuration);
        dashSpeed = dashDuration > 0f ? dashDistance / dashDuration : 0f;

        // Initialize state
        skill.target = null;
        hit = false;
        isExiting = false;
        originalMass = rb.mass;
        dashCollider.enabled = true;
        elapsedTime = 0f;

        // Start action
        dashRoutine = skill.StartCoroutine(Dash());
        playercontroller.IsDashing = true;
    }

    public override void ActionUpdate()
    {
        elapsedTime += Time.deltaTime;

        if (hit && (elapsedTime >= minimumDashTime) && !isExiting)
        {
            StopDashRoutine();
            skill.isProceedable = true;
            ActionExit();
        }
    }

    public override void CollisionEnter(Collision2D collision)
    {
        if (!hit && collision.gameObject.CompareTag("enemy"))
        {
            skill.target = collision.gameObject;
            Rigidbody2D targetRb = skill.target.GetComponent<Rigidbody2D>();
            Vector2 pushDirection = (Vector2)(targetRb.transform.position - skill.transform.position).normalized + dashDir;
            pushDirection.Normalize();
            targetRb.velocity = pushDirection * 80f;
            
            hit = true;
        }
    }

    public override void ActionExit()
    {
        if (!isExiting)
        {
            isExiting = true;
            breakingRoutine = skill.StartCoroutine(Breaking());
            rb.mass = originalMass;
            dashCollider.enabled = false;
            skill.TransitAction();
            if (anim != null)
            {
                anim.SetTrigger("DashEnd");
                anim.gameObject.SetActive(false);
            }
        }
        playercontroller.IsDashing = false;
    }

    public override void ActionForceStop()
    {
        isExiting = true;
        StopDashRoutine();
        if (breakingRoutine != null)
        {
            skill.StopCoroutine(breakingRoutine);
            breakingRoutine = null;
        }

        rb.velocity = Vector2.zero;
        skill.controller.dragStateController?.Release(dashDragHandle);
        dashDragHandle = null;
        rb.mass = originalMass;
        dashCollider.enabled = false;
        skill.controller.animManager.StopDash();
        if (anim != null)
        {
            anim.SetTrigger("DashEnd");
            anim.gameObject.SetActive(false);
        }
        playercontroller.IsDashing = false;
        skill.isProceedable = false;
    }

    private void StopDashRoutine()
    {
        if (dashRoutine == null)
            return;

        skill.StopCoroutine(dashRoutine);
        dashRoutine = null;
    }

    public IEnumerator Dash()
    {
        if (sound != null && AudioManager.Instance != null)
            AudioManager.Instance.Play(AudioChannel.SFX, sound,
                volume: 0.2f,
                startTime: 0.03f,
                followTarget: skill.controller.transform);

        dashDragHandle = skill.controller.dragStateController?.Acquire(DragStateController.State.Dash);
        rb.mass = 1000f;
        rb.velocity = dashDir * dashSpeed;
        skill.controller.animManager.Dash();
        skill.controller.FlipSprites(dashDir.x > 0);
        yield return new WaitForSeconds(dashDuration);
        if (!isExiting)
        {
            dashRoutine = null;
            skill.isProceedable = false;
            ActionExit();
        }
    }

    IEnumerator Breaking()
    {
        skill.controller.animManager.StopDash();
        skill.controller.dragStateController?.UpdateRequest(dashDragHandle, DragStateController.State.Braking);
        yield return new WaitForSeconds(0.5f);
        skill.controller.dragStateController?.Release(dashDragHandle);
        dashDragHandle = null;
        breakingRoutine = null;
    }
}
