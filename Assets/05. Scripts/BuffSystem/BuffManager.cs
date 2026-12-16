using System;
using System.Collections.Generic;
using BuffSystem;
using StatSystem;
using UnityEngine;

/**
 * 게임 내의 모든 일반 버프를 관리하는 중앙 허브.
 * 버프 적용/갱신/해제 요청은 반드시 BuffManager를 경유해 controller로 들어간다.
 * 실제 스탯 반영/원복/시간 만료는 BuffController가 담당한다.
 */
public class BuffManager : MonoBehaviour
{
    /**
     * Global Buff는 대상 유닛 타입에 일괄 적용을 쉽게 하고 새로 스폰된 유닛들에도 소급적용 하기 위해
     * BuffManager가 descriptor를 저장하고 적용에 직접 관여합니다.
     */
    sealed class GlobalBuffRecord
    {
        public GlobalBuffSource buffSource;
        public readonly List<BuffInstanceHandle> instanceHandles = new List<BuffInstanceHandle>();
    }

    readonly Dictionary<Guid, GlobalBuffRecord> globalBuffs = new Dictionary<Guid, GlobalBuffRecord>();

    // ============================================================================================
    // Public Methods
    // ============================================================================================

    // ================================================================
    // Global Buffs
    // ================================================================
    public GlobalBuffSourceHandle ApplyGlobalBuff(BuffDescriptor descriptor)
    {
        if (descriptor.buffType != BuffType.Global)
        {
            Debug.LogError("[BuffManager] Global Buff만 ApplyGlobalBuff 메소드를 통해 등록할 수 있습니다.");
            return GlobalBuffSourceHandle.Invalid;
        }
        if (descriptor.buffTarget == BuffTarget.NotSpecified)
        {
            Debug.LogError("[BuffManager] Global Buff는 적용 대상(buffTarget)을 설정해야 합니다.");
            return GlobalBuffSourceHandle.Invalid;
        }
        if (descriptor.duration != 0)
        {
            Debug.LogWarning("[BuffManager] Global Buff는 지속시간이 존재하지 않습니다. Duration = 0으로 강제 수정됩니다.");
            descriptor.duration = 0;
        }

        GlobalBuffSourceHandle sourceHandle = GlobalBuffSourceHandle.Create();
        GlobalBuffRecord record = new GlobalBuffRecord{ buffSource = new GlobalBuffSource(descriptor) };
        globalBuffs[sourceHandle.id] = record;
        ApplyGlobalRecordToCurrentTargets(record);
        return sourceHandle;
    }

    /// <summary>
    /// 이미 적용 중인 글로벌 버프의 value값을 갱신합니다.
    /// (글로벌 버프의 경우 조건부 영구 지속이므로 duration 갱신하는 경우는 없음)
    /// </summary>
    public bool UpdateGlobalBuffValue(GlobalBuffSourceHandle descriptorHandle, float newValue)
    {
        if (!descriptorHandle.IsValid)
        {
            Debug.LogError("[BuffManager] 유효하지 않은 discriptor handle입니다.");
            return false;
        }

        if (!globalBuffs.TryGetValue(descriptorHandle.id, out GlobalBuffRecord record))
            return false;

        RemoveAllInstances(record.instanceHandles);
        record.buffSource.value = newValue;
        ApplyGlobalRecordToCurrentTargets(record);
        return true;
    }

    public bool RemoveGlobalBuff(GlobalBuffSourceHandle specHandle)
    {
        if (!specHandle.IsValid || !globalBuffs.TryGetValue(specHandle.id, out GlobalBuffRecord record))
            return false;

        RemoveAllInstances(record.instanceHandles);
        globalBuffs.Remove(specHandle.id);
        return true;
    }

    /// <summary>
    /// (target, category, stat)에 매칭되는 글로벌 버프들의 총합치를 조회한다.
    /// 반환: [0] = 합연산 총합(0에서 시작해 전부 더함), [1] = 곱연산 계수(1 + 곱연산 value 총합).
    /// 매칭되는 글로벌 버프가 하나도 없으면 빈 리스트 반환.
    /// 최종 스탯 계산식(StatComponentBase 참고)에 따라 (base + [0]) * [1]로 사용하면 된다.
    /// (주의: 곱연산 버프는 서로 곱해지는 게 아니라 value가 합산된 뒤 1에 더해짐. 예: +30% 두 개 = x1.6)
    /// </summary>
    public List<float> GetGlobalBuffValues(BuffTarget target, StatCategory category, Stat stat)
    {
        List<float> result = new List<float>();
        float additiveSum = 0f;
        float multiplicativeSum = 0f;
        bool found = false;

        foreach (KeyValuePair<Guid, GlobalBuffRecord> entry in globalBuffs)
        {
            GlobalBuffSource source = entry.Value.buffSource;
            if (source == null)
                continue;
            if (source.target != target || source.category != category || source.statType != stat)
                continue;

            found = true;
            if (source.operation == BuffOperation.Additive)
                additiveSum += source.value;
            else if (source.operation == BuffOperation.Multiplicative)
                multiplicativeSum += source.value;
        }

        if (!found)
            return result;

        result.Add(additiveSum);
        result.Add(1f + multiplicativeSum);
        return result;
    }

