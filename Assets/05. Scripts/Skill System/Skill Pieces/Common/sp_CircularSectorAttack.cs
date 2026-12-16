using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using StatSystem;

/// <summary>
/// <para>
/// ��ä�� ������ ���� ������ ���մϴ�.
/// </para>
/// (��� ����: Player, Minion, Enemy)
/// </summary>
public class sp_CircularSectorAttack : SkillPiece
{
    Vector2 colliderCenterPosition;
    public float offsetDistance = 0.0f;
    public Vector2 _direction;
    float halfOfAttackDegree;
    public float pre_delay = 0.2f;
    public float post_delay = 0.1f;
    float proportionalDamage = 0f;
    bool bUseHPBasedDamage = false;

    HashSet<UnitController> HitControllers = new HashSet<UnitController>();

    //���۷��� ����
    Collider2D sweepCollider;
    Animator anim;
    GameObject effect;
    SPUM_SpriteList spriteList;
    AudioClip sound;


    public sp_CircularSectorAttack(Skill skill, Collider2D _sweepCollider, float _sweepHalfDegree) : base(skill)
    {
        sweepCollider = _sweepCollider;
        sweepCollider.offset = -_direction*offsetDistance;
        sweepCollider.enabled = false;
        colliderCenterPosition = new (skill.controller.transform.position.x - (_direction * offsetDistance).x , skill.controller.transform.position.y - (_direction * offsetDistance).y);
        halfOfAttackDegree = _sweepHalfDegree;
        proportionalDamage = 0f;
    }

    public sp_CircularSectorAttack(Skill skill, Collider2D _sweepCollider, float _sweepHalfDegree, float proportional) : base(skill)
    {
        sweepCollider = _sweepCollider;
        sweepCollider.offset = -_direction * offsetDistance;
        sweepCollider.enabled = false;
        colliderCenterPosition = new(skill.controller.transform.position.x - (_direction * offsetDistance).x, skill.controller.transform.position.y - (_direction * offsetDistance).y);
        halfOfAttackDegree = _sweepHalfDegree;
        proportionalDamage = proportional;
    }

    public sp_CircularSectorAttack(Skill skill, Collider2D _sweepCollider, float _sweepHalfDegree, bool useHPBasedDamage = false,
        Animator anim = null, GameObject effect = null, SPUM_SpriteList sp = null, AudioClip sound = null) : base(skill)
    {
        sweepCollider = _sweepCollider;
        sweepCollider.offset = -_direction * offsetDistance;
        sweepCollider.enabled = false;
        colliderCenterPosition = new(skill.controller.transform.position.x - (_direction * offsetDistance).x, skill.controller.transform.position.y - (_direction * offsetDistance).y);
        halfOfAttackDegree = _sweepHalfDegree;
        bUseHPBasedDamage = useHPBasedDamage;
        this.anim = anim;
        this.effect = effect;
        spriteList = sp;
        this.sound = sound;
    }

    public override void ActionEnter()
    {
        skill.StartCoroutine(StartSweep());
    }

    public override void ActionExit()
    {
        skill.TransitAction();
    }

    public override void ActionUpdate()
    {
        
    }

    private IEnumerator StartSweep()
    {
        yield return new WaitForSeconds(pre_delay);
        if (spriteList != null)
        {
            anim.SetTrigger("DashAtt");
            effect.SetActive(true);
            float rotZ = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            effect.transform.rotation = Quaternion.Euler(0, 0, rotZ);
        }
        if (sound != null && AudioManager.Instance != null)
            AudioManager.Instance.Play(AudioChannel.SFX, sound,
                volume: 0.3f,

                followTarget: skill.controller.transform);
        sweepCollider.enabled = true;

        yield return new WaitForSeconds(0.2f);

        PlayerController playerCtrl = skill.controller as PlayerController;
        StatCategory damageCategory = skill.controller.type == UnitController.UnitType.Player
            ? StatCategory.DashAttack
            : StatCategory.BasicAttack;
        Stat damageStat = bUseHPBasedDamage ? Stat.TargetMaxHPBasedDamage : Stat.Damage;
        float damageValue = 0f;

        if (skill.controller.stat == null || !skill.controller.stat.TryGetStat(new StatKey(damageCategory, damageStat), out damageValue))
        {
            Debug.LogError($"[sp_CircularSectorAttack] Failed to get damage stat {damageCategory}/{damageStat} from {skill.controller.name}");
            damageValue = 0f;
        }

        float goldBasedAdditionalDamage = 0f;
        if (playerCtrl != null)
        {
            skill.controller.stat.TryGetStat(new StatKey(StatCategory.Economy, Stat.GoldBasedBonusDamageRate), out float goldBasedAdditionalDamageRate);
            goldBasedAdditionalDamage = Managers.goldManager.Balance * goldBasedAdditionalDamageRate;
        }

        float totalDamage = 0f;
        foreach (UnitController hit in HitControllers)
        {   
            if (hit != null)
            {
                float damage = bUseHPBasedDamage ? damageValue * hit.MaxHealth : damageValue;
                damage += goldBasedAdditionalDamage;
                hit.TakeDamage(damage, skill.controller);
                totalDamage += damage;
            }   
        }

        if (playerCtrl != null)
        {
            skill.controller.stat.TryGetStat(new StatKey(StatCategory.SpecialAbility, Stat.HealthDrainRate), out float drainRate);
            playerCtrl.health = Mathf.Min(playerCtrl.MaxHealth
                    , playerCtrl.health + drainRate * totalDamage);
        }
            
        HitControllers.Clear();
        sweepCollider.enabled = false;
        yield return new WaitForSeconds(post_delay);
        if (spriteList != null)
        {
            anim.SetTrigger("DashAttEnd");
            effect.SetActive(false);
        }
        ActionExit();
    }
    public override void TriggerEnter(Collider2D other)
    {
        Skill.Team otherTeam = Skill.GetTeam(other.tag);
        if (otherTeam == Skill.Team.Unknown)
            return;

        UnitController otherController = other.GetComponent<UnitController>();
        if (!otherController)
            return;

        if (skill.team != otherTeam)
        {
            Vector2 otherDirection = other.transform.position - skill.controller.transform.position;
            otherDirection.Normalize();

            float angle = Vector2.Angle(_direction, otherDirection);
            float distance = Vector2.Distance(colliderCenterPosition, other.transform.position);

            if (angle <= halfOfAttackDegree && distance >= offsetDistance)
            {
                HitControllers.Add(otherController);
            }
        }
    }
}

