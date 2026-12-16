using System.Collections;
using UnityEngine;
using StatSystem;
public class sp_AIShootArrow : SkillPiece
{
    /* 필요하면 사용
    Rigidbody2D rigid;
    Collider2D colider
    */

    GameObject arrow;
    public Vector2 direction;
    float maxRange;
    float preDelay = 0.45f;

    public sp_AIShootArrow(Skill skill, float range, GameObject projectile) : base(skill)
    { 
        arrow = projectile;
        maxRange = range;
    }

    public override void ActionEnter()
    {
        skill.StartCoroutine(Shoot());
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

    IEnumerator Shoot()
    {
        yield return new WaitForSeconds(preDelay);

        Vector3 initPos = skill.transform.position + 3f * (Vector3)direction;
        skill.controller.stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Damage), out float damage);

        float rotZ = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        GameObject arrowInstance = Object.Instantiate(arrow, initPos, Quaternion.Euler(0, 0, rotZ));
        arrowInstance.GetComponent<EnemyArrow>().SetShootingInfo(skill.transform.position, direction, maxRange, damage);
        ActionExit();
    }
}
