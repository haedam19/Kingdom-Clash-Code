using UnityEngine;

/// <summary>L 키로 전장에 있는 보스의 퇴각을 수동 테스트합니다.</summary>
[DisallowMultipleComponent]
public class DebugBossRetreat : MonoBehaviour
{
    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.L))
            return;

        foreach (AIController unit in FindObjectsOfType<AIController>())
        {
            if (unit.type == UnitController.UnitType.Boss && unit.isAlive && !unit.IsRetreating)
                unit.Retreat();
        }
    }
}
