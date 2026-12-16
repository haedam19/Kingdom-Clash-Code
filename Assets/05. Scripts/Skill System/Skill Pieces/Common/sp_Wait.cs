using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class sp_Wait : SkillPiece
{
    bool randomized;
    
    public float duration;
    float minTime;
    float maxTime;
    float elapsedTime;

    public sp_Wait(Skill skill, float time): base(skill)
    {
        randomized = false;
        duration = time;
    }

    public sp_Wait(Skill skill, float minTime, float maxTime): base(skill)
    {
        randomized = true;
        this.minTime = minTime;
        this.maxTime = maxTime;

        float rangeLength = maxTime - minTime;
        if (rangeLength > 1f)
            Debug.LogWarning(string.Format("The Range of randomized waiting time seems to be a bit long.({0})", rangeLength));
    }
    
    public override void ActionEnter()
    {
        elapsedTime = 0f;
        if(randomized)
            duration = Random.Range(minTime, maxTime);
    }

    public override void ActionUpdate()
    {
        elapsedTime += Time.deltaTime;
        if (elapsedTime >= duration)
            ActionExit();
    }

    public override void ActionFixedUpdate() { }

    public override void ActionExit()
    {
        skill.TransitAction();
    }
}
