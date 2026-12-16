using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

public class EnemySensor : MonoBehaviour
{
    enum Team { Player, Enemy }
    Team team;

    [SerializeField]
    List<UnitController> detected = new List<UnitController>();
    UnitController currentTarget;
    float resetTimer;
    const float baseResetCooldown = 5f;

    void Awake()
    {
        // 태그를 이용해 센서 주인의 진영 판단
        string tag = transform.parent.tag;
        if (tag == "minion" || tag == "building")
            team = Team.Player;
        else if (tag == "enemy")
            team = Team.Enemy;
        else
            Debug.LogError("AISensorError: Cannot identify team the unit belongs.");
        resetTimer = baseResetCooldown;
    }

    private void Update()
    {
        if (detected.Count == 0)
        {
            resetTimer = baseResetCooldown;
            return;
        }

        resetTimer -= Time.deltaTime;
        if (resetTimer <= 0)
        {
            ResetTarget();
            resetTimer = baseResetCooldown;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        UnitController unitController = collision.gameObject.GetComponent<UnitController>();
        if (!IsValidTarget(unitController))
            return;

        if ((team == Team.Player && collision.CompareTag("enemy"))
            || team == Team.Enemy && (collision.CompareTag("Player")
                                   || collision.CompareTag("minion")
                                   || collision.CompareTag("building")))
        {
            if (!detected.Contains(unitController))
                detected.Add(unitController);

            if (!IsValidTarget(currentTarget))
            {
                ResetTarget();
            }
            else if (unitController.TargetingPriority > currentTarget.TargetingPriority)
            {
                currentTarget = unitController;
            }

            resetTimer = baseResetCooldown;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        UnitController unitController = collision.gameObject.GetComponent<UnitController>();
        if (!unitController)
            return;

        // 감지 중인 유닛이 범위 벗어났을 경우 감지 목록에서 삭제
        // 현재 타겟으로 지정된 유닛이면 타겟 재설정도 진행
        if (detected.Remove(unitController))
        {
            if (unitController == currentTarget)
            {
                ResetTarget();
                resetTimer = baseResetCooldown;
            }
        }
    }

    /// <summary>
    /// 현재 타겟이 무효하면 감지 후보를 정리하고 새 타겟을 선정한 뒤 반환합니다.
    /// </summary>
    public UnitController GetTarget()
    {
        if (!IsValidTarget(currentTarget))
            ResetTarget();

        return currentTarget;
    }

    /// <summary>
    /// 무효한 감지 후보를 제거하고 새 타겟을 선정합니다. 감지 중인 유닛이 없다면 null로 설정됩니다.
    /// </summary>
    public void ResetTarget()
    {
        detected.RemoveAll(unit => !IsValidTarget(unit));

        UnitController nextTarget = null;
        
        // 감지된 유닛 중 attackPriority 가장 높은 유닛을 다음 타겟으로 선정
        // attackPriority 같은 유닛 중에는 가장 가까운 유닛을 우선
        foreach (UnitController unit in detected)
        {
            if (!nextTarget)
                nextTarget = unit;
            else if (unit.TargetingPriority >= nextTarget.TargetingPriority)
            {
                if (Vector3.Distance(unit.transform.position, transform.position) < Vector3.Distance(nextTarget.transform.position, transform.position))
                nextTarget = unit;
            }
        }

        currentTarget = nextTarget;
    }

    private void OnDisable()
    {
        detected.Clear();
        currentTarget = null;
        resetTimer = baseResetCooldown;
    }

    private static bool IsValidTarget(UnitController unit)
    {
        return unit != null
            && unit.isActiveAndEnabled
            && unit.isAlive
            && unit.health > 0f;
    }
}
