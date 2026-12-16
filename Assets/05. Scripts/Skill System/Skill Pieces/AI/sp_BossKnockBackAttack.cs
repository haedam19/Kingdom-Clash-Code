using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using StatSystem;

/// <summary>
/// <para>
/// ��ä�� ������ ���� ������ ���ϰ� �о���ϴ�.
/// </para>
/// (���� ����)
/// </summary>
public class sp_BossKnockBackAttack : SkillPiece
{
    Vector2 colliderCenterPosition;
    public float offsetDistance = 0.0f;
    public Vector2 _direction;
    float halfOfAttackDegree;
    float pre_delay = 0.01f;
    float post_delay = 0.1f;

    List<UnitController> HitControllers = new List<UnitController>();

    //���۷��� ����
    Collider2D sweepCollider;
    Animator anim;
    GameObject effect;
    SPUM_SpriteList spriteList;
    AudioSource sound;

    s_BossAttack1 m_s_BossAttack1;


    public sp_BossKnockBackAttack(Skill skill, Collider2D _sweepCollider, float _sweepHalfDegree) : base(skill)
    {
        sweepCollider = _sweepCollider;
        sweepCollider.offset = -_direction * offsetDistance;
        sweepCollider.enabled = false;
        colliderCenterPosition = new(skill.controller.transform.position.x - (_direction * offsetDistance).x, skill.controller.transform.position.y - (_direction * offsetDistance).y);
        halfOfAttackDegree = _sweepHalfDegree;
        m_s_BossAttack1 = skill as s_BossAttack1;
        if (m_s_BossAttack1 == null)
            Debug.LogError("sp_BossKnockBackAttack�� s_BossAttack1�� ���� �� �ֽ��ϴ�.");
    }

    public sp_BossKnockBackAttack(Skill skill, Collider2D _sweepCollider, float _sweepHalfDegree, Animator anim, GameObject effect, SPUM_SpriteList sp, AudioSource sound) : base(skill)
    {
        sweepCollider = _sweepCollider;
        sweepCollider.offset = -_direction * offsetDistance;
        sweepCollider.enabled = false;
        colliderCenterPosition = new(skill.controller.transform.position.x - (_direction * offsetDistance).x, skill.controller.transform.position.y - (_direction * offsetDistance).y);
        halfOfAttackDegree = _sweepHalfDegree;
        this.anim = anim;
        this.effect = effect;
        spriteList = sp;
        this.sound = sound;
        if (m_s_BossAttack1 == null)
            Debug.LogError("sp_BossKnockBackAttack�� s_BossAttack1�� ���� �� �ֽ��ϴ�.");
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
        if (sound != null)
            sound.Play();
        sweepCollider.enabled = true;

        yield return new WaitForSeconds(0.2f);

        skill.controller.stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Damage), out float damage);

        foreach (UnitController hit in HitControllers)
        {
            if (hit != null)
            {
                hit.TakeDamage(damage);
                Vector2 dir = (hit.transform.position - skill.transform.position).normalized;
                hit.StartCoroutine(hit.KnockBack(dir, 20f, 0.25f));
            }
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
