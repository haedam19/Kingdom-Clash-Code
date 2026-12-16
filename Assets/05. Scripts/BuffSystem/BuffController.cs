using System;
using System.Collections.Generic;
using BuffSystem;
using StatSystem;
using UnityEngine;

/**
 * BuffController는 UnitController와 같은 오브젝트에 붙어 버프 객체를 관리
 * 버프가 생성/수정/해제 되면 그에 맞춰 StatComponent에 해당하는 스탯 값 변경을 요청함.
 * 
 * 또한 Life span이 존재하는 Buff의 경우 버프의 해제 또한 판단함.
 * 게임 내 특정 조건에 의해 관리되는 버프는 중앙의 BuffManager가 해제 여부를 판단하여
 * BuffController에 해제 신호를 보내줄 예정.
 */
public class BuffController : MonoBehaviour
{
    sealed class ActiveBuffEntry
    {
        public BuffInstance instance;
        public StatKey key;
        public int modifierId;
    }

    UnitController owner;
    readonly Dictionary<Guid, ActiveBuffEntry> activeBuffs = new Dictionary<Guid, ActiveBuffEntry>();
    readonly List<BuffInstanceHandle> expiredBuffer = new List<BuffInstanceHandle>();

    void Awake()
    {
        owner = GetComponent<UnitController>();
        if (owner == null)
            Debug.LogWarning($"[BuffController] UnitController not found on {gameObject.name}.");
    }

    void Update()
    {
        if (activeBuffs.Count == 0)
            return;

        expiredBuffer.Clear();
        foreach (KeyValuePair<Guid, ActiveBuffEntry> entry in activeBuffs)
        {
            BuffInstance instance = entry.Value.instance;
            if (instance == null || instance.duration <= 0f)
                continue;

            float elapsed = Time.time - instance.timeApplied;
            if (elapsed >= instance.duration)
                expiredBuffer.Add(new BuffInstanceHandle(entry.Key, this));
        }

        for (int i = 0; i < expiredBuffer.Count; i++)
            Remove(expiredBuffer[i]);
    }

    void OnDisable()
    {
        ClearAll();
    }

    // ============================================================================================
    // Public APIs
    // ============================================================================================

    /// <summary>
    /// BuffManager를 통해 생성된 버프 인스턴스를 StatComponent modifier로 적용하고 핸들을 반환한다.
    /// </summary>
    public BuffInstanceHandle Apply(BuffInstance instance)
    {
        if (owner == null || instance == null)
            return BuffInstanceHandle.Invalid;

        IStatComponent statComponent = owner.stat;
        if (statComponent == null)
        {
            Debug.LogWarning($"[BuffController] StatComponent not found on {owner.name}.");
            return BuffInstanceHandle.Invalid;
        }

        StatKey key = new StatKey(instance.category, instance.statType);
        int modifierId = statComponent.ApplyStatModifier(key, ToStatModifierOperation(instance.operation), instance.value);
        if (modifierId < 0)
            return BuffInstanceHandle.Invalid;

        BuffInstanceHandle handle = BuffInstanceHandle.Create(this);
        activeBuffs[handle.id] = new ActiveBuffEntry
        {
            instance = instance,
            key = key,
            modifierId = modifierId,
        };

        instance.BindId(handle.id);
        return handle;
    }

    public bool UpdateBuffValue(BuffInstanceHandle handle, float newValue, bool shouldUpdateAppliedTime = false)
    {
        if (!TryGetActiveEntry(handle, out ActiveBuffEntry entry))
            return false;

        IStatComponent statComponent = owner.stat;
        if (statComponent == null)
            return false;

        float oldValue = entry.instance.value;
        float oldTimeApplied = entry.instance.timeApplied;

        entry.instance.value = newValue;
        if (shouldUpdateAppliedTime)
            entry.instance.timeApplied = Time.time;

        if (statComponent.UpdateStatModifier(
            entry.key,
            entry.modifierId,
            ToStatModifierOperation(entry.instance.operation),
            newValue))
        {
            return true;
        }

        entry.instance.value = oldValue;
        entry.instance.timeApplied = oldTimeApplied;
        return false;
    }

    public bool UpdateBuffDuration(BuffInstanceHandle handle, float newDuration, bool shouldUpdateAppliedTime = false)
    {
        if (!TryGetActiveEntry(handle, out ActiveBuffEntry entry))
            return false;

        entry.instance.duration = newDuration;
        if (shouldUpdateAppliedTime)
            entry.instance.timeApplied = Time.time;

        return true;
    }

    public bool Remove(BuffInstanceHandle handle)
    {
        if (!TryGetActiveEntry(handle, out ActiveBuffEntry entry))
            return false;

        activeBuffs.Remove(handle.id);

        IStatComponent statComponent = owner != null ? owner.stat : null;
        if (statComponent == null)
            return true;

        return statComponent.RemoveStatModifier(entry.key, entry.modifierId);
    }

    // ============================================================================================
    // Private Methods
    // ============================================================================================

    void ClearAll()
    {
        if (activeBuffs.Count == 0)
            return;

        List<Guid> keys = new List<Guid>(activeBuffs.Keys);
        for (int i = 0; i < keys.Count; i++)
            Remove(new BuffInstanceHandle(keys[i], this));
    }

    bool TryGetActiveEntry(BuffInstanceHandle handle, out ActiveBuffEntry entry)
    {
        entry = null;
        if (!handle.IsValid || handle.controller != this)
            return false;

        return activeBuffs.TryGetValue(handle.id, out entry) && entry != null && entry.instance != null;
    }

    static StatModifierOperation ToStatModifierOperation(BuffOperation operation)
    {
        switch (operation)
        {
            case BuffOperation.Additive:
                return StatModifierOperation.Additive;
            case BuffOperation.Multiplicative:
                return StatModifierOperation.Multiplicative;
            default:
                Debug.LogWarning($"[BuffController] Unsupported buff operation: {operation}. Falling back to Additive.");
                return StatModifierOperation.Additive;
        }
    }
}
