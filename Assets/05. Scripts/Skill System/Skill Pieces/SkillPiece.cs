using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public abstract class SkillPiece
{
    protected Skill skill;

    public SkillPiece(Skill skill) { this.skill = skill; }

    public abstract void ActionEnter();

    public abstract void ActionUpdate();

    public virtual void ActionFixedUpdate() { }

    public virtual void ActionForceStop() { }

    public abstract void ActionExit();

    #region TriggerAndCollision
    public virtual void TriggerEnter(Collider2D other) { }
    public virtual void TriggerStay(Collider2D other) { }
    public virtual void TriggerExit(Collider2D other) { }
    public virtual void CollisionEnter(Collision2D collision) { }
    public virtual void CollisionStay(Collision2D collision) { }
    public virtual void CollisionExit(Collision2D collision) { }
    #endregion
}
