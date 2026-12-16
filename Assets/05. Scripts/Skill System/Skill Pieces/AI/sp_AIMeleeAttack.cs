using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class sp_AIMeleeAttack : SkillPiece
{
    Collider2D attackCollider;
    float duration = 0.3f;
    float elapsedTime;

    public sp_AIMeleeAttack(Skill skill, Collider2D attackCollider): base(skill)
    {
        this.attackCollider = attackCollider;
        this.attackCollider.enabled = false;
    }

    public override void ActionEnter()
    {
        attackCollider.enabled = true;
        elapsedTime = 0f;
    }

    public override void ActionUpdate()
    {
        elapsedTime += Time.deltaTime;
        if (elapsedTime >= duration)
            ActionExit();
    }

    public override void ActionExit()
    {
        skill.TransitAction();
    }
}
