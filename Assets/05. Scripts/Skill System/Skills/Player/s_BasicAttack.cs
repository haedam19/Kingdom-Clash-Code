using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class s_BasicAttack : Skill
{
    public float Range
    {
        get
        {
            CircleCollider2D col = attackCollider as CircleCollider2D;
            Debug.Log(col.radius);
            return col.radius;
        }
        set
        {
            CircleCollider2D col = attackCollider as CircleCollider2D;
            col.radius = value;
        }
    }
    public float angle;
    sp_PlayerBasicAttack _sp_BasicAttack;

    [SerializeField] AudioClip attackSound;
    [SerializeField] GameObject attackEffectObj;
    [SerializeField] Collider2D attackCollider;
    [SerializeField] SPUM_SpriteList spriteList;

    protected override void Awake()
    {
        base.Awake();
        audioSrc = GetComponent<AudioSource>();
        attackCollider.enabled = false;
        _sp_BasicAttack = new sp_PlayerBasicAttack(this, attackCollider as CircleCollider2D, attackEffectObj, attackSound);
        needSkillLock  = false;
        needControlLock = false;
        attackEffectObj.SetActive(false);
    }

    protected override void Update()
    {
        base.Update();
    }

    public override void TransitAction()
    {
        TerminateSkill();
    }

    public override void InitializeSkill()
    {
        target = controller.target;
        currentAction = _sp_BasicAttack;
        currentActionIndex = 0;
    }

    public void SetRange(float r)
    {
        CircleCollider2D col = attackCollider as CircleCollider2D;
        col.radius = r;
    }
}
