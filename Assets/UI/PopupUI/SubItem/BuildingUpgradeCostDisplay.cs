using System;
using UnityEngine;

/// <summary>
/// 건물 업그레이드 체인의 가격 표시가 전역 할인율을 반영하도록 갱신합니다.
/// 실제 비용 텍스트는 각 UpgradeChain의 가격표 필드를 사용합니다.
/// </summary>
public class BuildingUpgradeCostDisplay : MonoBehaviour
{
    [Header("업그레이드 체인")]
    [SerializeField] UpgradeChain _nexusUpgradeChain;
    [SerializeField] UpgradeChain _turretUpgradeChain;

    readonly Func<int, int> _discountPolicy = cost => CostPolicy.ApplyGlobalDiscount(cost);

    void Start()
    {
        SetCostPolicy(_nexusUpgradeChain);
        SetCostPolicy(_turretUpgradeChain);
    }

    void Update()
    {
        RefreshPrice(_nexusUpgradeChain);
        RefreshPrice(_turretUpgradeChain);
    }

    void SetCostPolicy(UpgradeChain upgradeChain)
    {
        if (upgradeChain == null) return;

        upgradeChain.SetCostPolicy(_discountPolicy);
    }

    void RefreshPrice(UpgradeChain upgradeChain)
    {
        if (upgradeChain == null) return;

        upgradeChain.RefreshPriceTag();
    }
}
