using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class sp_BossBladeHail : SkillPiece
{
    /* 필요하면 사용
    Rigidbody2D rigid;
    Collider2D colider
    */

    Transform m_pivot;
    Transform m_root;
    GameObject swordPrefab;
    public float range;
    public int ammo;

    public sp_BossBladeHail(Skill skill, Transform pivot, GameObject sword, float range) : base(skill)
    {
        m_pivot = pivot;
        m_root = pivot.Find("Root");
        swordPrefab = sword;
        this.range = range;
    }

    public override void ActionEnter()
    {
        ammo = 4;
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
        // 각 칼날이 발사되면 ammo가 차감됨
        if(ammo == 0)
            ActionExit();
    }

    /// <summary> s_BossBladeHail에서 스킬 시전 방향을 설정할 수 있게끔 합니다. </summary>
    public void SetDirection(Vector2 dir)
    {
        float rotZ = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        m_pivot.rotation = Quaternion.Euler(0f, 0f, rotZ + 180f);
    }

    IEnumerator Shoot()
    {
        GameObject instance;
        for (int i = 0; i < 4; i++)
        {
            float x = i % 3 == 0 ? 0f : 3f;
            float y = 6f - 4f * i;
            Vector3 localPos = new Vector3(x, y, 0f);

            instance = GameObject.Instantiate(swordPrefab, m_root, false);
            BossBlade blade = instance.GetComponent<BossBlade>();
            instance.transform.localPosition = localPos;
            blade.origin = localPos;
            instance.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            blade.master = this;
            blade.range = range;
            // TODO: Boss3 컨트롤러와 데이터 구현 후 하드코딩된 blade 데미지 값 참조 방식으로 수정

            yield return new WaitForSeconds(0.2f);
        }
    }
}
