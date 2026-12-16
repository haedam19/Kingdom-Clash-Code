using System;
using System.Collections.Generic;

// 현재 Unity 런타임 라이브러리에 없는 init 접근자용 표식 타입을 보완합니다.
// Reference: https://forum.dotnetdev.kr/t/unity-init/13204
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}

public static class RelicEvents
{
    public readonly struct EquipmentChange
    {
        public int SlotIndex { get; init; }
        public int? PreviousRelicId { get; init; }
        public int? CurrentRelicId { get; init; }
    }

    public readonly struct StorageChange
    {
        public int RelicId { get; init; }
        public int PreviousQuantity { get; init; }
        public int CurrentQuantity { get; init; }
    }

    public readonly struct SynthesisResult
    {
        public int ResultRelicId { get; init; }
        public IReadOnlyList<int> ConsumedRelicIds { get; init; }
    }

    public static event Action<int> RelicAcquired;
    public static event Action<EquipmentChange> EquipmentChanged;
    public static event Action<StorageChange> StorageChanged;
    public static event Action<SynthesisResult> SynthesisCompleted;

    internal static void ResetSessionState()
    {
        RelicAcquired = null;
        EquipmentChanged = null;
        StorageChanged = null;
        SynthesisCompleted = null;
    }

    internal static void RaiseRelicAcquired(int relicId)
    {
        RelicAcquired?.Invoke(relicId);
    }

    internal static void RaiseEquipmentChanged(EquipmentChange change)
    {
        EquipmentChanged?.Invoke(change);
    }

    internal static void RaiseStorageChanged(StorageChange change)
    {
        StorageChanged?.Invoke(change);
    }

    internal static void RaiseSynthesisCompleted(SynthesisResult result)
    {
        SynthesisCompleted?.Invoke(result);
    }
}
