using UnityEngine;
using TMPro;

/// <summary>
/// 넥서스 수리 및 포탑 수리/복구 버튼의 가격 텍스트를 매 프레임 할인 적용 최종가로 갱신합니다.
/// 포탑은 생존 중이면 수리 비용, 사망 중이면 복구 비용을 표시합니다.
/// TurretManager를 아직 못 가져오는 동안에는 fallback 값을 표시합니다.
/// </summary>
public class TurretRepairAndReviveCostDisplay : MonoBehaviour
{
    [Tooltip("TurretManager로부터 가격을 받아오지 못할 때 표시할 값")]
    [SerializeField] int _fallbackCost = 1;

    [Header("가격 텍스트 필드")]
    [SerializeField] TextMeshProUGUI _nexusCostText;
    [SerializeField] TextMeshProUGUI _topOuterCostText;
    [SerializeField] TextMeshProUGUI _topInnerCostText;
    [SerializeField] TextMeshProUGUI _bottomOuterCostText;
    [SerializeField] TextMeshProUGUI _bottomInnerCostText;

    // 직전 표시값 캐시. 값이 그대로면 문자열 할당(가비지)을 건너뛴다
    int _lastNexusCost = int.MinValue;
    int _lastTopOuterCost = int.MinValue;
    int _lastTopInnerCost = int.MinValue;
    int _lastBottomOuterCost = int.MinValue;
    int _lastBottomInnerCost = int.MinValue;

    void Update()
    {
        TurretManager turretManager = Managers.turretManager;

        int nexusCost = turretManager != null ? turretManager.GetNexusHealCost() : _fallbackCost;
        int topOuterCost = GetTurretCost(turretManager, TurretManager.TurretID.TopOuter);
        int topInnerCost = GetTurretCost(turretManager, TurretManager.TurretID.TopInner);
        int bottomOuterCost = GetTurretCost(turretManager, TurretManager.TurretID.BottomOuter);
        int bottomInnerCost = GetTurretCost(turretManager, TurretManager.TurretID.BottomInner);

        if (nexusCost != _lastNexusCost)
        {
            _lastNexusCost = nexusCost;
            SetText(_nexusCostText, nexusCost);
        }

        if (topOuterCost != _lastTopOuterCost)
        {
            _lastTopOuterCost = topOuterCost;
            SetText(_topOuterCostText, topOuterCost);
        }

        if (topInnerCost != _lastTopInnerCost)
        {
            _lastTopInnerCost = topInnerCost;
            SetText(_topInnerCostText, topInnerCost);
        }

        if (bottomOuterCost != _lastBottomOuterCost)
        {
            _lastBottomOuterCost = bottomOuterCost;
            SetText(_bottomOuterCostText, bottomOuterCost);
        }

        if (bottomInnerCost != _lastBottomInnerCost)
        {
            _lastBottomInnerCost = bottomInnerCost;
            SetText(_bottomInnerCostText, bottomInnerCost);
        }
    }

    int GetTurretCost(TurretManager turretManager, TurretManager.TurretID turretID)
    {
        if (turretManager == null)
            return _fallbackCost;

        return turretManager.IsTurretAlive(turretID)
            ? turretManager.GetTurretHealCost()
            : turretManager.GetTurretReviveCost();
    }

    static void SetText(TextMeshProUGUI text, int cost)
    {
        if (text != null)
            text.text = cost.ToString();
    }
}
