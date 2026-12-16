using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillPieceReference : SkillPiece
{
    /* 필요하면 사용
    Rigidbody2D rigid;
    Collider2D colider
    */

    /*
    스킬 피스에 필요한 변수 선언
    */

    public SkillPieceReference(Skill skill) : base(skill) { }

    public override void ActionEnter()
    {
        //rigid = skill.controller.rb; 리지드바디 사용하면 사용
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

    /*
    public override void CollisionOccur(Collider2D other) { }
    */

    /*
    public override void TriggerOccur(Collision2D collision) { }
    */
}
