using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BladeHailTrigger : MonoBehaviour
{
    public UnitController controller;
    public SkillManager skillMgr;

    void Update()
    {
        if (!controller.gameObject.activeSelf)
            return;

        if (skillMgr.isSkillReady(1) && controller.target)
        {
            skillMgr.UseSkill(1);
        }
    }
}
