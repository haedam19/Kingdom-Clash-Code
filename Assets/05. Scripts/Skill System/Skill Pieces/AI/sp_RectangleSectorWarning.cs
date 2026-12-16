using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.RuleTile.TilingRuleOutput;

public class sp_RectangleSectorWarning : SkillPiece
{
    public Vector2 direction;
    float range;
    float width;
    float warningTime;
    float elapsedTime;

    GameObject drawerObj;
    SpriteRenderer renderer;

    public sp_RectangleSectorWarning(Skill skill, GameObject drawerObj, float range, float width, float time) : base(skill)
    {
        this.range = range;
        this.width = width;
        this.drawerObj = drawerObj;
        renderer = drawerObj.GetComponent<SpriteRenderer>();
        warningTime = time;
        elapsedTime = 0f;
    }

    public override void ActionEnter()
    {
        drawerObj.transform.localScale = new Vector3(range, width, 1);
        // direction 설정은 해당 스킬피스 지닌 스킬에서 수행
        float rotZ = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        drawerObj.transform.rotation = Quaternion.Euler(0, 0, rotZ);
        elapsedTime = 0f;
        renderer.enabled = true;
    }

    public override void ActionExit()
    {
        renderer.enabled = false;
        skill.TransitAction();
    }

    public override void ActionFixedUpdate()
    {

    }

    public override void ActionUpdate()
    {
        elapsedTime += Time.deltaTime;
        if (elapsedTime >= warningTime)
            ActionExit();
    }
}
