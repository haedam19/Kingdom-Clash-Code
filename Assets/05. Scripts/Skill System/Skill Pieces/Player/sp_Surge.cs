using StatSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class sp_Surge : SkillPiece
{
    const int SLOT_NUM = 2;

    struct AppliedStatModifier
    {
        public StatKey key;
        public int id;

        public AppliedStatModifier(StatKey key, int id)
        {
            this.key = key;
            this.id = id;
        }
    }

    PlayerController playerCtrl;
    GameObject effectUnder; // 플레이어 뒤쪽에서 재생되는 발동 이펙트
    GameObject effectOver; // 플레이어 앞쪽에서 재생되는 발동 이펙트
    AudioClip castSound;

    List<AppliedStatModifier> appliedStatModifiers = new List<AppliedStatModifier>();

    float duration;
    float elapsedTime;
    bool lockedOtherSkills;

    public sp_Surge(Skill skill, GameObject _effectUnder = null, GameObject _effectOver = null, AudioClip castSound = null) : base(skill)
    {
        playerCtrl = skill.controller as PlayerController;
        this.effectUnder = _effectUnder;
        this.effectOver = _effectOver;
        this.castSound = castSound;
    }

    public override void ActionEnter()
    {
        if (!playerCtrl.stat.TryGetStat(new StatKey(StatCategory.SkillQ, Stat.Level), out int level))
        {
            Debug.LogError("Failed to get Q skill level from player stats.");
            skill.TransitAction(); // action 조기 종료
            return;
        }

        PlayerStatComponent playerStat = playerCtrl.stat as PlayerStatComponent;
        if (playerStat == null)
        {
            Debug.LogError("Failed to cast player stat component for Q skill.");
            skill.TransitAction();
            return;
        }

        PlayerQSpec qSpec = playerStat.GetPlayerQSpecPayload(level);
        duration = qSpec.duration;

        playerCtrl.isQActivated = true;
        lockedOtherSkills = false;
        if (playerCtrl.Q_Exclusivity)
        {
            playerCtrl.skillManager.LockSkills();
            lockedOtherSkills = true;
        }

        if (qSpec.damageBonusRate != 0f)
        {
            StatKey damageKey = new StatKey(StatCategory.BasicAttack, Stat.Damage);
            int modifierId = playerCtrl.stat.ApplyStatModifier(damageKey, StatModifierOperation.Multiplicative, qSpec.damageBonusRate);
            appliedStatModifiers.Add(new AppliedStatModifier(damageKey, modifierId));
        }

        if (qSpec.moveSpeedBonusRate != 0f)
        {
            StatKey moveSpeedKey = new StatKey(StatCategory.BaseStat, Stat.MovementSpeed);
            int modifierId = playerCtrl.stat.ApplyStatModifier(moveSpeedKey, StatModifierOperation.Multiplicative, qSpec.moveSpeedBonusRate);
            appliedStatModifiers.Add(new AppliedStatModifier(moveSpeedKey, modifierId));
        }

        if (qSpec.attackSpeedBonusRate != 0f)
        {
            StatKey attackSpeedKey = new StatKey(StatCategory.BasicAttack, Stat.AttackSpeed);
            int modifierId = playerCtrl.stat.ApplyStatModifier(attackSpeedKey, StatModifierOperation.Multiplicative, qSpec.attackSpeedBonusRate);
            appliedStatModifiers.Add(new AppliedStatModifier(attackSpeedKey, modifierId));
        }

        elapsedTime = 0f;

        if (castSound != null && AudioManager.Instance != null)
            AudioManager.Instance.Play(AudioChannel.SFX, castSound,
                volume: 0.3f,

                followTarget: skill.controller.transform);

        if(effectUnder && effectOver)
        {
            effectUnder.SetActive(true);
            effectOver.SetActive(true);
        }
    }

    public override void ActionExit()
    {
        playerCtrl.isQActivated = false;
        if (lockedOtherSkills)
        {
            playerCtrl.skillManager.UnlockSkills();
            lockedOtherSkills = false;
        }
        
        for (int i = 0; i < appliedStatModifiers.Count; i++)
        {
            AppliedStatModifier modifier = appliedStatModifiers[i];
            playerCtrl.stat.RemoveStatModifier(modifier.key, modifier.id);
        }
        appliedStatModifiers.Clear();

        skill.manager.slots[SLOT_NUM].remainCoolDown = skill.manager.slots[SLOT_NUM].baseCoolDown;
        skill.TransitAction();
    }

    public override void ActionFixedUpdate()
    {

    }

    public override void ActionUpdate()
    {
        elapsedTime += Time.deltaTime;
        /*
        for(int i = 1; i < skill.manager.slots.Count; i++)
            skill.manager.slots[i].remainCoolDown = skill.manager.slots[i].baseCoolDown;    
        */
        if (elapsedTime >= duration)
            ActionExit();
    }

    public override void ActionForceStop()
    {
        Debug.Log("ForceStop");
        ActionExit();
    }

    /*
    public override void CollisionOccur(Collider2D other) { }
    */

    /*
    public override void TriggerOccur(Collision2D collision) { }
    */
}
