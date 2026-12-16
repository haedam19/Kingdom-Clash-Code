using StatSystem;
using UnityEngine;

/// <summary>
/// 골드 비용에 할인 스탯을 적용해 최종가(정수, 반올림)를 계산하는 공용 정책.
/// 호출 시점마다 플레이어 스탯을 읽으므로 결제 순간의 할인율이 항상 반영됩니다.
/// 표시가와 결제가가 어긋나지 않도록 양쪽 모두 반드시 같은 메서드를 사용할 것.
/// </summary>
public static class CostPolicy
{
    /// <summary>전역 할인율(Economy.GlobalCostDiscountRate)을 적용한 최종가.</summary>
    public static int ApplyGlobalDiscount(float baseCost)
    {
        return Mathf.RoundToInt(baseCost * GetDiscountMultiplier(Stat.GlobalCostDiscountRate));
    }

    /// <summary>전역 할인율과 용병 할인율(Economy.MercenaryCostDiscountRate)을 모두 적용한 최종가.</summary>
    public static int ApplyMercenaryDiscount(float baseCost)
    {
        return Mathf.RoundToInt(baseCost
            * GetDiscountMultiplier(Stat.GlobalCostDiscountRate)
            * GetDiscountMultiplier(Stat.MercenaryCostDiscountRate));
    }

    // 플레이어 스탯이 아직 준비되지 않았으면 할인 없이 정가 배율(1)을 반환한다
    private static float GetDiscountMultiplier(Stat discountStat)
    {
        IStatComponent stat = Managers.Instance?.PlayerCtrl?.stat;
        if (stat == null) return 1f;

        stat.TryGetStat(new StatKey(StatCategory.Economy, discountStat), out float rate);
        return Mathf.Max(0f, 1f - rate);
    }
}
