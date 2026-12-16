using System;
using System.Collections.Generic;

public sealed class RelicSynthesisSystem
{
    public const int MaterialSlotCount = 3;
    public const int MinimumMaterialCount = 2;

    private readonly IRelicSynthesisInventory inventory;
    private readonly int[] synthesisSourceValues;
    private readonly int[] synthesisOutputThresholds;
    private readonly int?[] materialSlots = new int?[MaterialSlotCount];
    private readonly IReadOnlyList<int?> materialSlotsView;
    private int? pendingResultRelicId;

    public event Action MaterialsChanged;

    public IReadOnlyList<int?> MaterialSlots => materialSlotsView;
    public int? PendingResultRelicId => pendingResultRelicId;
    public bool HasPendingResult => pendingResultRelicId.HasValue;
    public int MaterialCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < materialSlots.Length; i++)
            {
                if (materialSlots[i].HasValue)
                    count++;
            }

            return count;
        }
    }

    public bool CanSynthesize => !HasPendingResult && MaterialCount >= MinimumMaterialCount;

    internal RelicSynthesisSystem(
        IRelicSynthesisInventory inventory,
        int[] synthesisSourceValues,
        int[] synthesisOutputThresholds)
    {
        this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        this.synthesisSourceValues = synthesisSourceValues != null
            ? (int[])synthesisSourceValues.Clone()
            : Array.Empty<int>();
        this.synthesisOutputThresholds = synthesisOutputThresholds != null
            ? (int[])synthesisOutputThresholds.Clone()
            : Array.Empty<int>();
        materialSlotsView = Array.AsReadOnly(materialSlots);
    }

    public bool ContainsMaterial(int relicId)
    {
        for (int i = 0; i < materialSlots.Length; i++)
        {
            if (materialSlots[i] == relicId)
                return true;
        }

        return false;
    }

    public bool TryAddMaterial(int relicId, int targetSlotIndex)
    {
        if (HasPendingResult
            || !IsValidSlotIndex(targetSlotIndex)
            || materialSlots[targetSlotIndex].HasValue)
            return false;

        if (!inventory.IsValidRelicId(relicId))
            return false;

        // StorageChanged 구독자가 완성된 재료 슬롯 상태를 보도록 슬롯을 먼저 예약합니다.
        materialSlots[targetSlotIndex] = relicId;
        if (!inventory.TryTakeFromStorage(relicId))
        {
            materialSlots[targetSlotIndex] = null;
            return false;
        }

        MaterialsChanged?.Invoke();
        return true;
    }

    /// <summary>기존 예약을 반환하고 보관함의 새 재료로 교체합니다.</summary>
    public bool TryReplaceMaterial(int relicId, int slotIndex)
    {
        if (HasPendingResult
            || !IsValidSlotIndex(slotIndex)
            || !inventory.IsValidRelicId(relicId))
            return false;
        int? previousId = materialSlots[slotIndex];
        if (!previousId.HasValue)
            return TryAddMaterial(relicId, slotIndex);

        // 보관함 이벤트에서도 교체가 끝난 재료 상태를 관찰할 수 있어야 합니다.
        materialSlots[slotIndex] = relicId;
        if (!inventory.TryExchangeStoredRelic(relicId, previousId.Value))
        {
            materialSlots[slotIndex] = previousId;
            return false;
        }
        if (previousId.Value != relicId)
            MaterialsChanged?.Invoke();
        return true;
    }

    public bool TryRemoveMaterial(int slotIndex)
    {
        if (HasPendingResult
            || !IsValidSlotIndex(slotIndex)
            || !materialSlots[slotIndex].HasValue)
            return false;

        int relicId = materialSlots[slotIndex].Value;
        materialSlots[slotIndex] = null;
        inventory.ReturnToStorage(relicId);
        MaterialsChanged?.Invoke();
        return true;
    }

    public void CancelSelection()
    {
        List<int> returnedRelicIds = GetMaterialIds();
        if (returnedRelicIds.Count == 0)
            return;

        ClearMaterialSlots();
        inventory.ReturnAllToStorage(returnedRelicIds);
        MaterialsChanged?.Invoke();
    }

    public int GetExpectedRarity()
    {
        return CalculateExpectedRarity(GetMaterialIds());
    }

    public int CalculateExpectedRarity(int firstRelicId, int secondRelicId)
    {
        return CalculateExpectedRarity(new[] { firstRelicId, secondRelicId });
    }

    public int CalculateExpectedRarity(int firstRelicId, int secondRelicId, int thirdRelicId)
    {
        return CalculateExpectedRarity(new[] { firstRelicId, secondRelicId, thirdRelicId });
    }

    public bool TrySynthesize()
    {
        if (HasPendingResult)
            return false;

        List<int> consumedRelicIds = GetMaterialIds();
        if (consumedRelicIds.Count < MinimumMaterialCount)
            return false;

        int minimumRarity = CalculateExpectedRarity(consumedRelicIds);
        if (minimumRarity <= 0)
            return false;

        // 결과 선택 시점까지 재료를 예약 상태로 유지하여 소유 판정에 포함합니다.
        if (!inventory.TrySelectSynthesisResultIdAtLeast(minimumRarity, out int resultRelicId))
            return false;

        ClearMaterialSlots();
        pendingResultRelicId = resultRelicId;

        MaterialsChanged?.Invoke();
        RelicEvents.RaiseSynthesisCompleted(new RelicEvents.SynthesisResult
        {
            ResultRelicId = resultRelicId,
            ConsumedRelicIds = consumedRelicIds.AsReadOnly()
        });
        return true;
    }

    /// <summary>대기 중인 합성 결과를 일반 렐릭 획득 규칙으로 지급합니다.</summary>
    public bool TryCollectResult()
    {
        if (!pendingResultRelicId.HasValue)
            return false;

        int resultRelicId = pendingResultRelicId.Value;
        if (!inventory.TryAcquireRelic(resultRelicId))
            return false;

        pendingResultRelicId = null;
        MaterialsChanged?.Invoke();
        return true;
    }

    private int CalculateExpectedRarity(IReadOnlyList<int> relicIds)
    {
        if (relicIds == null
            || relicIds.Count < MinimumMaterialCount
            || relicIds.Count > MaterialSlotCount
            || synthesisSourceValues.Length == 0
            || synthesisOutputThresholds.Length == 0)
        {
            return 0;
        }

        int synthesisValue = 0;
        for (int i = 0; i < relicIds.Count; i++)
        {
            int relicId = relicIds[i];
            if (!inventory.IsValidRelicId(relicId))
                return 0;

            int rarityIndex = (relicId / 1000) - 1;
            if (rarityIndex < 0 || rarityIndex >= synthesisSourceValues.Length)
                return 0;

            synthesisValue += synthesisSourceValues[rarityIndex];
        }

        for (int i = synthesisOutputThresholds.Length - 1; i >= 0; i--)
        {
            if (synthesisValue >= synthesisOutputThresholds[i])
                return i + 1;
        }

        return 0;
    }

    private List<int> GetMaterialIds()
    {
        List<int> relicIds = new List<int>(MaterialSlotCount);
        for (int i = 0; i < materialSlots.Length; i++)
        {
            if (materialSlots[i].HasValue)
                relicIds.Add(materialSlots[i].Value);
        }

        return relicIds;
    }

    private void ClearMaterialSlots()
    {
        for (int i = 0; i < materialSlots.Length; i++)
            materialSlots[i] = null;
    }

    private static bool IsValidSlotIndex(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < MaterialSlotCount;
    }
}
