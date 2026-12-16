using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class sp_ConductingSpark : SkillPiece
{
    private int maxConductingCount;
    private float conductingRange;
    private GameObject effectSprite; // 대상 사이사이로 발생할 이펙트
    private float searchIncrement = 1f; // 탐색 간격
    private List<GameObject> affectedTargetList = new List<GameObject>();

    public sp_ConductingSpark(Skill skill, GameObject _effect, int _maxConductingCount, float _conductingRange) : base(skill)
    {
        maxConductingCount = _maxConductingCount;
        effectSprite = _effect;
        conductingRange = _conductingRange;
    }

    public override void ActionEnter()
    {
        affectedTargetList.Add(skill.target);
        if (affectedTargetList[0] != null)
        {
            skill.StartCoroutine(ConductChain());
        }
    }

    private IEnumerator ConductChain()
    {
        int currentChainCount = 0;

        while (currentChainCount < maxConductingCount-1)
        {
            GameObject nextTarget = FindNearestTarget(affectedTargetList[currentChainCount]);

            if (nextTarget != null)
            {
                affectedTargetList.Add(nextTarget); // 새로 찾은 대상을 목록에 추가
                CreateEffectBetween(affectedTargetList[currentChainCount], nextTarget);
                affectedTargetList.Add(nextTarget); // 다음 체인을 위한 대상 갱신
                currentChainCount++;
            }
            else
            {
                break; // 더 이상 연결할 대상이 없으면 종료
            }

            yield return new WaitForSeconds(0.05f); // 약간의 딜레이 추가 (필요한 경우)
        }
    }

    private GameObject FindNearestTarget(GameObject fromTarget)
    {
        // 1부터 conductingRange까지 탐색 범위 설정
        for (float range = searchIncrement; range < conductingRange+searchIncrement; range += searchIncrement)
        {
            // 범위를 conductingRange로 맞추기
            float effectiveRange = Mathf.Min(range, conductingRange);
            Collider2D[] hits = Physics2D.OverlapCircleAll(fromTarget.transform.position, effectiveRange);

            foreach (var hit in hits)
            {
                if (hit.CompareTag("enemy") && !affectedTargetList.Contains(hit.gameObject))
                {
                    return hit.gameObject; // 가장 가까운 적 반환 (이미 탐색한 대상 제외)
                }
            }
        }

        return null; // 찾지 못한 경우 null 반환
    }

    private void CreateEffectBetween(GameObject from, GameObject to)
    {
        // 두 대상 사이에 이펙트 생성
        Vector2 startPosition = from.transform.position;
        Vector2 endPosition = to.transform.position;

        GameObject effect = Object.Instantiate(effectSprite, startPosition, Quaternion.identity);
        effect.transform.localScale = new Vector3(Vector2.Distance(startPosition, endPosition), 1f, 1f);
        effect.transform.right = (endPosition - startPosition).normalized;
    }

    public override void ActionExit()
    {
        affectedTargetList.Clear();
        skill.TransitAction();
    }

    public override void ActionUpdate() { }
}
