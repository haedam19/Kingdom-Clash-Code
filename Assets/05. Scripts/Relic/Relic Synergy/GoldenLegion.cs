using BuffSystem;
using StatSystem;
using UnityEngine;

/// <summary>
/// 황금 군단 융합 공명 효과를 관리합니다.
/// 용병의 처치 보상을 두 배로 지급하고, 용병 사망 시 고용 비용을 전액 환급합니다.
/// </summary>
public class GoldenLegion : MonoBehaviour
{
    private const int MercenaryKillRewardMultiplier = 2;
    private const float MercenaryRefundRate = 100f;

    private static readonly StatKey RefundRateStatKey =
        new StatKey(StatCategory.Economy, Stat.MercenaryGoldRefundOnDeathRate);

    private BuffInstanceHandle refundBuffHandle = BuffInstanceHandle.Invalid;

    public void Activate()
    {
        enabled = true;
    }

    public void Deactivate()
    {
        enabled = false;
    }

    private void OnEnable()
    {
        KillRewardEvents.RewardableUnitDied += HandleRewardableUnitDied;
        ApplyRefundBuff();
    }

    private void OnDisable()
    {
        KillRewardEvents.RewardableUnitDied -= HandleRewardableUnitDied;
        RemoveRefundBuff();
    }

    private void HandleRewardableUnitDied(KillRewardEvents.RewardableUnitDeath death)
    {
        if (death.Killer is not AIController killer
            || killer.type != UnitController.UnitType.Mercenery
            || death.BaseGoldReward <= 0
            || Managers.goldManager == null)
        {
            return;
        }

        Managers.goldManager.EarnGold(
            death.BaseGoldReward * MercenaryKillRewardMultiplier,
            GoldSource.Kill);
    }

    private void ApplyRefundBuff()
    {
        if (refundBuffHandle.IsValid
            || Managers.Instance?.PlayerCtrl == null
            || Managers.buffManager == null)
        {
            return;
        }

        BuffController playerBuffController = Managers.Instance.PlayerCtrl.buffController;
        if (playerBuffController == null)
            return;

        BuffDescriptor descriptor = new BuffDescriptor
        {
            displayName = nameof(GoldenLegion),
            buffType = BuffType.LogicDriven,
            buffTarget = BuffTarget.NotSpecified,
            buffCategory = RefundRateStatKey.category,
            buffStat = RefundRateStatKey.stat,
            buffOperation = BuffOperation.Additive,
            value = MercenaryRefundRate,
            duration = 0f
        };

        refundBuffHandle = Managers.buffManager.ApplyLogicDrivenBuff(descriptor, playerBuffController);
    }

    private void RemoveRefundBuff()
    {
        if (refundBuffHandle.IsValid && Managers.buffManager != null)
            Managers.buffManager.RemoveLogicDrivenBuff(refundBuffHandle);

        refundBuffHandle = BuffInstanceHandle.Invalid;
    }
}
