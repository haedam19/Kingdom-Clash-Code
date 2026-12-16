using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class s_BossBladeHail : Skill
{
    // 스킬에 필요한 변수 선언
    [SerializeField] GameObject swordPrefab;
    Transform pivot;
    Vector2 direction;
    [SerializeField] float shootDist;

    // 스킬 피스 선언
    sp_BossBladeHail _sp_BossBladeHail;

    protected override void Awake()
    {
        base.Awake();
        pivot = controller.transform.Find("BladePivot");
        _sp_BossBladeHail = new sp_BossBladeHail(this, pivot, swordPrefab, shootDist);
        needControlLock = true;
        needSkillLock = true;
        pivot.SetParent(null);
        pivot.transform.localScale = Vector3.one;
    }

    protected override void Update()
    {
        base.Update();
        pivot.position = transform.position + Vector3.up * 2f;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
    }

    public override void TransitAction()
    {
        switch (currentActionIndex)
        {
            case 0:
                TerminateSkill();
                break;
        }
    }

    public override void InitializeSkill()
    {
        target = controller.target;
        direction = target.transform.position - pivot.position;
        direction.Normalize();
        _sp_BossBladeHail.SetDirection(direction);

        //currentAction = ; 초기 스킬피스 지정
        currentAction = _sp_BossBladeHail;
        currentActionIndex = 0;
    }
}
