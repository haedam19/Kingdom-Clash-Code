using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using static Skill;

public class TurretSensor : MonoBehaviour
{
    HashSet<UnitController> detected = new HashSet<UnitController>();
    TurretController controller;

    void Awake()
    {
        controller = GetComponentInParent<TurretController>();
    }


    private void OnDisable()
    {
        Clear();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        UnitController unitController = collision.gameObject.GetComponent<UnitController>();
        if (!unitController || !unitController.isAlive)
            return;

        if (collision.CompareTag("enemy"))
        {
            detected.Add(unitController);
            if (!controller._target || unitController.TargetingPriority > controller._target.TargetingPriority)
                controller._target = unitController;
        }
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        UnitController unitController = collision.gameObject.GetComponent<UnitController>();
        if (!unitController)
            return;

        // ���� ���� ������ ���� ����� ��� ���� ��Ͽ��� ����
        // ���� Ÿ������ ������ �����̸� Ÿ�� �缳���� ����
        if (detected.Remove(unitController))
        {
            if (unitController == controller._target)
                ReselectTarget();
        }
    }

    public void ReselectTarget()
    {
        UnitController nextTarget = null;

        detected.RemoveWhere(unit => unit == null);

        foreach (UnitController unit in detected)
        {
            if (!unit.isAlive)
                continue;

            if (!nextTarget)
                nextTarget = unit;
            else if (unit.TargetingPriority > nextTarget.TargetingPriority)
                nextTarget = unit;
            else if (unit.TargetingPriority == nextTarget.TargetingPriority &&
                Vector3.Distance(unit.transform.position, transform.position) < Vector3.Distance(nextTarget.transform.position, transform.position))
                nextTarget = unit;
        }

        controller._target = nextTarget;
    }

    public void Clear()
    {
        detected.Clear();
        controller._target = null;
    }
}
