using StatSystem;
using UnityEngine;

public class MercenaryRefunder : MonoBehaviour
{
    private static readonly StatKey RefundRateStatKey =
        new StatKey(StatCategory.Economy, Stat.MercenaryGoldRefundOnDeathRate);

    private AIController owner;
    private int refundableCost;
    private bool isSubscribed;
    private bool hasRefunded;

    public void Init(AIController newOwner, int cost)
    {
        Unsubscribe();
        owner = null;
        refundableCost = 0;
        hasRefunded = false;

        if (newOwner == null)
        {
            Debug.LogError("[MercenaryRefunder] Owner is null.");
            return;
        }

        if (newOwner.gameObject != gameObject
            || newOwner.type != UnitController.UnitType.Mercenery)
        {
            Debug.LogError("[MercenaryRefunder] Only the mercenary AIController on the same GameObject can be assigned.");
            return;
        }

        owner = newOwner;
        refundableCost = Mathf.Max(0, cost);
        Subscribe();
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Refund()
    {
        if (hasRefunded)
            return;

        // 사망 이벤트는 한 번만 처리합니다. 이후 조건이 바뀌어도 이미 사망한 용병은 환급하지 않습니다.
        hasRefunded = true;

        PlayerController player = Managers.Instance?.PlayerCtrl;
        if (player == null || player.stat == null || Managers.goldManager == null)
            return;

        if (!player.stat.TryGetStat(RefundRateStatKey, out float refundPercent))
        {
            Debug.LogWarning("[MercenaryRefunder] Failed to read the mercenary refund rate.");
            return;
        }

        refundPercent = Mathf.Clamp(refundPercent, 0f, 100f);
        if (refundPercent <= 0f || refundableCost <= 0)
            return;

        int refundAmount = Mathf.RoundToInt(refundableCost * refundPercent * 0.01f);
        if (refundAmount <= 0)
            return;

        Managers.goldManager.EarnGold(refundAmount, GoldSource.Refund);
    }

    private void Subscribe()
    {
        if (!isActiveAndEnabled || owner == null || isSubscribed)
            return;

        owner.OnDied += Refund;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (owner != null && isSubscribed)
            owner.OnDied -= Refund;

        isSubscribed = false;
    }
}
