using StatSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class sp_PlayerBasicAttack : SkillPiece
{
    CircleCollider2D attackCollider;
    Vector2 attackDirection;
    HashSet<GameObject> hitTargets = new HashSet<GameObject>();

    // Attack animation wait
    float waitingTime = 0.5f;
    float elapsedTime = 0f;
    // Sound sync delay
    float soundDelay = 0.1f;
    bool soundPlayed = false;

    GameObject vfxObj;
    SpriteRenderer vfxSp;
    AudioClip sfx;

    public sp_PlayerBasicAttack(Skill skill, CircleCollider2D attackCollider, GameObject vfxObj, AudioClip sfx) : base(skill)
    {
        this.attackCollider = attackCollider;
        this.vfxObj = vfxObj;
        this.vfxSp = vfxObj.GetComponent<SpriteRenderer>();
        this.sfx = sfx;
    }

    public override void ActionEnter()
    {
        // Initialize state
        skill.controller.inBasicAttak = true;
        elapsedTime = 0f;
        soundPlayed = false;
        hitTargets.Clear();

        // Adjust attack range
        if(!skill.controller.stat.TryGetStat<float>(new StatKey(StatCategory.BasicAttack, Stat.Range), out float range))
            Debug.LogError("[sp_PlayerBasicAttack] Failed to get range stat from controller.");
        range += 2.5f; // 플레이어가 이동하면서 공격하므로 공격 액션 중 플레이어 이동에 의해 범위 밖으로 나간 판정이 되지 않도록 보정
        Vector3 scale = attackCollider.transform.lossyScale;
        range /= Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), 0.1f);
        attackCollider.radius = range;
        attackCollider.enabled = true;

        // Activate and position the attack effect
        attackDirection = skill.target.transform.position - skill.transform.position;
        attackDirection.Normalize();
        vfxObj.SetActive(true);
        vfxObj.transform.position = skill.transform.position + Vector3.up + (Vector3)attackDirection * 6f;
        float rotZ = Mathf.Atan2(attackDirection.y, attackDirection.x) * Mathf.Rad2Deg;
        vfxSp.flipY = attackDirection.x < 0f;
        vfxObj.transform.rotation = Quaternion.Euler(0, 0, rotZ);

        // Play attack animation
        skill.controller.animManager.Attack();
        skill.controller.flipControlledBySkill = true;
        skill.controller.FlipSpritesBySkill(attackDirection.x > 0f);
    }

    public override void ActionUpdate()
    {
        elapsedTime += Time.deltaTime;
        if (elapsedTime > soundDelay && !soundPlayed)
        {
            soundPlayed = true;
            float randomPitch = Random.Range(1f, 1.1f);
            AudioManager.Instance.Play(AudioChannel.SFX, sfx,
                volume: 0.24f,
                pitch: randomPitch,
                followTarget: skill.controller.transform);
        }
        if (elapsedTime > waitingTime)
            ActionExit();
    }

    public override void ActionExit()
    {
        skill.controller.flipControlledBySkill = false;

        vfxObj.SetActive(false);
        attackCollider.enabled = false;
        skill.controller.inBasicAttak = false;
        skill.TransitAction();
    }

    public override void ActionForceStop()
    {
        ActionExit();
    }

    public override void TriggerEnter(Collider2D other)
    {
        if (other.gameObject != skill.target)
            return;

        if (!hitTargets.Add(other.gameObject))
            return; // 같은 대상 중복 타격 방지

        if (skill.controller is PlayerController player)
        {
            if (!player.stat.TryGetStat<float>(new StatKey(StatCategory.BasicAttack, Stat.Damage), out float damage))
                Debug.LogError("[sp_PlayerBasicAttack] Failed to get damage stat from player.");
            if (!player.stat.TryGetStat<float>(new StatKey(StatCategory.SpecialAbility, Stat.HealthDrainRate), out float drainRate))
                Debug.LogError("[sp_PlayerBasicAttack] Failed to get drain rate stat from player.");
            if (!player.stat.TryGetStat<float>(new StatKey(StatCategory.Economy, Stat.GoldBasedBonusDamageRate), out float goldBasedBonusDamageRate))
                Debug.LogError("[sp_PlayerBasicAttack] Failed to get gold based bonus damage rate stat from player.");

            // 보유 골드 비례 추가 데미지 (렐릭 효과)
            damage += Managers.goldManager.Balance * goldBasedBonusDamageRate;

            other.gameObject.GetComponent<UnitController>().TakeDamage(damage, skill.controller);
            player.health = Mathf.Min(player.MaxHealth, player.health + drainRate * damage);
        }
        else
            Debug.LogError("[sp_PlayerBasicAttack] PlayerBasicAttack must be triggered by PlayerController");
    }
}
