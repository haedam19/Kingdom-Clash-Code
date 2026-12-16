using System;

/// <summary>
/// 처치 보상이 설정된 유닛의 사망 정보를 전달하는 이벤트 허브입니다.
/// </summary>
public static class KillRewardEvents
{
    public readonly struct RewardableUnitDeath
    {
        public UnitController Victim { get; }
        public UnitController Killer { get; }
        public int BaseGoldReward { get; }

        public RewardableUnitDeath(UnitController victim, UnitController killer, int baseGoldReward)
        {
            Victim = victim;
            Killer = killer;
            BaseGoldReward = baseGoldReward;
        }
    }

    public static event Action<RewardableUnitDeath> RewardableUnitDied;

    internal static void ResetSessionState()
    {
        RewardableUnitDied = null;
    }

    internal static void RaiseRewardableUnitDied(RewardableUnitDeath death)
    {
        RewardableUnitDied?.Invoke(death);
    }
}
