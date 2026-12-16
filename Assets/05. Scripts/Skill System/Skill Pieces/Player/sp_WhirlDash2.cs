using System;
using System.Collections;
using System.Collections.Generic;
using StatSystem;
using Unity.VisualScripting;
using UnityEngine;

public class sp_WhirlDash2 : SkillPiece
{
    PlayerController playerCtrl;
    Rigidbody2D rb;

    float dashSpeed;
    float dashDuration;
    public Vector2 dashDir;
    private GameObject dashEffectSprite;
    private GameObject slashEffectSprite;
    private GameObject hitEffect;
    private AudioClip dashSound;

    DragStateController.Handle dashDragHandle;
    float originalMass;
    int originalLayer;
    Coroutine dashRoutine;
    bool isExiting;

    Collider2D dashCollider;

    public sp_WhirlDash2(Skill skill, Collider2D _dashCollider, GameObject _dashEffectSprite, GameObject _slashEffectSprite, GameObject hitEffect, AudioClip dashSound) : base(skill)
    {
        playerCtrl = skill.controller as PlayerController;
        if (!playerCtrl)
            Debug.LogError("Playercontroller�� ã�� �� �����ϴ�.");

        dashCollider = _dashCollider;
        dashCollider.enabled = false;
        dashEffectSprite= _dashEffectSprite;
        slashEffectSprite= _slashEffectSprite;
        this.hitEffect = hitEffect;
        this.dashSound = dashSound;
    }

    public override void ActionEnter()
    {
        if (!playerCtrl.stat.TryGetStat(new StatKey(StatCategory.SkillW, Stat.Level), out int level))
        {
            Debug.LogError("[sp_WhirlDash2] Failed to get W skill level from player stats.");
            skill.TransitAction();
            return;
        }

        PlayerStatComponent playerStat = playerCtrl.stat as PlayerStatComponent;
        if (playerStat == null)
        {
            Debug.LogError("[sp_WhirlDash2] Failed to cast player stat component.");
            skill.TransitAction();
            return;
        }

        PlayerWSpec wSpec = playerStat.GetPlayerWSpecPayload(level);
        dashDuration = wSpec.duration;
        dashSpeed = dashDuration > 0f ? wSpec.distance / dashDuration : 0f;

        rb = skill.controller.rb;
        originalMass = rb.mass;
        originalLayer = skill.controller.gameObject.layer;
        isExiting = false;
        skill.controller.gameObject.layer = LayerMask.NameToLayer("Player_Ghost");
        dashCollider.enabled = true;
        dashRoutine = skill.StartCoroutine(Dash());
        skill.controller.anim.SetTrigger("SkillW");
        if (dashSound != null && AudioManager.Instance != null)
            AudioManager.Instance.Play(AudioChannel.SFX, dashSound,
                volume: 0.4f,

                startTime: 0.1f,
                followTarget: skill.controller.transform);

        float rotZ = Mathf.Atan2(dashDir.y,dashDir.x) * Mathf.Rad2Deg;
        dashEffectSprite.SetActive(true);
        dashEffectSprite.transform.rotation = Quaternion.Euler(0, 0, rotZ);
    }

    public override void ActionUpdate() { }

    // TriggerEnter �ϸ� ���� ������ �ִ°� ����
    public override void TriggerEnter(Collider2D other)
    {
        if (other.CompareTag("enemy"))
        {
            UnitController otherCtrl = other.gameObject.GetComponent<UnitController>();
            if (!playerCtrl.stat.TryGetStat<float>(new StatKey(StatCategory.SkillW, Stat.Damage), out float damage))
                Debug.LogError("[sp_WhirlDash2] Failed to get W damage stat from player.");
            if (!playerCtrl.stat.TryGetStat<float>(new StatKey(StatCategory.SpecialAbility, Stat.HealthDrainRate), out float drainRate))
                Debug.LogError("[sp_WhirlDash2] Failed to get drain rate stat from player.");
            if (!playerCtrl.stat.TryGetStat<float>(new StatKey(StatCategory.Economy, Stat.GoldBasedBonusDamageRate), out float goldBasedBonusDamageRate))
                Debug.LogError("[sp_WhirlDash2] Failed to get gold based bonus damage rate stat from player.");

            // 보유 골드 비례 추가 데미지 (렐릭 효과)
            damage += Managers.goldManager.Balance * goldBasedBonusDamageRate;

            otherCtrl.TakeDamage(damage, skill.controller);
            playerCtrl.health = Mathf.Min(playerCtrl.MaxHealth
                    , playerCtrl.health + drainRate * damage);
            GameObject.Instantiate(hitEffect, other.transform.position + 6f * Vector3.down, Quaternion.identity);
        }
    }

    public override void ActionExit()
    {
        if (isExiting)
            return;

        isExiting = true;
        StopDashRoutine();
        RestoreState();
        skill.TransitAction();
    }

    public override void ActionForceStop()
    {
        if (isExiting)
            return;

        isExiting = true;
        StopDashRoutine();
        RestoreState();
        skill.controller.anim.ResetTrigger("SkillW");
        skill.controller.anim.ResetTrigger("W_Slash");
    }

    private void StopDashRoutine()
    {
        if (dashRoutine == null)
            return;

        skill.StopCoroutine(dashRoutine);
        dashRoutine = null;
    }

    private void RestoreState()
    {
        rb.velocity = Vector2.zero;
        skill.controller.dragStateController?.Release(dashDragHandle);
        dashDragHandle = null;
        rb.mass = originalMass;
        dashCollider.enabled = false;
        dashEffectSprite.SetActive(false);
        slashEffectSprite.SetActive(false);
        skill.controller.gameObject.layer = originalLayer;
    }

    public IEnumerator Dash()
    {
        skill.controller.FlipSprites(dashDir.x > 0);
        dashDragHandle = skill.controller.dragStateController?.Acquire(DragStateController.State.Dash);
        rb.mass = 1000f;
        rb.velocity = dashDir * dashSpeed;
        yield return new WaitForSeconds(dashDuration);

        rb.velocity = Vector2.zero;
        skill.controller.dragStateController?.Release(dashDragHandle);
        dashDragHandle = null;
        rb.mass = originalMass;
        dashEffectSprite.SetActive(false);
        skill.controller.anim.SetTrigger("W_Slash");
        slashEffectSprite.SetActive(true);
        slashEffectSprite.GetComponent<SpriteRenderer>().flipX = dashDir.x < 0;

        yield return new WaitForSeconds(0.41f);

        dashRoutine = null;
        ActionExit();
    }
}