    // ================================================================
    // Logic-Driven Buffs
    // ================================================================
    public BuffInstanceHandle ApplyLogicDrivenBuff(BuffDescriptor descriptor, BuffController target)
    {
        if (descriptor.buffType != BuffType.LogicDriven)
        {
            Debug.LogError("[BuffManager] Logic-Driven Buff만 ApplyLogicDrivenBuff 메소드를 통해 등록할 수 있습니다.");
            return BuffInstanceHandle.Invalid;
        }

        if (target == null)
            return BuffInstanceHandle.Invalid;

        BuffInstance instance = new BuffInstance(descriptor);
        BuffInstanceHandle buffInstanceHandle = target.Apply(instance);
        return buffInstanceHandle;
    }

    /// <summary>
    /// 이미 적용 중인 logic-driven buff의 value를 갱신합니다.
    /// </summary>
    /// <param name="handle">값을 수정할 버프의 핸들</param>
    /// <param name="newValue">새로 적용할 값</param>
    /// <param name="bResetAppliedTime">이 플래그를 true로 설정하면 지속시간이 초기화됩니다. (duration == 0이면 영속버프이므로 아무 영향 X)</param>
    /// <returns></returns>
    public bool UpdateLogicDrivenBuffValue(BuffInstanceHandle handle, float newValue, bool bResetAppliedTime = false)
    {
        if (!handle.IsValid)
            return false;

        return handle.controller.UpdateBuffValue(handle, newValue, bResetAppliedTime);
    }

    /// <summary>
    /// 이미 적용 중인 logic-driven buff의 duration을 갱신합니다.
    /// </summary>
    /// <param name="handle">값을 수정할 버프의 핸들</param>
    /// <param name="newDuration">새로 </param>
    /// <param name="bResetAppliedTime"></param>
    /// <returns></returns>
    public bool UpdateLogicDrivenBuffDuration(BuffInstanceHandle handle, float newDuration, bool bResetAppliedTime = false)
    {
        if (!handle.IsValid)
            return false;

        return handle.controller.UpdateBuffDuration(handle, newDuration, bResetAppliedTime);
    }

    public bool RemoveLogicDrivenBuff(BuffInstanceHandle handle)
    {
        if (!handle.IsValid)
            return false;

        return handle.controller.Remove(handle);
    }

    // ================================================================
    // Time-Driven Buffs
    // ================================================================

    /**
     * Time-driven buff를 적용합니다.
     * Time-driven buff는 한 번 적용되면 적용된 buff controller 외에는 간섭할 수 없으며
     * 지속시간이 만료되면 buff controller가 버프를 제거합니다.
     */
    public bool ApplyTimeDrivenBuff(BuffDescriptor descriptor, BuffController target)
    {
        if (descriptor.buffType != BuffType.TimeDriven)
        {
            Debug.LogError("[BuffManager] Time-Driven Buff만 ApplyTimeDrivenBuff 메소드를 통해 등록할 수 있습니다.");
            return false;
        }
        if (descriptor.duration <= 0)
        {
            Debug.LogError("[BuffManager] Time-Driven Buff의 지속시간은 0보다 커야만 합니다.");
            return false;
        }

        if (target == null)
            return false;

        BuffInstance instance = new BuffInstance(descriptor);
        BuffInstanceHandle buffInstanceHandle = target.Apply(instance);
        return true;
    }

    // ================================================================
    // Unit Registration
    // ================================================================
    /// <summary>
    /// 유닛 등록 시 글로벌 버프를 즉시 적용하고 추적 핸들을 등록합니다.
    /// </summary>
    public void OnUnitRegistered(UnitController unit)
    {
        if (unit == null)
            return;

        BuffController controller = ResolveBuffController(unit);
        if (controller == null)
            return;

        foreach (KeyValuePair<Guid, GlobalBuffRecord> entry in globalBuffs)
        {
            GlobalBuffRecord record = entry.Value;
            if (record.buffSource == null)
                continue;
            if (!IsTargetMatched(record.buffSource.target, unit))
                continue;
            if (ContainsController(record.instanceHandles, controller))
                continue;

            BuffInstanceHandle handle = controller.Apply(new BuffInstance(record.buffSource));
            if (handle.IsValid)
                record.instanceHandles.Add(handle);
        }
    }

