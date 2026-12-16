using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class sp_Stomp : SkillPiece
{
    PlayerController playerCtrl;

    float mainTargetDamageRate;
    float stunDuration;
    float pre_delay;
    float post_delay;
    HashSet<UnitController> HitControllers = new HashSet<UnitController>();

    public bool stompFlag = false;

    Collider2D stompCollider;
    CameraFollow camera;
    AudioClip jumpSound;
    AudioClip landingSound;


    public sp_Stomp(Skill skill, Collider2D _attackCollider, AudioClip jumpSound, AudioClip landingSound) : base(skill)
    {
        playerCtrl = skill.controller as PlayerController;
        if (!playerCtrl)
            Debug.LogError("Playercontroller를 찾을 수 없습니다.");

        stompCollider = _attackCollider;
        stompCollider.enabled = false;
        camera = GameObject.Find("Main Camera").GetComponent<CameraFollow>();
        this.jumpSound = jumpSound;
        this.landingSound = landingSound;
    }

    public override void ActionEnter()
    {
        if (!playerCtrl.stat.TryGetStat(new StatSystem.StatKey(StatSystem.StatCategory.SkillE, StatSystem.Stat.Level), out int level))
        {
            Debug.LogError("[sp_Stomp] Failed to get E skill level from player stats.");
            skill.TransitAction();
            return;
        }

        PlayerStatComponent playerStat = playerCtrl.stat as PlayerStatComponent;
        if (playerStat == null)
        {
            Debug.LogError("[sp_Stomp] Failed to cast player stat component.");
            skill.TransitAction();
            return;
        }

        StatSystem.PlayerESpec eSpec = playerStat.GetPlayerESpecPayload(level);
        mainTargetDamageRate = eSpec.mainTargetDamageRate;
        stunDuration = eSpec.stunTime;
        skill.StartCoroutine(StartAttack());
    }

    public override void ActionExit()
    {

        skill.TransitAction();
    }

    public override void ActionFixedUpdate()
    {

    }

    public override void ActionUpdate()
    {

    }

    public IEnumerator StartAttack()
    {
        skill.controller.SetInvincibility(true); // 도약부터 착지까지는 무적

        skill.controller.anim.SetTrigger("SkillE");
        if (jumpSound != null && AudioManager.Instance != null)
            AudioManager.Instance.Play(AudioChannel.SFX, jumpSound,
                volume: 0.3f,

                followTarget: skill.controller.transform);
        while (!stompFlag)
            yield return null;

        if (landingSound != null && AudioManager.Instance != null)
            AudioManager.Instance.Play(AudioChannel.SFX, landingSound,
                volume: 0.3f,

                startTime: 0.1f,
                followTarget: skill.controller.transform);
        if (skill.target)
            skill.controller.transform.position = skill.target.transform.position;
        camera.StartShake();
        stompFlag = false;
        stompCollider.enabled = true;

        yield return new WaitForSeconds(0.3f);

        if (!playerCtrl.stat.TryGetStat<float>(new StatSystem.StatKey(StatSystem.StatCategory.SkillE, StatSystem.Stat.Damage), out float dmg))
            Debug.LogError("[sp_Stomp] Failed to get E damage stat from player.");
        if (!playerCtrl.stat.TryGetStat<float>(new StatSystem.StatKey(StatSystem.StatCategory.SpecialAbility, StatSystem.Stat.HealthDrainRate), out float drainRate))
            Debug.LogError("[sp_Stomp] Failed to get drain rate stat from player.");
        if (!playerCtrl.stat.TryGetStat<float>(new StatSystem.StatKey(StatSystem.StatCategory.Economy, StatSystem.Stat.GoldBasedBonusDamageRate), out float goldBasedBonusDamageRate))
            Debug.LogError("[sp_Stomp] Failed to get gold based bonus damage rate stat from player.");

        // 보유 골드 비례 추가 데미지 (렐릭 효과)
        float goldBasedBonusDamage = Managers.goldManager.Balance * goldBasedBonusDamageRate;

        float totalDamage = 0f;
        foreach (UnitController hitController in HitControllers)
        {
            if (hitController != null)
            {
                float damage = hitController.gameObject == skill.target ? dmg * mainTargetDamageRate : dmg;
                damage += goldBasedBonusDamage;
                hitController.TakeDamage(damage, skill.controller);
                totalDamage += damage;
                hitController.Stun(stunDuration);
            }

        }
        if (playerCtrl != null)
        {
            playerCtrl.health = Mathf.Min(playerCtrl.MaxHealth
                    , playerCtrl.health + drainRate * totalDamage);
        }
        HitControllers.Clear();

        stompCollider.enabled = false;
        yield return new WaitForSeconds(post_delay);
        skill.controller.SetInvincibility(false); // 무적 해제

        ActionExit();

    }

    public override void TriggerEnter(Collider2D other)
    {
        if (other.gameObject.CompareTag("enemy"))
        {
            UnitController hitController = other.GetComponent<UnitController>();
            if (hitController != null)
                HitControllers.Add(hitController);
        }
    }
}


