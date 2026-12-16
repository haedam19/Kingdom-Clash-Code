using System;
using System.Collections.Generic;

public enum MovementControlReason
{
    Unknown,
    SkillLock,
    Stun,
    KnockBack,
    GlobalPause,
    WaitingState,
    Death,
    DashOverride
}

// 이동 가능/불가능 상태를 이벤트로 통합하는 허브.
public static class MoveControlEvents
{
    private static readonly object GlobalOwner = new object();
    private static readonly Dictionary<object, HashSet<MovementControlReason>> OwnerReasons = new Dictionary<object, HashSet<MovementControlReason>>();
    private static readonly Dictionary<MovementControlReason, int> ReasonCounts = new Dictionary<MovementControlReason, int>();

    private static int _activeLockCount;

    /// <summary>
    /// 이동 가능 상태가 바뀌거나, 잠금 이유가 추가/해제될 때 호출된다.
    /// isAllowed는 전체 잠금 상태를 기준으로 계산된다.
    /// </summary>
    public static event Action<bool, MovementControlReason> MovementControlChanged;

    /// <summary>
    /// 현재 이동이 허용되는지 여부를 반환한다.
    /// </summary>
    public static bool IsMovementAllowed => _activeLockCount == 0;

    /// <summary>
    /// 전체 잠금 수를 반환한다(디버깅/로그용).
    /// </summary>
    public static int ActiveLockCount => _activeLockCount;

    /// <summary>씬 종료 시 콜백 없이 잠금과 이전 판의 구독자를 모두 정리합니다.</summary>
    internal static void ResetSessionState()
    {
        MovementControlChanged = null;
        OwnerReasons.Clear();
        ReasonCounts.Clear();
        _activeLockCount = 0;
    }

    /// <summary>
    /// 특정 소유자에 대해 이동 잠금을 추가한다.
    /// 동일한 reason이 중복 등록되면 카운트는 증가하지 않는다.
    /// </summary>
    public static void Acquire(object owner, MovementControlReason reason)
    {
        object key = owner ?? GlobalOwner;
        if (!OwnerReasons.TryGetValue(key, out HashSet<MovementControlReason> reasons))
        {
            reasons = new HashSet<MovementControlReason>();
            OwnerReasons[key] = reasons;
        }

        if (!reasons.Add(reason))
            return;

        _activeLockCount++;

        if (ReasonCounts.TryGetValue(reason, out int count))
            ReasonCounts[reason] = count + 1;
        else
            ReasonCounts[reason] = 1;

        MovementControlChanged?.Invoke(IsMovementAllowed, reason);
    }

    /// <summary>
    /// 특정 소유자의 이동 잠금을 해제한다.
    /// 등록되지 않은 reason에 대한 호출은 무시된다.
    /// </summary>
    public static void Release(object owner, MovementControlReason reason)
    {
        object key = owner ?? GlobalOwner;
        if (!OwnerReasons.TryGetValue(key, out HashSet<MovementControlReason> reasons))
            return;

        if (!reasons.Remove(reason))
            return;

        if (reasons.Count == 0)
            OwnerReasons.Remove(key);

        if (_activeLockCount > 0)
            _activeLockCount--;

        if (ReasonCounts.TryGetValue(reason, out int count))
        {
            count -= 1;
            if (count <= 0)
                ReasonCounts.Remove(reason);
            else
                ReasonCounts[reason] = count;
        }

        MovementControlChanged?.Invoke(IsMovementAllowed, reason);
    }

    /// <summary>
    /// 특정 소유자가 가진 모든 잠금을 해제한다.
    /// 대량 해제 시에는 개별 reason에 대해 이벤트가 발생한다.
    /// </summary>
    public static void ClearOwner(object owner)
    {
        object key = owner ?? GlobalOwner;
        if (!OwnerReasons.TryGetValue(key, out HashSet<MovementControlReason> reasons))
            return;

        MovementControlReason[] toRelease = new MovementControlReason[reasons.Count];
        reasons.CopyTo(toRelease);
        for (int i = 0; i < toRelease.Length; i++)
            Release(key, toRelease[i]);
    }

    /// <summary>
    /// 모든 소유자의 잠금을 해제한다(씬 전환/리셋용).
    /// </summary>
    public static void ClearAll()
    {
        object[] owners = new object[OwnerReasons.Keys.Count];
        OwnerReasons.Keys.CopyTo(owners, 0);
        for (int i = 0; i < owners.Length; i++)
            ClearOwner(owners[i]);
    }
}
