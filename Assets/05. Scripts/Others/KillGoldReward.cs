using UnityEngine;

/// <summary>
/// 보상 가능한 유닛의 사망을 감지하여 기본 처치 보상을 지급하고 관련 이벤트를 발행합니다.
/// </summary>
[RequireComponent(typeof(AIController))]
public class KillGoldReward : MonoBehaviour
{
    [SerializeField, Min(0)] private int goldReward = 50;

    private AIController owner;
    private bool isSubscribed;

    private void Awake()
    {
        owner = GetComponent<AIController>();
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void HandleDied()
    {
        UnitController killer = owner.lastAttacker;

        if (killer is PlayerController && Managers.goldManager != null)
            Managers.goldManager.EarnGold(goldReward, GoldSource.Kill);

        KillRewardEvents.RaiseRewardableUnitDied(
            new KillRewardEvents.RewardableUnitDeath(owner, killer, goldReward));
    }

    private void Subscribe()
    {
        if (owner == null)
            owner = GetComponent<AIController>();

        if (owner == null || isSubscribed)
            return;

        owner.OnDied += HandleDied;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (owner != null && isSubscribed)
            owner.OnDied -= HandleDied;

        isSubscribed = false;
    }
}