    /// <summary>
    /// 유닛 해제 시 해당 유닛에 연결된 글로벌 버프 핸들을 정리합니다.
    /// </summary>
    public void OnUnitUnregistered(UnitController unit)
    {
        if (unit == null)
            return;

        BuffController controller = unit.GetComponent<BuffController>();
        if (controller == null)
            return;

        foreach (KeyValuePair<Guid, GlobalBuffRecord> entry in globalBuffs)
            entry.Value.instanceHandles.RemoveAll(handle => !handle.IsValid || handle.controller == controller);
    }

    // ============================================================================================
    // Unity Lifecycle
    // ============================================================================================
    void OnDisable()
    {
        ClearAllManagedBuffs();
    }

    // ============================================================================================
    // Private Methods
    // ============================================================================================
    void ApplyGlobalRecordToCurrentTargets(GlobalBuffRecord record)
    {
        record.instanceHandles.Clear();

        List<BuffController> targets = CollectGlobalTargets(record.buffSource.target);
        Debug.Log($"[BuffManager] Applying global buff to {targets.Count} targets.");
        for (int i = 0; i < targets.Count; ++i)
        {
            BuffInstanceHandle handle = targets[i].Apply(new BuffInstance(record.buffSource));
            if (handle.IsValid)
                record.instanceHandles.Add(handle);
        }
    }

    static void RemoveAllInstances(List<BuffInstanceHandle> handles)
    {
        for (int i = 0; i < handles.Count; i++)
        {
            BuffInstanceHandle handle = handles[i];
            if (!handle.IsValid)
                continue;

            handle.controller.Remove(handle);
        }

        handles.Clear();
    }

    /// <summary>
    /// 
    /// </summary>
    static bool ContainsController(List<BuffInstanceHandle> handles, BuffController controller)
    {
        for (int i = 0; i < handles.Count; i++)
        {
            BuffInstanceHandle handle = handles[i];
            if (handle.IsValid && handle.controller == controller)
                return true;
        }

        return false;
    }

    static List<BuffController> NormalizeTargets(List<BuffController> targets)
    {
        List<BuffController> normalized = new List<BuffController>();
        if (targets == null || targets.Count == 0)
            return normalized;

        HashSet<BuffController> dedupe = new HashSet<BuffController>();
        for (int i = 0; i < targets.Count; i++)
        {
            BuffController target = targets[i];
            if (target == null)
                continue;
            if (!dedupe.Add(target))
                continue;
            normalized.Add(target);
        }

        return normalized;
    }

    List<BuffController> CollectGlobalTargets(BuffTarget target)
    {
        List<BuffController> result = new List<BuffController>();
        UnitDirectory directory = UnitDirectory.Instance;
        if (directory == null)
            return result;

        foreach (UnitController unit in directory.AliveUnits)
        {
            if (unit == null)
                continue;
            if (!IsTargetMatched(target, unit))
                continue;

            BuffController controller = ResolveBuffController(unit);
            if (controller != null)
                result.Add(controller);
        }

        return result;
    }

    static bool IsTargetMatched(BuffTarget target, UnitController unit)
    {
        switch (target)
        {
            case BuffTarget.Player:
                return unit.type == UnitController.UnitType.Player;
            case BuffTarget.Mercenary:
                return unit.type == UnitController.UnitType.Mercenery;
            case BuffTarget.Turret:
                return unit.type == UnitController.UnitType.Turret;
            case BuffTarget.Nexus:
                return unit.type == UnitController.UnitType.Nexus;
            case BuffTarget.Enemy:
                return unit.type == UnitController.UnitType.Enemy;
            case BuffTarget.Minion:
                return unit.type == UnitController.UnitType.Minion;
            case BuffTarget.Boss:
                return unit.type == UnitController.UnitType.Boss || unit.type == UnitController.UnitType.MiniBoss;
            case BuffTarget.Building:
                return unit.type == UnitController.UnitType.Turret || unit.type == UnitController.UnitType.Nexus;
            default:
                return false;
        }
    }

    static BuffController ResolveBuffController(UnitController unit)
    {
        if (unit == null)
            return null;

        BuffController controller = unit.GetComponent<BuffController>();
        if (controller != null)
            return controller;

        // 프리팹에서 buff controller 누락으로 인한 적용 실패를 막기 위해 자동 보강.
        return unit.gameObject.AddComponent<BuffController>();
    }

    void ClearAllManagedBuffs()
    {
        foreach (KeyValuePair<Guid, GlobalBuffRecord> entry in globalBuffs)
            RemoveAllInstances(entry.Value.instanceHandles);

        globalBuffs.Clear();
    }
}
